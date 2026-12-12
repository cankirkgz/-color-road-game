using System.Collections.Generic;

namespace RenkYolu.Campaign
{
    // Per session. Only active play advances this clock, never a menu, pause or ad.
    public sealed class RoadAdCadence
    {
        private readonly Queue<double> impressions = new Queue<double>();
        private double elapsed;
        private double lastBreak;
        private int clears;
        private bool introduced;

        public void Play(double seconds)
        {
            if (seconds > 0 && !double.IsInfinity(seconds))
                elapsed += seconds;
        }

        public bool NewCampaignWin()
        {
            clears++;
            while (impressions.Count > 0 && elapsed - impressions.Peek() >= 600)
                impressions.Dequeue();

            double since = elapsed - lastBreak;
            return impressions.Count < 3 && since >= 90 &&
                (clears >= 3 || introduced && clears >= 2 && since >= 150);
        }

        public void InterstitialShown()
        {
            introduced = true;
            impressions.Enqueue(elapsed);
            ResetBreak();
        }

        // Choosing a video also waives the forced break, even if the ad fails or is skipped.
        public void ResetBreak()
        {
            clears = 0;
            lastBreak = elapsed;
        }
    }
}
