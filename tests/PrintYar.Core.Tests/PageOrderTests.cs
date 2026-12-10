using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PrintYar.Core;

namespace PrintYar.Core.Tests
{
    [TestClass]
    public class PageOrderTests
    {
        [TestMethod]
        public void OddPagesFromOneToTen()
        {
            CollectionAssert.AreEqual(
                new[] { 1, 3, 5, 7, 9 },
                PageOrder.Build(10, "1-10", PageSelection.Odd, false).ToArray());
        }

        [TestMethod]
        public void ReversedEvenPagesFromOneToTen()
        {
            CollectionAssert.AreEqual(
                new[] { 10, 8, 6, 4, 2 },
                PageOrder.Build(10, "1-10", PageSelection.Even, true).ToArray());
        }

        [TestMethod]
        public void DescendingRangeKeepsItsDirection()
        {
            CollectionAssert.AreEqual(
                Enumerable.Range(1, 36).Reverse().ToArray(),
                PageOrder.Build(36, "36-1", PageSelection.All, false).ToArray());
        }

        [TestMethod]
        public void CombinedRangeCanBeReversed()
        {
            CollectionAssert.AreEqual(
                new[] { 12, 11, 10, 9, 8, 5, 3 },
                PageOrder.Build(12, "3,5,8-12", PageSelection.All, true).ToArray());
        }

        [TestMethod]
        [ExpectedException(typeof(PageRangeException))]
        public void RejectsOutOfRangePageNumbers()
        {
            PageOrder.Build(10, "3,11-12", PageSelection.All, false);
        }

        [TestMethod]
        public void DuplexPlanReversesBacksAndCountsSheets()
        {
            var plan = DuplexPlanner.Build(10, "1-10", true);
            CollectionAssert.AreEqual(new[] { 1, 3, 5, 7, 9 }, plan.FrontPages.ToArray());
            CollectionAssert.AreEqual(new[] { 10, 8, 6, 4, 2 }, plan.BackPages.ToArray());
            Assert.AreEqual(5, plan.SheetCount);
            Assert.IsFalse(plan.LastSheetBackIsBlank);
        }

        [TestMethod]
        public void DuplexPlanOddCountLeavesLastBackBlank()
        {
            var plan = DuplexPlanner.Build(5, "همه", true);
            CollectionAssert.AreEqual(new[] { 1, 3, 5 }, plan.FrontPages.ToArray());
            CollectionAssert.AreEqual(new[] { 4, 2 }, plan.BackPages.ToArray());
            Assert.AreEqual(3, plan.SheetCount);
            Assert.IsTrue(plan.LastSheetBackIsBlank);
        }

        [TestMethod]
        public void AcceptsPersianDigitsAndDeduplicatesOverlaps()
        {
            CollectionAssert.AreEqual(
                new[] { 1, 2, 3, 4 },
                PageOrder.Build(10, "۱-۳,۳-۴", PageSelection.All, false).ToArray());
        }
    }
}
