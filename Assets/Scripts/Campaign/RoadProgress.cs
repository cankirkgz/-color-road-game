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

    // The second checkpoint includes the first six levels. Stars are never spent.
    public readonly struct RoadStarGoal
    {
        public const int ChapterSize = 12;
        public const int Half = ChapterSize / 2;

        public int First { get; }
        public int Last { get; }
        public int Required { get; }
        public int Stars { get; }
        public bool ClearedLast { get; }
        public bool Active => Required > 0;
        public int Missing => Math.Max(0, Required - Stars);
        public bool Blocked => ClearedLast && Missing > 0;
        public bool Includes(int level) => Active && level >= First && level <= Last;

        internal RoadStarGoal(int unlocked, List<RoadLevelRecord> levels)
        {
            int chapter = (unlocked - 1) / ChapterSize;
            First = chapter * ChapterSize + 1;
            bool halfway = unlocked - First < Half;
            Last = First - 1 + (halfway ? Half : ChapterSize);
            // 8/18, 10/20, 11/22, then 12/24. Two stars per level always suffice.
            int full = 18 + 2 * Math.Min(chapter, 3);
            Required = halfway ? (chapter == 0 ? 8 : full / 2) : full;
            Stars = 0;
            ClearedLast = false;
            foreach (RoadLevelRecord record in levels)
            {
                if (record.level < First || record.level > unlocked) continue;
                Stars += record.stars;
                if (record.level == Last && record.best > 0)
                    ClearedLast = true;
            }
        }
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

        // Derive the next target from saved best results. Previously opened levels stay open.
        public RoadStarGoal StarGoal => StarGoalAt(unlocked);

        // Results use the previous frontier to show the goal just reached, even after a replay.
        public RoadStarGoal StarGoalAt(int frontier) =>
            frontier < 1 || frontier > unlocked || frontier == int.MaxValue ? default : new RoadStarGoal(frontier, levels);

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

            if (unlocked == int.MaxValue)
                return;
            if (unlocked % RoadStarGoal.Half != 0)
            {
                if (level == unlocked) unlocked++;
                return;
            }

            // A replay can supply the missing stars, but never skip an unplayed checkpoint.
            RoadStarGoal goal = StarGoal;
            if (goal.ClearedLast && goal.Missing == 0)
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
