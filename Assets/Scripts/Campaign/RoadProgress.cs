using System;
using System.Collections.Generic;

namespace RenkYolu.Campaign
{
    [Serializable]
    public sealed class RoadLevelRecord
    {
        public int level;
        public long best;
        public int stars;
        public long shardMask;
        public bool beaconsCleared;
    }

    [Serializable]
    public sealed partial class RoadProgress
    {
        private static readonly int[] UnlockPrices = { 0, 5, 10, 15, 25, 40, 60, 85, 115, 150, 190, 240 };
        public static int CubeCount => UnlockPrices.Length;
        public static int CubeCost(int style) => UnlockPrices[style];

        public int seed;
        public int starRulesVersion;
        public int unlocked = 1;
        public int cube;
        public bool muted;
        public long legacyScore;
        public int rewardShards;
        public const int VideoCrystals = 3;
        public const int MemoryBonusSeconds = 5;
        public const int VideosPerDay = 3;
        public bool memoryBonus;
        public bool CanClaimVideo => journal != null && journal.videosClaimed < VideosPerDay && !memoryBonus;
        public int trailStreak;
        public int longestStreak;
        public int trailsCleared;
        public RoadJournal journal;
        public List<RoadLevelRecord> levels = new List<RoadLevelRecord>();

        public long TotalScore
        {
            get
            {
                long total = legacyScore;
                foreach (RoadLevelRecord record in levels)
                    total += record.best;
                return total;
            }
        }

        public int TotalShards
        {
            get
            {
                int total = rewardShards;
                foreach (RoadLevelRecord record in levels)
                    total += CountShards(record.shardMask);
                return total;
            }
        }

        public int AvailableCubes
        {
            get
            {
                int crystals = TotalShards;
                int count = 1;
                while (count < CubeCount && crystals >= CubeCost(count))
                    count++;
                return count;
            }
        }

        public long TotalStars
        {
            get
            {
                long total = 0;
                foreach (RoadLevelRecord record in levels)
                    total += record.stars;
                return total;
            }
        }

        public RoadProgress(int worldSeed)
        {
            seed = worldSeed;
        }

        public RoadLevelRecord Find(int level) => levels.Find(record => record.level == level);

        public bool ClaimVideo()
        {
            if (!CanClaimVideo)
                return false;
            journal.videosClaimed++;
            rewardShards += VideoCrystals;
            memoryBonus = true;
            return true;
        }

        public int TakeMemoryBonus(RoadMode mode)
        {
            if (!memoryBonus || mode == RoadMode.Practice)
                return 0;
            memoryBonus = false;
            return MemoryBonusSeconds;
        }

        public bool OpenDay(int day)
        {
            if (journal != null && day <= journal.day)
                return false;

            if (journal == null || day != journal.day + 1 || journal.stars == 0)
                trailStreak = 0;
            journal = new RoadJournal { day = day };
            return true;
        }

        public void Complete(RoadRound round, RoadRun run, bool peeked)
        {
            if (!run.Won || round.Mode == RoadMode.Practice)
                return;

            int stars = round.Level.Stars(run.Score);
            if (round.Mode == RoadMode.Daily)
            {
                if (journal == null || round.Day != journal.day)
                    return;

                if (journal.stars == 0)
                {
                    trailsCleared++;
                    trailStreak++;
                    longestStreak = Math.Max(longestStreak, trailStreak);
                    rewardShards += 2;
                }
                rewardShards += Math.Max(0, stars - journal.stars);
                rewardShards += CountShards(run.ShardMask & ~journal.shardMask);
                journal.shardMask |= run.ShardMask;
                journal.stars = Math.Max(journal.stars, stars);
                journal.best = Math.Max(journal.best, run.Score);
            }
            else
            {
                int level = round.Level.Difficulty.Level;
                if (level > unlocked)
                    return;
                RecordWin(level, run.Score, stars, run.ShardMask);
                RoadLevelRecord record = Find(level);
                if (!record.beaconsCleared && round.Beacons != 0 && (run.Visited & round.Beacons) == round.Beacons)
                {
                    record.beaconsCleared = true;
                    rewardShards += 2;
                }
            }

            if (journal != null)
                rewardShards += journal.CountWin(run, stars, peeked);
        }

        public bool RefreshEarlyStars()
        {
            bool changed = false;
            foreach (RoadLevelRecord record in levels)
            {
                if (record.level < 1 || record.level > RoadDifficulty.LastRebalancedLevel)
                    continue;

                int stars = RoadGenerator.Generate(seed, record.level).Stars(record.best);
                if (stars != record.stars)
                {
                    record.stars = stars;
                    changed = true;
                }
            }

            return changed;
        }

        public void RecordWin(int level, long score, int stars, long shardMask)
        {
            if (score <= 0 || level < 1 || level > unlocked)
                return;

            RoadLevelRecord record = Find(level);
            if (record == null)
            {
                record = new RoadLevelRecord { level = level };
                levels.Add(record);
            }

            record.best = Math.Max(record.best, score);
            record.stars = Math.Max(record.stars, stars);
            record.shardMask |= shardMask;

            if (level == unlocked && unlocked < int.MaxValue)
                unlocked++;
        }

        internal static int CountShards(long mask)
        {
            var remaining = (ulong)mask;
            int count = 0;
            while (remaining != 0)
            {
                remaining &= remaining - 1;
                count++;
            }

            return count;
        }
    }
}
