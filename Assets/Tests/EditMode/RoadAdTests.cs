using System.Collections.Generic;
using NUnit.Framework;
using RenkYolu.Campaign;
using UnityEngine;

namespace RenkYolu.Tests
{
    public sealed class RoadAdTests
    {
        [TestCase(20, new[] { 5, 10, 15 })]
        [TestCase(35, new[] { 3, 6, 9 })]
        [TestCase(80, new[] { 3, 5, 7 })]
        public void TenMinutesAtDifferentPlayerSpeeds(int seconds, int[] expected)
        {
            var cadence = new RoadAdCadence();
            var seen = new List<int>();
            for (int level = 1; level * seconds <= 600; level++)
            {
                cadence.Play(seconds);
                if (!cadence.NewCampaignWin())
                    continue;
                seen.Add(level);
                cadence.InterstitialShown();
            }
            CollectionAssert.AreEqual(expected, seen);
        }

        [Test]
        public void CooldownStartsOnDisplayAndTheTenMinuteLimitRolls()
        {
            var cadence = new RoadAdCadence();
            for (int i = 0; i < 3; i++)
            {
                cadence.Play(89);
                Assert.IsFalse(cadence.NewCampaignWin());
                Assert.IsFalse(cadence.NewCampaignWin());
                Assert.IsFalse(cadence.NewCampaignWin());
                cadence.Play(1);
                Assert.IsTrue(cadence.NewCampaignWin());
                // An unavailable ad doesn't count as an impression.
                Assert.IsTrue(cadence.NewCampaignWin());
                cadence.InterstitialShown();
            }
            cadence.Play(419);
            Assert.IsFalse(cadence.NewCampaignWin());
            Assert.IsFalse(cadence.NewCampaignWin());
            Assert.IsFalse(cadence.NewCampaignWin());
            cadence.Play(1);
            Assert.IsTrue(cadence.NewCampaignWin());
        }

        [Test]
        public void AVideoCancelsTheNextBreakAndRestartsTheClock()
        {
            var cadence = new RoadAdCadence();
            cadence.Play(200);
            Assert.IsFalse(cadence.NewCampaignWin());
            Assert.IsFalse(cadence.NewCampaignWin());
            Assert.IsTrue(cadence.NewCampaignWin());
            cadence.ResetBreak();
            cadence.Play(85);
            Assert.IsFalse(cadence.NewCampaignWin());
            Assert.IsFalse(cadence.NewCampaignWin());
            Assert.IsFalse(cadence.NewCampaignWin());
            cadence.Play(5);
            Assert.IsTrue(cadence.NewCampaignWin());
        }

        [Test]
        public void VideoPersistsWithoutChangingScoreAndDoesNotStackOrExpireInPractice()
        {
            var progress = new RoadProgress(345);
            progress.OpenDay(1234);
            progress.RecordWin(1, 20, 1, 0);
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(progress.ClaimVideo());
                progress = JsonUtility.FromJson<RoadProgress>(JsonUtility.ToJson(progress));
                Assert.IsFalse(progress.ClaimVideo());
                Assert.AreEqual(0, progress.TakeMemoryBonus(RoadMode.Practice));
                Assert.AreEqual(5, progress.TakeMemoryBonus(i == 1 ? RoadMode.Daily : RoadMode.Campaign));
                Assert.AreEqual(0, progress.TakeMemoryBonus(RoadMode.Campaign));
            }
            Assert.AreEqual(20, progress.TotalScore);
            Assert.AreEqual(1, progress.TotalStars);
            Assert.AreEqual(9, progress.TotalShards);
            Assert.IsFalse(progress.ClaimVideo());
            progress.OpenDay(1233);
            Assert.IsFalse(progress.ClaimVideo());
            progress.OpenDay(1235);
            Assert.IsTrue(progress.ClaimVideo());
        }
    }
}
