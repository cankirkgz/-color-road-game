using System;

namespace RenkYolu.Campaign
{
    public enum RoadQuest { Wins, NoPeek, LongRoute, Combo, TwoStars, Crystals }

    [Serializable]
    public sealed class RoadJournal
    {
        public const int QuestReward = 2;
        public int day;
        public long best;
        public int stars;
        public long shardMask;
        public int wins;
        public int noPeekWins;
        public int longestRoute;
        public int topCombo;
        public int bestStars;
        public int crystals;
        public int videosClaimed;
        public int shopVideos;

        public static int Today => (int)(DateTime.UtcNow.Ticks / TimeSpan.TicksPerDay);

        public RoadQuest Quest(int index) => index switch
        {
            0 => day % 2 == 0 ? RoadQuest.Wins : RoadQuest.NoPeek,
            1 => day / 2 % 2 == 0 ? RoadQuest.LongRoute : RoadQuest.Combo,
            2 => day / 4 % 2 == 0 ? RoadQuest.TwoStars : RoadQuest.Crystals,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        public static int Target(RoadQuest quest) => quest switch
        {
            RoadQuest.Wins => 3,
            RoadQuest.NoPeek => 2,
            RoadQuest.LongRoute => 8,
            RoadQuest.Combo => 4,
            RoadQuest.TwoStars => 2,
            RoadQuest.Crystals => 2,
            _ => throw new ArgumentOutOfRangeException(nameof(quest))
        };

        public int Value(RoadQuest quest) => quest switch
        {
            RoadQuest.Wins => wins,
            RoadQuest.NoPeek => noPeekWins,
            RoadQuest.LongRoute => longestRoute,
            RoadQuest.Combo => topCombo,
            RoadQuest.TwoStars => bestStars,
            RoadQuest.Crystals => crystals,
            _ => throw new ArgumentOutOfRangeException(nameof(quest))
        };

        public int Completed
        {
            get
            {
                int count = 0;
                for (int i = 0; i < 3; i++)
                {
                    RoadQuest quest = Quest(i);
                    if (Value(quest) >= Target(quest))
                        count++;
                }
                return count;
            }
        }

        internal int CountWin(RoadRun run, int earnedStars, bool peeked)
        {
            int before = Completed;
            wins++;
            if (!peeked)
                noPeekWins++;
            crystals += run.Shards;
            bestStars = Math.Max(bestStars, earnedStars);
            longestRoute = Math.Max(longestRoute, RoadProgress.CountShards((long)run.Visited));
            foreach (RoadStep step in run.Steps)
                topCombo = Math.Max(topCombo, step.Combo);

            return (Completed - before) * QuestReward;
        }
    }
}
