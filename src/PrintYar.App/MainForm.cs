using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Cube.Pdf.Extensions;
using Cube.Pdf.Pdfium;
using PrintYar.Core;

namespace PrintYar.App
{
    public sealed class MainForm : Form
    {
        private readonly UserSettings _settings;
        private DocumentRenderer _renderer;
        private string _loadedPath;
        private int _currentPage = 1;
        private bool _busy;
        private CancellationTokenSource _cancellation;

        private Button _openButton;
        private Button _previousButton;
        private Button _nextButton;
        private Button _printButton;
        private Button _duplexButton;
        private Button _cancelButton;
        private ComboBox _printerCombo;
        private ComboBox _paperCombo;
        private ComboBox _orientationCombo;
        private ComboBox _selectionCombo;
        private ComboBox _scaleCombo;
        private NumericUpDown _copiesBox;
        private NumericUpDown _scaleBox;
        private TextBox _rangeBox;
        private TextBox _pageBox;
        private CheckBox _reverseCheck;
        private CheckBox _reverseEvenCheck;
        private CheckBox _grayscaleCheck;
        private PictureBox _preview;
        private Label _fileLabel;
        private Label _pageCountLabel;
        private Label _planLabel;
        private Label _statusLabel;

        public MainForm()
        {
            _settings = UserSettings.Load();
            InitializeInterface();
            EnableDropTargets(this);
            LoadPrinters();
            ApplySavedSettings();
            UpdatePlan();
            UpdateAvailability();
        }

        private void InitializeInterface()
        {
            Text = "چاپ‌یار | چاپ PDF و دوروی دستی";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(980, 680);
            Size = new Size(1160, 790);
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = SystemFonts.MessageBoxFont;
            AllowDrop = true;
            DragEnter += OnDragEnterFile;
            DragDrop += OnDropFile;
            FormClosing += OnFormClosing;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(10),
                RightToLeft = RightToLeft.Yes,
                BackColor = SystemColors.Control
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
            Controls.Add(root);

            var header = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                RightToLeft = RightToLeft.Yes,
                Padding = new Padding(2),
                AutoSize = false
            };
            _openButton = new Button { Text = "انتخاب فایل PDF", Width = 145, Height = 36, Margin = new Padding(3) };
            _openButton.Click += delegate { ChoosePdf(); };
            _fileLabel = new Label
            {
                Text = "فایل PDF را انتخاب کنید یا روی پنجره بکشید و رها کنید.",
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleRight,
                Dock = DockStyle.Fill,
                Width = 820,
                Height = 36,
                Margin = new Padding(8, 3, 8, 3)
            };
            header.Controls.Add(_openButton);
            header.Controls.Add(_fileLabel);
            root.Controls.Add(header, 0, 0);

            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                RightToLeft = RightToLeft.Yes,
                Padding = new Padding(0, 4, 0, 4)
            };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            root.Controls.Add(body, 0, 1);

            body.Controls.Add(CreateOptionsGroup(), 0, 0);
            body.Controls.Add(CreatePreviewGroup(), 1, 0);
            root.Controls.Add(CreateFooter(), 0, 2);

            SetAcceptButtonForPageEntry();
        }

        private Control CreateOptionsGroup()
        {
            var group = new GroupBox
            {
                Text = "تنظیمات چاپ",
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                RightToLeft = RightToLeft.Yes
            };
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, RightToLeft = RightToLeft.Yes };
            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 13,
                RightToLeft = RightToLeft.Yes,
                Padding = new Padding(2)
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 37));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 63));
            for (var i = 0; i < 11; i++) table.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _printerCombo = CreateCombo();
            _printerCombo.SelectedIndexChanged += delegate { LoadPaperSizes(); UpdatePlan(); };
            AddField(table, 0, "چاپگر", _printerCombo);

            _copiesBox = new NumericUpDown { Minimum = 1, Maximum = 99, Value = 1, Width = 90, Anchor = AnchorStyles.Right };
            _copiesBox.ValueChanged += delegate { UpdatePlan(); };
            AddField(table, 1, "تعداد نسخه", _copiesBox);

            _paperCombo = CreateCombo();
            _paperCombo.SelectedIndexChanged += delegate { UpdatePlan(); };
            AddField(table, 2, "اندازهٔ کاغذ", _paperCombo);

            _orientationCombo = CreateCombo();
            _orientationCombo.Items.Add(new OptionItem<OrientationMode>("خودکار از PDF", OrientationMode.Auto));
            _orientationCombo.Items.Add(new OptionItem<OrientationMode>("عمودی", OrientationMode.Portrait));
            _orientationCombo.Items.Add(new OptionItem<OrientationMode>("افقی", OrientationMode.Landscape));
            _orientationCombo.SelectedIndex = 0;
            _orientationCombo.SelectedIndexChanged += delegate { UpdatePlan(); };
            AddField(table, 3, "جهت صفحه", _orientationCombo);

            _rangeBox = new TextBox { Text = "همه", Dock = DockStyle.Fill, TextAlign = HorizontalAlignment.Right };
            _rangeBox.TextChanged += delegate { UpdatePlan(); };
            AddField(table, 4, "بازهٔ صفحه", _rangeBox);

            _selectionCombo = CreateCombo();
            _selectionCombo.Items.Add(new OptionItem<PageSelection>("همهٔ صفحه‌ها", PageSelection.All));
            _selectionCombo.Items.Add(new OptionItem<PageSelection>("فقط فرد", PageSelection.Odd));
            _selectionCombo.Items.Add(new OptionItem<PageSelection>("فقط زوج", PageSelection.Even));
            _selectionCombo.SelectedIndex = 0;
            _selectionCombo.SelectedIndexChanged += delegate { UpdatePlan(); };
            AddField(table, 5, "انتخاب صفحه", _selectionCombo);

            _reverseCheck = new CheckBox { Text = "چاپ ترتیب انتخاب‌شده از آخر به اول", AutoSize = true, Anchor = AnchorStyles.Right };
            _reverseCheck.CheckedChanged += delegate { UpdatePlan(); };
            AddWideField(table, 6, _reverseCheck);

            _reverseEvenCheck = new CheckBox
            {
                Text = "در مرحلهٔ دوم، زوج‌ها را برعکس چاپ کن",
                AutoSize = true,
                Anchor = AnchorStyles.Right
            };
            _reverseEvenCheck.CheckedChanged += delegate { UpdatePlan(); };
            AddWideField(table, 7, _reverseEvenCheck);

            _scaleCombo = CreateCombo();
            _scaleCombo.Items.Add(new OptionItem<PrintScaleMode>("Fit؛ جا شدن کامل", PrintScaleMode.Fit));
            _scaleCombo.Items.Add(new OptionItem<PrintScaleMode>("اندازهٔ واقعی ۱۰۰٪", PrintScaleMode.ActualSize));
            _scaleCombo.Items.Add(new OptionItem<PrintScaleMode>("درصد دلخواه نسبت به Fit", PrintScaleMode.Custom));
            _scaleCombo.SelectedIndex = 0;
            _scaleCombo.SelectedIndexChanged += delegate { UpdatePlan(); UpdateScaleEnabled(); };
            AddField(table, 8, "مقیاس", _scaleCombo);

            var scalePanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                RightToLeft = RightToLeft.Yes,
                Padding = new Padding(0, 5, 0, 0)
            };
            _scaleBox = new NumericUpDown
            {
                Minimum = 10,
                Maximum = 200,
                Value = 100,
                DecimalPlaces = 0,
                Width = 85,
                Enabled = false
            };
            _scaleBox.ValueChanged += delegate { UpdatePlan(); };
            scalePanel.Controls.Add(new Label { Text = "%", AutoSize = true, Margin = new Padding(4, 6, 2, 0) });
            scalePanel.Controls.Add(_scaleBox);
            AddField(table, 9, "درصد مقیاس", scalePanel);

            _grayscaleCheck = new CheckBox { Text = "چاپ خاکستری (سیاه‌وسفید)", AutoSize = true, Anchor = AnchorStyles.Right };
            _grayscaleCheck.CheckedChanged += delegate { UpdatePlan(); };
            AddWideField(table, 10, _grayscaleCheck);

            _planLabel = new Label
            {
                Text = "یک فایل PDF انتخاب کنید.",
                AutoSize = true,
                Dock = DockStyle.Fill,
                Padding = new Padding(2, 8, 2, 8),
                ForeColor = Color.DarkSlateBlue,
                TextAlign = ContentAlignment.MiddleRight
            };
            table.Controls.Add(_planLabel, 0, 11);
            table.SetColumnSpan(_planLabel, 2);

            var note = new Label
            {
                Text = "در دستیار دورو، فیلتر «فقط فرد/فقط زوج» و Reverse نادیده گرفته می‌شوند تا هر دو روی بازه درست چاپ شوند.\nاین چاپگر تک‌رو است؛ برنامه برای چاپ دورو از دو مرحلهٔ دستی استفاده می‌کند.",
                AutoSize = true,
                Dock = DockStyle.Fill,
                Padding = new Padding(2, 6, 2, 6),
                ForeColor = Color.DimGray,
                TextAlign = ContentAlignment.MiddleRight
            };
            table.Controls.Add(note, 0, 12);
            table.SetColumnSpan(note, 2);
            scroll.Controls.Add(table);
            group.Controls.Add(scroll);
            return group;
        }

        private Control CreatePreviewGroup()
        {
            var group = new GroupBox
            {
                Text = "پیش‌نمایش صفحه",
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                RightToLeft = RightToLeft.Yes
            };
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                RightToLeft = RightToLeft.Yes
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            _preview = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(238, 240, 242),
                BorderStyle = BorderStyle.FixedSingle
            };
            layout.Controls.Add(_preview, 0, 0);

            var nav = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                RightToLeft = RightToLeft.Yes,
                Padding = new Padding(2, 7, 2, 2)
            };
            _nextButton = new Button { Text = "صفحهٔ بعد ⟵", Width = 120, Height = 32, Enabled = false };
            _previousButton = new Button { Text = "⟶ صفحهٔ قبل", Width = 120, Height = 32, Enabled = false };
            _pageBox = new TextBox { Width = 62, Text = "1", TextAlign = HorizontalAlignment.Center, Enabled = false, Height = 26 };
            _pageCountLabel = new Label { Text = "از ۰", AutoSize = true, Margin = new Padding(5, 8, 5, 0) };
            _previousButton.Click += delegate { ChangePage(-1); };
            _nextButton.Click += delegate { ChangePage(1); };
            _pageBox.KeyDown += OnPageNumberKeyDown;
            _pageBox.Leave += delegate { GoToPageFromBox(); };
            nav.Controls.Add(_nextButton);
            nav.Controls.Add(_previousButton);
            nav.Controls.Add(new Label { Text = "شماره:", AutoSize = true, Margin = new Padding(6, 8, 1, 0) });
            nav.Controls.Add(_pageBox);
            nav.Controls.Add(_pageCountLabel);
            layout.Controls.Add(nav, 0, 1);
            group.Controls.Add(layout);
            return group;
        }

        private Control CreateFooter()
        {
            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                RightToLeft = RightToLeft.Yes,
                Padding = new Padding(0, 11, 0, 0)
            };
            _duplexButton = new Button { Text = "شروع چاپ دورو", Width = 150, Height = 40, Enabled = false };
            _printButton = new Button { Text = "چاپ عادی", Width = 125, Height = 40, Enabled = false };
            _cancelButton = new Button { Text = "لغو چاپ", Width = 105, Height = 40, Enabled = false };
            _statusLabel = new Label
            {
                Text = "آماده",
                AutoSize = false,
                Width = 550,
                Height = 38,
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(6, 0, 6, 0),
                ForeColor = Color.DarkSlateGray
            };
            _duplexButton.Click += async delegate { await StartPrintAsync(true); };
            _printButton.Click += async delegate { await StartPrintAsync(false); };
            _cancelButton.Click += delegate
            {
                if (_cancellation != null)
                {
                    _cancellation.Cancel();
                    _statusLabel.Text = "درخواست لغو ارسال شد؛ ممکن است صفحه‌های قبلی چاپ شده باشند.";
                }
            };
            footer.Controls.Add(_duplexButton);
            footer.Controls.Add(_printButton);
            footer.Controls.Add(_cancelButton);
            footer.Controls.Add(_statusLabel);
            return footer;
        }

        private static ComboBox CreateCombo()
        {
            return new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                IntegralHeight = false
            };
        }

        private static void AddField(TableLayoutPanel table, int row, string caption, Control control)
        {
            var label = new Label
            {
                Text = caption,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Margin = new Padding(3)
            };
            control.Margin = new Padding(3, 5, 3, 5);
            table.Controls.Add(label, 0, row);
            table.Controls.Add(control, 1, row);
        }

        private static void AddWideField(TableLayoutPanel table, int row, Control control)
        {
            control.Margin = new Padding(3, 7, 3, 4);
            table.Controls.Add(control, 0, row);
            table.SetColumnSpan(control, 2);
        }

        private void LoadPrinters()
        {
            var savedName = _settings.PrinterName;
            string defaultName = string.Empty;
            try { defaultName = new PrinterSettings().PrinterName; }
            catch { }

            try
            {
                foreach (string name in PrinterSettings.InstalledPrinters)
                    _printerCombo.Items.Add(name);
            }
            catch { }

            var preferred = _printerCombo.Items.Contains(savedName) ? savedName :
                _printerCombo.Items.Contains(defaultName) ? defaultName :
                (_printerCombo.Items.Count > 0 ? _printerCombo.Items[0] : null);
            if (preferred != null) _printerCombo.SelectedItem = preferred;
            if (_printerCombo.Items.Count == 0)
            {
                _statusLabel.Text = "چاپگری در ویندوز نصب نشده است.";
                _planLabel.Text = "چاپگر نصب‌شده‌ای پیدا نشد؛ ابتدا چاپگر را در ویندوز نصب کنید.";
            }
        }

        private void LoadPaperSizes()
        {
            var selectedName = _printerCombo.SelectedItem as string;
            _paperCombo.Items.Clear();
            if (string.IsNullOrWhiteSpace(selectedName))
            {
                UpdateAvailability();
                return;
            }

            try
            {
                var printer = new PrinterSettings { PrinterName = selectedName };
                foreach (PaperSize size in printer.PaperSizes)
                    _paperCombo.Items.Add(new PaperOption(size));

                var a4 = _paperCombo.Items.Cast<PaperOption>()
                    .FirstOrDefault(p => p.Paper.Kind == PaperKind.A4);
                if (a4 != null) _paperCombo.SelectedItem = a4;
                else if (_paperCombo.Items.Count > 0) _paperCombo.SelectedIndex = 0;
            }
            catch
            {
                _statusLabel.Text = "اندازه‌های کاغذ این چاپگر خوانده نشد.";
            }
            UpdateAvailability();
        }

        private void ApplySavedSettings()
        {
            _grayscaleCheck.Checked = _settings.Grayscale;
            _reverseEvenCheck.Checked = _settings.ReverseEvenPages;
            _scaleBox.Value = Math.Max(_scaleBox.Minimum, Math.Min(_scaleBox.Maximum, _settings.CustomScalePercent));

            PrintScaleMode scaleMode;
            if (!Enum.TryParse(_settings.ScaleMode, true, out scaleMode)) scaleMode = PrintScaleMode.Fit;
            SelectOption(_scaleCombo, scaleMode);
            UpdateScaleEnabled();
        }

        private static void SelectOption<T>(ComboBox combo, T value)
        {
            foreach (var item in combo.Items.Cast<object>())
            {
                var option = item as OptionItem<T>;
                if (option != null && EqualityComparer<T>.Default.Equals(option.Value, value))
                {
                    combo.SelectedItem = option;
                    return;
                }
            }
        }

        private void ChoosePdf()
        {
            using (var dialog = new OpenFileDialog
            {
                Title = "انتخاب فایل PDF",
                Filter = "فایل PDF (*.pdf)|*.pdf|همهٔ فایل‌ها (*.*)|*.*",
                CheckFileExists = true,
                Multiselect = false
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) OpenPdf(dialog.FileName);
            }
        }

        private void OpenPdf(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                ShowPdfError("فایل پیدا نشد یا دیگر در دسترس نیست.");
                return;
            }

            DocumentRenderer next = null;
            try
            {
                next = new DocumentRenderer(path);
                if (next.Pages.Count() < 1) throw new InvalidDataException("PDF صفحه‌ای ندارد.");
                var previous = _renderer;
                _renderer = next;
                next = null;
                _loadedPath = path;
                _currentPage = 1;
                if (previous != null) previous.Dispose();
                _fileLabel.Text = Path.GetFileName(path);
                _fileLabel.ToolTipTextSafe(path);
                _pageCountLabel.Text = "از " + _renderer.Pages.Count();
                _pageBox.Text = "1";
                RenderPreview();
                _statusLabel.Text = "PDF آمادهٔ چاپ است؛ صفحهٔ اول در پیش‌نمایش دیده می‌شود.";
                UpdatePlan();
                UpdateAvailability();
            }
            catch (Exception ex)
            {
                if (next != null) next.Dispose();
                ShowPdfError(ex.Message);
            }
        }

        private void ShowPdfError(string detail)
        {
            MessageBox.Show(this,
                "فایل PDF باز نشد. ممکن است فایل خراب، رمزدار یا در دسترس نباشد.\n\n" + detail,
                "خطا در باز کردن PDF", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void OnDragEnterFile(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        }

        private void EnableDropTargets(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                child.AllowDrop = true;
                child.DragEnter += OnDragEnterFile;
                child.DragDrop += OnDropFile;
                EnableDropTargets(child);
            }
        }

        private void OnDropFile(object sender, DragEventArgs e)
        {
            try
            {
                var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0) OpenPdf(files[0]);
            }
            catch (Exception ex) { ShowPdfError(ex.Message); }
        }

        private void RenderPreview()
        {
            if (_renderer == null || _renderer.Pages.Count() == 0) return;
            try
            {
                var page = _renderer.GetPage(_currentPage);
                var logical = page.GetViewSize(1.0);
                var maxDimension = Math.Max(logical.Width, logical.Height);
                var scale = Math.Min(120.0 / 72.0, 1700.0 / Math.Max(1.0, maxDimension));
                var size = page.GetViewSize(scale);
                var image = _renderer.Render(page, size);
                var old = _preview.Image;
                _preview.Image = image;
                if (old != null) old.Dispose();
                _pageBox.Text = _currentPage.ToString();
                _pageCountLabel.Text = "از " + _renderer.Pages.Count();
                _previousButton.Enabled = _currentPage > 1 && !_busy;
                _nextButton.Enabled = _currentPage < _renderer.Pages.Count() && !_busy;
            }
            catch (Exception ex)
            {
                _statusLabel.Text = "پیش‌نمایش این صفحه ممکن نشد: " + ex.Message;
            }
        }

        private void ChangePage(int delta)
        {
            if (_renderer == null || _busy) return;
            var next = _currentPage + delta;
            if (next < 1 || next > _renderer.Pages.Count()) return;
            _currentPage = next;
            RenderPreview();
        }

        private void OnPageNumberKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                GoToPageFromBox();
                e.SuppressKeyPress = true;
            }
        }

        private void SetAcceptButtonForPageEntry()
        {
            AcceptButton = null;
        }

        private void GoToPageFromBox()
        {
            if (_renderer == null || _busy) return;
            int page;
            var text = NormalizeDigits(_pageBox.Text.Trim());
            if (!int.TryParse(text, out page) || page < 1 || page > _renderer.Pages.Count())
            {
                _statusLabel.Text = "شمارهٔ صفحه باید بین ۱ و " + _renderer.Pages.Count() + " باشد.";
                _pageBox.Text = _currentPage.ToString();
                return;
            }
            _currentPage = page;
            RenderPreview();
        }

        private static string NormalizeDigits(string text)
        {
            var chars = text.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                if (chars[i] >= '\u06F0' && chars[i] <= '\u06F9') chars[i] = (char)('0' + chars[i] - '\u06F0');
                else if (chars[i] >= '\u0660' && chars[i] <= '\u0669') chars[i] = (char)('0' + chars[i] - '\u0660');
            }
            return new string(chars);
        }

        private void UpdatePlan()
        {
            if (_planLabel == null) return;
            if (_renderer == null)
            {
                _planLabel.Text = "یک فایل PDF انتخاب کنید.";
                UpdateAvailability();
                return;
            }

            try
            {
                var pages = BuildCurrentPages(false);
                var copies = (int)_copiesBox.Value;
                var sheetCount = pages.Count * copies;
                _planLabel.ForeColor = Color.DarkSlateBlue;
                _planLabel.Text = "صفحه‌های منتخب: " + pages.Count + "  |  نسخه: " + copies +
                    "  |  مصرف عادی: " + sheetCount + " برگ";
            }
            catch (Exception ex)
            {
                _planLabel.ForeColor = Color.Firebrick;
                _planLabel.Text = ex.Message;
            }
            UpdateAvailability();
        }

        private IReadOnlyList<int> BuildCurrentPages(bool forDuplex)
        {
            var selection = forDuplex ? PageSelection.All : SelectedPageSelection();
            return PageOrder.Build(_renderer.Pages.Count(), _rangeBox.Text, selection, forDuplex ? false : _reverseCheck.Checked);
        }

        private PageSelection SelectedPageSelection()
        {
            var selected = _selectionCombo.SelectedItem as OptionItem<PageSelection>;
            return selected == null ? PageSelection.All : selected.Value;
        }

        private void UpdateAvailability()
        {
            if (_printButton == null) return;
            var hasDocument = _renderer != null;
            var hasPrinter = _printerCombo != null && _printerCombo.SelectedItem != null;
            var hasPaper = _paperCombo != null && _paperCombo.SelectedItem is PaperOption;
            var validPlan = false;
            var validDuplexPlan = false;
            if (hasDocument)
            {
                try { BuildCurrentPages(false); validPlan = true; }
                catch { }
                try { BuildCurrentPages(true); validDuplexPlan = true; }
                catch { }
            }

            _openButton.Enabled = !_busy;
            _printerCombo.Enabled = !_busy && _printerCombo.Items.Count > 0;
            _paperCombo.Enabled = !_busy && hasPrinter;
            _copiesBox.Enabled = !_busy;
            _orientationCombo.Enabled = !_busy;
            _rangeBox.Enabled = !_busy;
            _selectionCombo.Enabled = !_busy;
            _reverseCheck.Enabled = !_busy;
            _reverseEvenCheck.Enabled = !_busy;
            _scaleCombo.Enabled = !_busy;
            _scaleBox.Enabled = !_busy && SelectedScaleMode() == PrintScaleMode.Custom;
            _grayscaleCheck.Enabled = !_busy;
            _pageBox.Enabled = !_busy && hasDocument;
            _previousButton.Enabled = !_busy && hasDocument && _currentPage > 1;
            _nextButton.Enabled = !_busy && hasDocument && _currentPage < (_renderer == null ? 0 : _renderer.Pages.Count());
            _printButton.Enabled = !_busy && hasDocument && hasPrinter && hasPaper && validPlan;
            _duplexButton.Enabled = !_busy && hasDocument && hasPrinter && hasPaper && validDuplexPlan;
            _cancelButton.Enabled = _busy;
        }

        private void UpdateScaleEnabled()
        {
            if (_scaleBox == null) return;
            _scaleBox.Enabled = !_busy && SelectedScaleMode() == PrintScaleMode.Custom;
        }

        private PrintScaleMode SelectedScaleMode()
        {
            var item = _scaleCombo == null ? null : _scaleCombo.SelectedItem as OptionItem<PrintScaleMode>;
            return item == null ? PrintScaleMode.Fit : item.Value;
        }

        private OrientationMode SelectedOrientation()
        {
            var item = _orientationCombo.SelectedItem as OptionItem<OrientationMode>;
            return item == null ? OrientationMode.Auto : item.Value;
        }

        private PrintBatchOptions CreateBatchOptions(int[] pageNumbers)
        {
            var paperOption = _paperCombo.SelectedItem as PaperOption;
            if (paperOption == null) throw new InvalidOperationException("برای چاپگر اندازهٔ کاغذ انتخاب کنید.");
            return new PrintBatchOptions
            {
                FilePath = _loadedPath,
                PrinterName = _printerCombo.SelectedItem as string,
                PaperName = paperOption.Paper.PaperName,
                PaperWidth = paperOption.Paper.Width,
                PaperHeight = paperOption.Paper.Height,
                Grayscale = _grayscaleCheck.Checked,
                ScaleMode = SelectedScaleMode(),
                CustomScalePercent = _scaleBox.Value,
                Orientation = SelectedOrientation(),
                PageNumbers = pageNumbers
            };
        }

        private async Task StartPrintAsync(bool duplex)
        {
            if (_busy || _renderer == null) return;
            try
            {
                var copies = (int)_copiesBox.Value;
                if (!duplex)
                {
                    var pages = BuildCurrentPages(false);
                    var expanded = RepeatForCopies(pages, copies);
                    var options = CreateBatchOptions(expanded);
                    await PrintBatchAsync(options, "چاپ عادی");
                    return;
                }

                var plan = DuplexPlanner.Build(_renderer.Pages.Count(), _rangeBox.Text, _reverseEvenCheck.Checked);
                var odd = plan.FrontPages;
                var even = plan.BackPages;
                var expectedSheets = plan.SheetCount * copies;
                var warning = plan.LastSheetBackIsBlank
                    ? "\nتعداد صفحه‌های انتخاب‌شده فرد است؛ یک روی برگه بدون پشت می‌ماند و پشت آن خالی خواهد بود."
                    : string.Empty;
                var text = "دستیار دوروی دستی آماده است.\n" +
                    "مرحلهٔ اول: " + (odd.Count * copies) + " روی فرد چاپ می‌شود.\n" +
                    "مرحلهٔ دوم: " + (even.Count * copies) + " روی زوج چاپ می‌شود.\n" +
                    "مصرف کاغذ برآوردی: " + expectedSheets + " برگ.\n" +
                    "در این حالت، فیلتر فقط فرد/فقط زوج نادیده گرفته می‌شود و بازهٔ صفحه رعایت می‌شود." + warning +
                    "\n\nچاپ مرحلهٔ اول شروع شود؟";
                if (MessageBox.Show(this, text, "تأیید چاپ دورو", MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes)
                    return;

                var firstPass = RepeatForCopies(odd, copies);
                var secondPass = RepeatForCopies(even, copies);
                var batchOptions = CreateBatchOptions(new int[0]);

                if (firstPass.Length > 0)
                {
                    batchOptions.PageNumbers = firstPass;
                    if (!await PrintBatchAsync(batchOptions, "چاپ صفحه‌های فرد")) return;
                }

                if (secondPass.Length > 0)
                {
                    var promptText = firstPass.Length > 0
                        ? (plan.LastSheetBackIsBlank
                            ? "دسته را برگردان. برگِ آخر (صفحهٔ " + odd[odd.Count - 1] + ") پشتش سفید می‌ماند؛ آن را از دسته بردار و کنار بگذار، بقیه را در سینی بگذار، بعد ادامه را بزن."
                            : "دسته را برگردان و در سینی بگذار، بعد ادامه را بزن.")
                        : "در بازهٔ انتخاب‌شده صفحهٔ فردی برای چاپ نیست. کاغذ را برای چاپ روی دیگر آماده کن، بعد ادامه را بزن.";
                    if (!DuplexContinueDialog.Show(this, promptText))
                    {
                        _statusLabel.Text = "چاپ دورو لغو شد؛ صفحه‌های چاپ‌شدهٔ مرحلهٔ اول باقی می‌مانند.";
                        return;
                    }
                    batchOptions.PageNumbers = secondPass;
                    if (!await PrintBatchAsync(batchOptions, "چاپ صفحه‌های زوج")) return;
                }

                MessageBox.Show(this, "چاپ دورو تمام شد.", "پایان چاپ", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (PageRangeException ex)
            {
                MessageBox.Show(this, ex.Message, "بازهٔ صفحه نامعتبر است", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                ShowPrintError(ex);
            }
        }

        private async Task<bool> PrintBatchAsync(PrintBatchOptions options, string title)
        {
            var source = new CancellationTokenSource();
            _cancellation = source;
            SetBusy(true);
            _statusLabel.Text = title + " آماده می‌شود...";
            try
            {
                await Task.Run(() => PrintEngine.PrintPages(options, source.Token,
                    (current, total, pageNumber) =>
                    {
                        if (IsDisposed || !IsHandleCreated) return;
                        try
                        {
                            BeginInvoke((Action)delegate
                            {
                                if (!IsDisposed)
                                    _statusLabel.Text = title + "؛ صفحهٔ PDF " + pageNumber + " — " + current + " از " + total;
                            });
                        }
                        catch { }
                    }));

                if (source.IsCancellationRequested)
                {
                    _statusLabel.Text = "چاپ لغو شد؛ ممکن است صفحه‌های قبلی در صف چاپگر باشند.";
                    return false;
                }
                _statusLabel.Text = title + " به چاپگر ارسال شد.";
                return true;
            }
            finally
            {
                _cancellation = null;
                source.Dispose();
                SetBusy(false);
            }
        }

        private static int[] RepeatForCopies(IReadOnlyList<int> pages, int copies)
        {
            var result = new List<int>(pages.Count * copies);
            for (var copy = 0; copy < copies; copy++)
                for (var i = 0; i < pages.Count; i++) result.Add(pages[i]);
            return result.ToArray();
        }

        private void SetBusy(bool value)
        {
            _busy = value;
            UpdateAvailability();
            if (!_busy && _renderer != null) RenderPreview();
        }

        private void ShowPrintError(Exception ex)
        {
            _statusLabel.Text = "چاپ با خطا روبه‌رو شد.";
            MessageBox.Show(this,
                "چاپ انجام نشد. روشن و متصل بودن چاپگر، وجود کاغذ و آماده بودن صف چاپ را بررسی کنید.\n\n" + ex.Message,
                "خطای چاپ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_busy)
            {
                e.Cancel = true;
                if (_cancellation != null) _cancellation.Cancel();
                _statusLabel.Text = "برای بستن برنامه، ابتدا لغو چاپ را کامل کنید.";
                return;
            }

            try
            {
                var printer = _printerCombo.SelectedItem as string;
                _settings.PrinterName = printer ?? string.Empty;
                _settings.Grayscale = _grayscaleCheck.Checked;
                _settings.ScaleMode = SelectedScaleMode().ToString();
                _settings.CustomScalePercent = _scaleBox.Value;
                _settings.ReverseEvenPages = _reverseEvenCheck.Checked;
                _settings.Save();
            }
            catch { }

            if (_renderer != null)
            {
                _renderer.Dispose();
                _renderer = null;
            }
            if (_preview.Image != null)
            {
                _preview.Image.Dispose();
                _preview.Image = null;
            }
        }

        private void SetReverseEvenDefault()
        {
            // The persisted value defaults to true on first run; this helper is kept separate
            // to make the default choice explicit if the setting model is extended later.
            _settings.ReverseEvenPages = true;
        }

        private sealed class OptionItem<T>
        {
            public OptionItem(string text, T value) { Text = text; Value = value; }
            public string Text { get; private set; }
            public T Value { get; private set; }
            public override string ToString() { return Text; }
        }

        private sealed class PaperOption
        {
            public PaperOption(PaperSize paper) { Paper = paper; }
            public PaperSize Paper { get; private set; }
            public override string ToString() { return Paper.PaperName; }
        }

        private sealed class DuplexContinueDialog : Form
        {
            private bool _continue;

            private DuplexContinueDialog(string message)
            {
                Text = "ادامهٔ چاپ دورو";
                FormBorderStyle = FormBorderStyle.FixedDialog;
                StartPosition = FormStartPosition.CenterParent;
                MinimizeBox = false;
                MaximizeBox = false;
                ShowInTaskbar = false;
                RightToLeft = RightToLeft.Yes;
                RightToLeftLayout = true;
                ClientSize = new Size(500, 175);

                var label = new Label
                {
                    Text = message,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Padding = new Padding(18),
                    Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 12f, FontStyle.Regular)
                };
                var buttons = new FlowLayoutPanel
                {
                    Dock = DockStyle.Bottom,
                    Height = 55,
                    FlowDirection = FlowDirection.RightToLeft,
                    RightToLeft = RightToLeft.Yes,
                    Padding = new Padding(8)
                };
                var continueButton = new Button { Text = "ادامه: چاپ زوج‌ها", Width = 160, Height = 34, DialogResult = DialogResult.Yes };
                var cancelButton = new Button { Text = "لغو", Width = 95, Height = 34, DialogResult = DialogResult.No };
                continueButton.Click += delegate { _continue = true; Close(); };
                cancelButton.Click += delegate { _continue = false; Close(); };
                buttons.Controls.Add(continueButton);
                buttons.Controls.Add(cancelButton);
                Controls.Add(label);
                Controls.Add(buttons);
                AcceptButton = continueButton;
                CancelButton = cancelButton;
            }

            public static bool Show(IWin32Window owner, string message)
            {
                using (var dialog = new DuplexContinueDialog(message))
                {
                    dialog.ShowDialog(owner);
                    return dialog._continue;
                }
            }
        }
    }

    internal static class LabelExtensions
    {
        public static void ToolTipTextSafe(this Label label, string text)
        {
            // Keep the full path available to assistive tools and avoid adding a tooltip component.
            label.AccessibleDescription = text;
        }
    }
}
