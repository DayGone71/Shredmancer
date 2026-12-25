namespace Shredmancer.Room
{
    // What a duel in the room pays. Only a win pays, and a better rank pays more.
    public static class DuelReward
    {
        // rankLevel is WindmillRank.Level: 0 = F ... 4 = A, 5 = S, 6 = SS, 7 = SSS
        public static (int cash, int rep) For(int rankLevel)
        {
            switch (rankLevel)
            {
                case 7: return (120, 12);
                case 6: return (70, 7);
                case 5: return (40, 4);
                default: return (20, 2);
            }
        }
    }
}
