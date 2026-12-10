using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Linq;
using System.Threading;
using Cube.Pdf;
using Cube.Pdf.Extensions;
using Cube.Pdf.Pdfium;

namespace PrintYar.App
{
    public enum PrintScaleMode
    {
        Fit,
        ActualSize,
        Custom
    }

    public enum OrientationMode
    {
        Auto,
        Portrait,
        Landscape
    }

    public sealed class PrintBatchOptions
    {
        public string FilePath { get; set; }
        public string PrinterName { get; set; }
        public string PaperName { get; set; }
        public int PaperWidth { get; set; }
        public int PaperHeight { get; set; }
        public bool Grayscale { get; set; }
        public PrintScaleMode ScaleMode { get; set; }
        public decimal CustomScalePercent { get; set; }
        public OrientationMode Orientation { get; set; }
        public int[] PageNumbers { get; set; }
    }

    /// <summary>
    /// Executes one print pass. Each page is rendered just before it is sent to the spooler,
    /// so memory use stays bounded for large PDFs.
    /// </summary>
    public static class PrintEngine
    {
        private const int RenderDpi = 300;
        private const int MarginHundredthsInch = 25;

        public static void PrintPages(PrintBatchOptions options, CancellationToken cancellationToken,
            Action<int, int, int> progress)
        {
            if (options == null) throw new ArgumentNullException("options");
            if (options.PageNumbers == null || options.PageNumbers.Length == 0)
                throw new InvalidOperationException("صفحه‌ای برای چاپ انتخاب نشده است.");

            using (var renderer = new DocumentRenderer(options.FilePath))
            using (var document = new PrintDocument())
            {
                if (renderer.Pages.Count() < 1)
                    throw new InvalidOperationException("فایل PDF صفحه‌ای برای چاپ ندارد.");

                document.DocumentName = System.IO.Path.GetFileName(options.FilePath);
                document.PrinterSettings.PrinterName = options.PrinterName;
                document.PrinterSettings.Copies = 1; // Copies are expanded in page order for predictable collation.
                document.PrinterSettings.Collate = false;
                if (!document.PrinterSettings.IsValid)
                    throw new InvalidPrinterException(document.PrinterSettings);

                var selectedPaper = document.PrinterSettings.PaperSizes
                    .Cast<PaperSize>()
                    .FirstOrDefault(p => p.PaperName == options.PaperName &&
                                         p.Width == options.PaperWidth && p.Height == options.PaperHeight);
                if (selectedPaper == null)
                    throw new InvalidOperationException("اندازهٔ کاغذ انتخاب‌شده دیگر برای این چاپگر در دسترس نیست.");

                document.PrintController = new StandardPrintController();
                document.OriginAtMargins = false;
                var pageIndex = 0;

                document.QueryPageSettings += delegate(object sender, QueryPageSettingsEventArgs e)
                {
                    e.PageSettings.PaperSize = selectedPaper;
                    e.PageSettings.Margins = new Margins(MarginHundredthsInch, MarginHundredthsInch,
                        MarginHundredthsInch, MarginHundredthsInch);
                    if (pageIndex >= options.PageNumbers.Length) return;

                    var page = renderer.GetPage(options.PageNumbers[pageIndex]);
                    var size = page.GetViewSize(1.0);
                    e.PageSettings.Landscape = options.Orientation == OrientationMode.Landscape ||
                        (options.Orientation == OrientationMode.Auto && size.Width > size.Height);
                };

                document.PrintPage += delegate(object sender, PrintPageEventArgs e)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        e.Cancel = true;
                        e.HasMorePages = false;
                        return;
                    }

                    if (pageIndex >= options.PageNumbers.Length)
                    {
                        e.HasMorePages = false;
                        return;
                    }

                    var pageNumber = options.PageNumbers[pageIndex];
                    if (pageNumber < 1 || pageNumber > renderer.Pages.Count())
                        throw new InvalidOperationException("شمارهٔ صفحهٔ انتخاب‌شده از تعداد صفحه‌های PDF بیشتر است.");

                    var page = renderer.GetPage(pageNumber);
                    var bounds = GetSafePrintBounds(e);
                    if (bounds.Width <= 1 || bounds.Height <= 1)
                        throw new InvalidOperationException("ناحیهٔ قابل چاپ این چاپگر معتبر نیست.");

                    renderer.RenderOption = new RenderOption
                    {
                        Background = Color.White,
                        Annotation = true,
                        AntiAlias = true,
                        Print = true,
                        Grayscale = options.Grayscale
                    };

                    using (var image = RenderAtPrintResolution(renderer, page, bounds, options))
                    {
                        var pageSize = page.GetViewSize(1.0);
                        var scale = GetScale(pageSize, bounds, options);
                        var width = (float)(pageSize.Width / 72.0 * scale * 100.0);
                        var height = (float)(pageSize.Height / 72.0 * scale * 100.0);
                        var destination = new RectangleF(
                            bounds.Left + (bounds.Width - width) / 2.0f,
                            bounds.Top + (bounds.Height - height) / 2.0f,
                            width,
                            height);

                        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
                        e.Graphics.DrawImage(image, destination);
                    }

                    pageIndex++;
                    try
                    {
                        if (progress != null) progress(pageIndex, options.PageNumbers.Length, pageNumber);
                    }
                    catch
                    {
                        // A UI progress callback must never interrupt the printer spooler.
                    }
                    e.HasMorePages = pageIndex < options.PageNumbers.Length;
                };

                if (!cancellationToken.IsCancellationRequested) document.Print();
            }
        }

        private static RectangleF GetSafePrintBounds(PrintPageEventArgs e)
        {
            var margin = new RectangleF(e.MarginBounds.X, e.MarginBounds.Y,
                e.MarginBounds.Width, e.MarginBounds.Height);
            var visible = e.Graphics.VisibleClipBounds;
            var intersection = RectangleF.Intersect(margin, visible);
            return intersection.Width > 1 && intersection.Height > 1 ? intersection : margin;
        }

        private static float GetScale(SizeF pageSize, RectangleF bounds, PrintBatchOptions options)
        {
            var inchesWidth = pageSize.Width / 72.0;
            var inchesHeight = pageSize.Height / 72.0;
            if (inchesWidth <= 0 || inchesHeight <= 0)
                throw new InvalidOperationException("اندازهٔ صفحهٔ PDF معتبر نیست.");

            var fitScale = Math.Min(bounds.Width / 100.0 / inchesWidth,
                                    bounds.Height / 100.0 / inchesHeight);
            // Custom percent is relative to Fit: 105 means 5% larger than Fit,
            // trimming white margins symmetrically. Actual size is capped at Fit
            // so a larger page never loses content at the paper edge.
            double requested = options.ScaleMode == PrintScaleMode.Fit
                ? fitScale
                : options.ScaleMode == PrintScaleMode.ActualSize
                    ? Math.Min(1.0, fitScale)
                    : fitScale * (double)options.CustomScalePercent / 100.0;

            if (requested <= 0) throw new InvalidOperationException("درصد مقیاس باید بزرگ‌تر از صفر باشد.");
            return (float)requested;
        }

        private static Image RenderAtPrintResolution(DocumentRenderer renderer, Page page,
            RectangleF bounds, PrintBatchOptions options)
        {
            var pageSize = page.GetViewSize(1.0);
            var scale = GetScale(pageSize, bounds, options);
            var widthHundredths = pageSize.Width / 72.0 * scale * 100.0;
            var heightHundredths = pageSize.Height / 72.0 * scale * 100.0;
            double pixelWidthD = widthHundredths * RenderDpi / 100.0;
            double pixelHeightD = heightHundredths * RenderDpi / 100.0;
            const long maxPixels = 40L * 1000L * 1000L;
            if (pixelWidthD * pixelHeightD > maxPixels)
            {
                var factor = Math.Sqrt(maxPixels / (pixelWidthD * pixelHeightD));
                pixelWidthD *= factor;
                pixelHeightD *= factor;
            }
            var pixelWidth = Math.Max(1, (int)Math.Floor(pixelWidthD));
            var pixelHeight = Math.Max(1, (int)Math.Floor(pixelHeightD));

            // Render only the current page at the exact printed size; never cache the whole document.
            return renderer.Render(page, new SizeF(pixelWidth, pixelHeight));
        }
    }
}
