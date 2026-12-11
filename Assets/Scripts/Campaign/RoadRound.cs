using System;
using System.Collections.Generic;

namespace RenkYolu.Campaign
{
    public enum RoadMode { Campaign, Daily, Practice }

    public sealed class RoadRound
    {
        private RoadRound(RoadLevel level, RoadMode mode, int lights, int day = 0)
        {
            Level = level;
            Mode = mode;
            Day = day;
            if (lights == 0)
                return;

            // Every beacon lies on a drawn square of a maximum-scoring solution.
            // The daily constraint therefore preserves the exact maximum and star targets.
            var choices = new List<int>();
            foreach (int cell in level.Solution.BestRoute)
            {
                if (cell != RoadBoard.Start && level.Board[cell].IsRegular)
                    choices.Add(cell);
            }

            if (choices.Count > lights)
                choices.RemoveAt(choices.Count - 1);
            int count = Math.Min(lights, choices.Count);
            for (int i = 0; i < count; i++)
            {
                int index = (2 * i + 1) * choices.Count / (count * 2);
                Beacons |= RoadRules.Bit(choices[index]);
            }
        }

        public RoadLevel Level { get; }
        public RoadMode Mode { get; }
        public int Day { get; }
        public ulong Beacons { get; }
        public int BeaconCount => RoadProgress.CountShards((long)Beacons);

        public static RoadRound Campaign(int seed, int level) =>
            new RoadRound(RoadGenerator.Generate(seed, level), RoadMode.Campaign,
                level % 5 == 0 ? Math.Min(3, 1 + level / 35) : 0);

        public static RoadRound Daily(int day)
        {
            if (day <= 0)
                throw new ArgumentOutOfRangeException(nameof(day));

            // A shared offline puzzle for every UTC day, independent of campaign progress.
            int level = (day % 7) switch
            {
                0 => 4, 1 => 9, 2 => 17, 3 => 6, 4 => 14, 5 => 26, _ => 38
            };
            RoadLevel daily = RoadGenerator.Generate(unchecked(day * 486187739), level, daily: true);
            return new RoadRound(daily, RoadMode.Daily, level < 17 ? 2 : 3, day);
        }

        public static RoadRound Practice(int seed, int size)
        {
            int level = size switch
            {
                4 => 4, 5 => 20, 6 => 52, 7 => 90,
                _ => throw new ArgumentOutOfRangeException(nameof(size))
            };
            return new RoadRound(RoadGenerator.Generate(seed, level), RoadMode.Practice, 0);
        }

        public RoadRun Play(IReadOnlyList<int> path) =>
            RoadRules.Play(Level.Board, path, Mode == RoadMode.Daily ? Beacons : 0);
    }
}
