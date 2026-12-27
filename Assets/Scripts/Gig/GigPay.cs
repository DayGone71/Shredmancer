using UnityEngine;

namespace Shredmancer.Gig
{
    // What a show pays. Playing it yourself is how you get the real money and the name.
    public static class GigPay
    {
        const float FullLength = 90f; // seconds. Shorter songs pay less

        // rankLevel is WindmillRank.Level: 0 = F ... 4 = A, 5 = S, 6 = SS, 7 = SSS.
        // room: how into it the crowd was in the end, 0 to 1. came: how many people the music brought in.
        public static (int cash, int rep) For(int rankLevel, float room, int came, double seconds)
        {
            float share = Mathf.Clamp01((float)seconds / FullLength);
            float yours = Mathf.Clamp01(rankLevel / 2f); // nobody thanks you for a room the others warmed up
            float cash = 10f + 12f * rankLevel + (40f * room + 2f * came) * yours;
            float rep = 1.2f * Mathf.Max(0, rankLevel - 1) + 5f * room * yours;
            return (Mathf.RoundToInt(cash * share), Mathf.RoundToInt(rep * share));
        }
    }
}
