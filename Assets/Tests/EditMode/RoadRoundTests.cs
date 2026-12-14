using System;
using System.Linq;
using NUnit.Framework;
using RenkYolu.Campaign;
using UnityEngine;

namespace RenkYolu.Tests
{
    public sealed class RoadRoundTests
    {
        [TestCase(1, 8, 18)]
        [TestCase(13, 10, 20)]
        [TestCase(25, 11, 22)]
        [TestCase(37, 12, 24)]
        [TestCase(121, 12, 24)]
        public void ChapterTargetsCountOnlyLocalBestStarsAndAcceptExactTotals(int first, int half, int full)
        {
            var p = new RoadProgress(48) { unlocked = first, legacyScore = 999999 };
            if (first > 1) p.RecordWin(first - 1, 999999, 3, 0);
            Assert.AreEqual(0, p.StarGoal.Stars);
            Assert.AreEqual(half, p.StarGoal.Required);
            Assert.AreEqual(first + 5, p.StarGoal.Last);
            for (int i = 0; i < 6; i++)
                p.RecordWin(first + i, 10, 1, 0);
            Assert.AreEqual(first + 5, p.unlocked);
            Assert.IsTrue(p.StarGoal.Blocked);
            Assert.AreEqual(half - 6, p.StarGoal.Missing);
            p.RecordWin(first + 6, 9999, 3, 8);
            Assert.IsNull(p.Find(first + 6));
            for (int i = 0; i < half - 6; i++)
                p.RecordWin(first + i, 100, 2, 0);
            Assert.AreEqual(first + 6, p.unlocked);
            Assert.AreEqual(half, p.StarGoal.Stars);
            Assert.AreEqual(full, p.StarGoal.Required);
            for (int i = 6; i < 12; i++)
                p.RecordWin(first + i, 100, 2, 0);
            Assert.AreEqual(first + 12, p.unlocked);
            Assert.AreEqual(0, p.StarGoal.Stars);
            Assert.AreEqual(first + 12, p.StarGoal.First);
        }

        [Test]
        public void SecondCheckpointCanBeOpenedByImprovingTheFirstHalf()
        {
            var p = new RoadProgress(48);
            for (int i = 1; i <= 12; i++)
                p.RecordWin(i, 50, i <= 5 ? 2 : 1, 0);
            Assert.AreEqual(12, p.unlocked);
            Assert.AreEqual(1, p.StarGoal.Missing);
            Assert.IsTrue(p.StarGoal.Blocked);
            p.RecordWin(5, 300, 3, 0);
            Assert.AreEqual(13, p.unlocked);
            Assert.AreEqual(18, p.StarGoalAt(12).Stars);
            Assert.AreEqual(0, p.StarGoal.Stars);
            Assert.AreEqual(10, p.StarGoal.Required);
        }

        [Test]
        public void CheckpointPersistsAcrossReloadAndDoesNotPayTwice()
        {
            var p = new RoadProgress(48);
            p.OpenDay(739001);
            for (int i = 1; i <= 6; i++)
            {
                var round = RoadRound.Campaign(p.seed, i);
                p.Complete(round, round.Play(round.Level.Solution.ShortRoute), false);
            }
            Assert.AreEqual(7, p.TotalStars);
            Assert.AreEqual(6, p.unlocked);
            p = JsonUtility.FromJson<RoadProgress>(JsonUtility.ToJson(p));
            Assert.IsTrue(p.StarGoal.Blocked);
            long coins = p.Coins;
            var replay = RoadRound.Campaign(p.seed, 1);
            p.Complete(replay, replay.Play(replay.Level.Solution.ShortRoute), false);
            Assert.AreEqual(coins, p.Coins);
            var daily = RoadRound.Daily(p.journal.day);
            p.Complete(daily, daily.Play(daily.Level.Solution.BestRoute), false);
            var practice = RoadRound.Practice(12, 4);
            p.Complete(practice, practice.Play(practice.Level.Solution.BestRoute), false);
            Assert.AreEqual(1, p.StarGoal.Missing);
            Assert.AreEqual(6, p.unlocked);
            p.Complete(replay, replay.Play(replay.Level.Solution.BestRoute), false);
            Assert.AreEqual(7, p.unlocked);
            Assert.AreEqual(9, p.StarGoal.Stars);
            Assert.IsFalse(p.StarGoal.Blocked);
            p.Complete(replay, replay.Play(replay.Level.Solution.ShortRoute), false);
            Assert.AreEqual(7, p.unlocked);
            Assert.AreEqual(9, p.TotalStars);
        }

        [Test]
        public void ReplaysNeverSkipTheCheckpointOrRelockLegacyProgress()
        {
            var p = new RoadProgress(48);
            for (int i = 1; i <= 5; i++) p.RecordWin(i, 300, 3, 0);
            p.RecordWin(1, 600, 3, 0);
            Assert.AreEqual(6, p.unlocked);
            Assert.IsFalse(p.StarGoal.Blocked);
            p.RecordWin(6, 10, 1, 0);
            Assert.AreEqual(7, p.unlocked);
            for (int i = 7; i <= 12; i++) p.RecordWin(i, 1, 1, 0);
            Assert.AreEqual(13, p.unlocked);
            for (int i = 13; i <= 18; i++) p.RecordWin(i, 10, 1, 0);
            p.RecordWin(6, 500, 3, 0);
            Assert.AreEqual(18, p.unlocked);
            Assert.AreEqual(6, p.StarGoal.Stars);

            var legacy = new RoadProgress(8) { unlocked = 22 };
            legacy.RecordWin(21, 20, 1, 0);
            Assert.AreEqual(22, legacy.unlocked);
            legacy.RecordWin(22, 20, 1, 0);
            Assert.AreEqual(23, legacy.unlocked);
            legacy.unlocked = int.MaxValue - 1;
            Assert.AreEqual(int.MaxValue - 1, legacy.StarGoal.Last);
            legacy.unlocked = int.MaxValue;
            legacy.RecordWin(int.MaxValue, 123, 3, 0);
            Assert.IsFalse(legacy.StarGoal.Active);
        }

        [Test]
        public void DailyTrailsHaveReachableBeaconsAndAnExactMaximum()
        {
            int blockedShortcuts = 0;
            for (int day = 739000; day < 739365; day++)
            {
                RoadRound puzzle = RoadRound.Daily(day);
                RoadLevel level = puzzle.Level;
                Assert.That(puzzle.BeaconCount, Is.InRange(1, 3));
                Assert.That(puzzle.Beacons & 1UL, Is.Zero);
                RoadRun best = puzzle.Play(level.Solution.BestRoute);
                Assert.That(best.Won, Is.True);
                Assert.That(best.Score, Is.EqualTo(level.Solution.Maximum));
                Assert.That(best.Shards, Is.EqualTo(level.Board.Size >= 5 ? 2 : 1));
                if (puzzle.Play(level.Solution.ShortRoute).Failure == RoadFailure.MissedBeacon)
                    blockedShortcuts++;
            }
            Assert.That(blockedShortcuts, Is.GreaterThan(250));
            RoadRound a = RoadRound.Daily(739050);
            RoadRound b = RoadRound.Daily(739050);
            Assert.That(a.Beacons, Is.EqualTo(b.Beacons));
            Assert.That(a.Level.Solution.BestRoute, Is.EqualTo(b.Level.Solution.BestRoute));
        }

        [Test]
        public void DailyRewardsAndStreakSurviveReloadAndCalendarChanges()
        {
            var progress = new RoadProgress(12);
            const int day = 739000;
            progress.OpenDay(day);
            RoadRound puzzle = RoadRound.Daily(day);
            RoadRun run = puzzle.Play(puzzle.Level.Solution.BestRoute);
            progress.Complete(puzzle, run, false);
            Assert.That(progress.TotalShards, Is.EqualTo(5 + run.Shards + progress.journal.Completed * 2));
            progress = JsonUtility.FromJson<RoadProgress>(JsonUtility.ToJson(progress));
            for (int i = 0; i < 6; i++)
                progress.Complete(puzzle, run, false);
            Assert.That(progress.TotalShards, Is.EqualTo(5 + run.Shards + progress.journal.Completed * 2));
            Assert.That(progress.unlocked, Is.EqualTo(1));
            Assert.That(progress.TotalScore, Is.Zero);
            Assert.That(progress.trailStreak, Is.EqualTo(1));
            Assert.That(progress.OpenDay(day - 1), Is.False);
            Assert.That(progress.OpenDay(day + 1), Is.True);
            Assert.That(progress.journal.wins, Is.Zero);
            progress.Complete(puzzle, run, false);
            Assert.That(progress.journal.stars, Is.Zero);
            RoadRound next = RoadRound.Daily(day + 1);
            progress.Complete(next, next.Play(next.Level.Solution.BestRoute), false);
            Assert.That(progress.trailStreak, Is.EqualTo(2));
            progress.OpenDay(day + 3);
            Assert.That(progress.trailStreak, Is.Zero);
            Assert.That(progress.longestStreak, Is.EqualTo(2));
            Assert.That(progress.trailsCleared, Is.EqualTo(2));
        }

        [Test]
        public void CampaignBeaconBonusIsOptionalAndOnlyPaysOnce()
        {
            var progress = new RoadProgress(42) { unlocked = 5 };
            RoadRound stage = RoadRound.Campaign(progress.seed, 5);
            RoadRun shortRun = stage.Play(stage.Level.Solution.ShortRoute);
            Assert.That(shortRun.Won, Is.True);
            progress.Complete(stage, shortRun, false);
            RoadRun best = stage.Play(stage.Level.Solution.BestRoute);
            progress.Complete(stage, best, false);
            progress.Complete(stage, best, false);
            Assert.That(progress.Find(5).beaconsCleared, Is.True);
            Assert.That(progress.rewardShards, Is.EqualTo(2));
            Assert.That(progress.unlocked, Is.EqualTo(6));
        }

        [Test]
        public void PracticeAndLossesNeverCreditWinsOrQuests()
        {
            var progress = new RoadProgress(75);
            progress.OpenDay(739001);
            foreach (int size in Enumerable.Range(4, 4))
            {
                RoadRound round = RoadRound.Practice(123, size);
                Assert.That(round.Level.Board.Size, Is.EqualTo(size));
                progress.Complete(round, round.Play(round.Level.Solution.BestRoute), false);
            }
            RoadRound campaign = RoadRound.Campaign(progress.seed, 1);
            progress.Complete(campaign, campaign.Play(Array.Empty<int>()), false);
            Assert.That(progress.journal.wins, Is.Zero);
            Assert.That(progress.TotalShards, Is.Zero);
            var route = campaign.Play(campaign.Level.Solution.ShortRoute);
            progress.Complete(campaign, route, true);
            Assert.That(progress.journal.noPeekWins, Is.Zero);
            Assert.That(progress.journal.wins, Is.EqualTo(1));
        }

        [Test]
        public void TwoHundredCampaignWinsKeepTheTrailAndBestScoresAcrossReloads()
        {
            var progress = new RoadProgress(86421116);
            long total = 0;
            for (int number = 1; number <= 200; number++)
            {
                Assert.That(progress.unlocked, Is.EqualTo(number));
                progress.OpenDay(739000 + (number - 1) / 10);
                RoadRound round = RoadRound.Campaign(progress.seed, number);
                Assert.That(round.BeaconCount > 0, Is.EqualTo(number % 5 == 0));
                RoadRun run = round.Play(round.Level.Solution.BestRoute);
                Assert.That(run.Won, Is.True);
                progress.Complete(round, run, false);
                total += run.Score;
                Assert.That(progress.Find(number).beaconsCleared, Is.EqualTo(number % 5 == 0));

                if (number % 12 == 0)
                {
                    int crystals = progress.TotalShards;
                    progress = JsonUtility.FromJson<RoadProgress>(JsonUtility.ToJson(progress));
                    Assert.That(progress.TotalShards, Is.EqualTo(crystals));
                    progress.Complete(round, round.Play(round.Level.Solution.ShortRoute), true);
                    Assert.That(progress.TotalScore, Is.EqualTo(total));
                    Assert.That(progress.TotalStars, Is.EqualTo(number * 3));
                }
            }
            Assert.That(progress.unlocked, Is.EqualTo(201));
            Assert.That(progress.trailsCleared, Is.Zero);
            Assert.That(progress.AvailableCubes, Is.EqualTo(RoadProgress.CubeCount));
        }

        [Test]
        public void OldSavesKeepTheirCubesAndNewMilestonesUnlockInOrder()
        {
            RoadProgress progress = JsonUtility.FromJson<RoadProgress>(
                "{\"seed\":8,\"cube\":3,\"unlocked\":16,\"levels\":[{\"level\":1,\"shardMask\":32767}]}");
            progress.OpenDay(739000);
            Assert.That(progress.AvailableCubes, Is.EqualTo(4));
            Assert.That(progress.cube, Is.EqualTo(3));
            for (int style = 4; style < RoadProgress.CubeCount; style++)
            {
                progress.rewardShards = RoadProgress.CubeCost(style) - 16;
                Assert.That(progress.AvailableCubes, Is.EqualTo(style));
                progress.rewardShards++;
                Assert.That(progress.AvailableCubes, Is.EqualTo(style + 1));
            }
        }
    }
}
