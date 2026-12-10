using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PrintYar.Core
{
    public enum PageSelection
    {
        All,
        Odd,
        Even
    }

    public sealed class PageRangeException : FormatException
    {
        public PageRangeException(string message) : base(message) { }
    }

    /// <summary>
    /// Pure page-range parsing and ordering logic. Page numbers are 1-based.
    /// </summary>
    public static class PageOrder
    {
        public static IReadOnlyList<int> Build(int totalPages, string range, PageSelection selection, bool reverse)
        {
            if (totalPages < 1)
                throw new PageRangeException("فایل PDF هیچ صفحه‌ای ندارد.");

            var requested = ParseRange(totalPages, range);
            var result = new List<int>();
            var seen = new HashSet<int>();

            foreach (var page in requested)
            {
                var matches = selection == PageSelection.All ||
                              (selection == PageSelection.Odd && page % 2 == 1) ||
                              (selection == PageSelection.Even && page % 2 == 0);
                if (matches && seen.Add(page)) result.Add(page);
            }

            if (result.Count == 0)
                throw new PageRangeException("با این بازه و فیلتر، صفحه‌ای برای چاپ پیدا نشد.");

            if (reverse) result.Reverse();
            return result.AsReadOnly();
        }

        private static IEnumerable<int> ParseRange(int totalPages, string input)
        {
            var text = NormalizeDigits(input ?? string.Empty).Trim();
            if (text.Length == 0 || text == "*" ||
                string.Equals(text, "all", StringComparison.OrdinalIgnoreCase) || text == "همه")
            {
                for (var page = 1; page <= totalPages; page++) yield return page;
                yield break;
            }

            var parts = text.Replace('،', ',').Split(',');
            var seen = new HashSet<int>();
            foreach (var rawPart in parts)
            {
                var part = rawPart.Trim();
                if (part.Length == 0) throw InvalidRange();

                var dash = part.IndexOf('-');
                int first;
                int last;
                if (dash < 0)
                {
                    first = last = ParsePageNumber(part, totalPages);
                }
                else
                {
                    if (dash == 0 || dash == part.Length - 1 || part.IndexOf('-', dash + 1) >= 0)
                        throw InvalidRange();
                    first = ParsePageNumber(part.Substring(0, dash).Trim(), totalPages);
                    last = ParsePageNumber(part.Substring(dash + 1).Trim(), totalPages);
                }

                var step = first <= last ? 1 : -1;
                for (var page = first; ; page += step)
                {
                    if (seen.Add(page)) yield return page;
                    if (page == last) break;
                }
            }
        }

        private static int ParsePageNumber(string value, int totalPages)
        {
            int page;
            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out page) ||
                page < 1 || page > totalPages)
                throw InvalidRange();
            return page;
        }

        private static string NormalizeDigits(string value)
        {
            var chars = value.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                if (chars[i] >= '\u06F0' && chars[i] <= '\u06F9')
                    chars[i] = (char)('0' + chars[i] - '\u06F0');
                else if (chars[i] >= '\u0660' && chars[i] <= '\u0669')
                    chars[i] = (char)('0' + chars[i] - '\u0660');
                else if (chars[i] == '\u2013' || chars[i] == '\u2014' || chars[i] == '\u2212')
                    chars[i] = '-';
            }
            return new string(chars);
        }

        private static PageRangeException InvalidRange()
        {
            return new PageRangeException("بازهٔ صفحه نامعتبر است. نمونهٔ درست: ۱-۱۰ یا ۳،۵،۸-۱۲؛ شماره‌ها باید بین ۱ و تعداد صفحه‌های PDF باشند.");
        }
    }

    public sealed class DuplexPlan
    {
        public DuplexPlan(IReadOnlyList<int> fronts, IReadOnlyList<int> backs, int sheets, bool lastBackBlank)
        { FrontPages = fronts; BackPages = backs; SheetCount = sheets; LastSheetBackIsBlank = lastBackBlank; }
        public IReadOnlyList<int> FrontPages { get; private set; }
        public IReadOnlyList<int> BackPages { get; private set; }
        public int SheetCount { get; private set; }
        public bool LastSheetBackIsBlank { get; private set; }
    }

    public static class DuplexPlanner
    {
        public static DuplexPlan Build(int totalPages, string range, bool reverseBackPages)
        {
            var fronts = PageOrder.Build(totalPages, range, PageSelection.Odd, false);
            List<int> backs;
            try { backs = new List<int>(PageOrder.Build(totalPages, range, PageSelection.Even, false)); }
            catch (PageRangeException) { backs = new List<int>(); }
            if (reverseBackPages) backs.Reverse();
            var sheets = Math.Max(fronts.Count, backs.Count);
            return new DuplexPlan(fronts, backs.AsReadOnly(), sheets, fronts.Count > backs.Count);
        }
    }
}
