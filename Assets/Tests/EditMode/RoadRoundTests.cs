using System;
using System.Linq;
using NUnit.Framework;
using RenkYolu.Campaign;
using UnityEngine;

namespace RenkYolu.Tests
{
    public sealed class RoadRoundTests
    {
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
