using System;
using FluffyClimbers.Economy;
using NUnit.Framework;

namespace FluffyClimbers.Tests.EditModeTests
{
    /// <summary>Quick Fixes 3 (owner 2026-12-10): when the game may ask for a Play Store review.</summary>
    public class ReviewPromptTests
    {
        const int Day = 20000;

        [Test]
        public void NeedsFiveWinsFifteenMinutesAndASecondDay()
        {
            Assert.IsFalse(ReviewRules.Due(4, 900, Day + 1, Day, 0, 0), "four wins");
            Assert.IsFalse(ReviewRules.Due(5, 899, Day + 1, Day, 0, 0), "not enough play");
            Assert.IsFalse(ReviewRules.Due(5, 900, Day, Day, 0, 0), "first day");
            Assert.IsFalse(ReviewRules.Due(5, 900, Day + 1, 0, 0, 0), "first day unknown");
            Assert.IsTrue(ReviewRules.Due(5, 900, Day + 1, Day, 0, 0));
        }

        [Test]
        public void AsksThreeTimesAtMostThirtyDaysApart()
        {
            Assert.IsFalse(ReviewRules.Due(50, 9000, Day + 29, Day - 100, 1, Day));
            Assert.IsTrue(ReviewRules.Due(50, 9000, Day + 30, Day - 100, 1, Day));
            Assert.IsTrue(ReviewRules.Due(50, 9000, Day + 30, Day - 100, 2, Day));
            Assert.IsFalse(ReviewRules.Due(50, 9000, Day + 400, Day - 100, 3, Day), "three times is the end");
        }

        [Test]
        public void DayNumberCountsWholeUtcDays()
        {
            Assert.AreEqual(ReviewRules.DayNumber(new DateTime(2026, 12, 10, 0, 1, 0)), ReviewRules.DayNumber(new DateTime(2026, 12, 10, 23, 59, 0)));
            Assert.AreEqual(1, ReviewRules.DayNumber(new DateTime(2026, 12, 11)) - ReviewRules.DayNumber(new DateTime(2026, 12, 10)));
        }
    }
}
