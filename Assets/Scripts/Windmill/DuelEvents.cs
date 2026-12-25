using System;

namespace Shredmancer.Windmill
{
    // When things go off during a duel, and how much each side gets. progress runs from 0 to 1.
    public static class DuelEvents
    {
        const float LeastForLoser = 0.2f; // even a hopeless duellist gets a puff
        const float FullGap = 0.25f;      // being this far behind (25% steadiness) gets you the least

        public static bool Smoke(float progress) => (progress >= 0.30f && progress < 0.50f) || progress >= 0.90f;
        public static bool Lights(float progress) => (progress >= 0.60f && progress < 0.80f) || progress >= 0.90f;

        // 1 for whoever is ahead. The other one gets less the further behind they are.
        public static float Share(WindmillJudge me, WindmillJudge other)
        {
            if (WindmillRank.Compare(me, other) >= 0) return 1f;
            float gap = Math.Min(1f, Math.Abs(other.Steadiness - me.Steadiness) / FullGap);
            return 0.7f + (LeastForLoser - 0.7f) * gap;
        }
    }
}
