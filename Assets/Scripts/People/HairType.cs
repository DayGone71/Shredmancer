namespace Shredmancer.Characters
{
    // How hair behaves. The head and the beard share one.
    public sealed class HairType
    {
        public string name;
        public float curl;   // 0 = lies flat on the head, 1 = stands off it like an afro
        public float reach;  // how much of its length shows: curls pull themselves up
        public float grip;   // how well gel works on it
        public float weight; // how hard it hangs
        public float lift;   // how far long hair stays off the head, in metres
        public float swirl, turn; // the size of a curl and the length of one turn, in metres. No swirl = straight
        public float flat;   // 1 = it only waves from side to side, 0 = proper ringlets

        public static readonly HairType[] All =
        {
            new HairType { name = "Straight", curl = 0f, reach = 1f, grip = 1f, weight = 1f },
            new HairType { name = "Wavy", curl = 0.15f, lift = 0.008f, reach = 0.94f, grip = 0.85f, weight = 0.9f, swirl = 0.014f, turn = 0.16f, flat = 0.8f },
            new HairType { name = "Curly", curl = 0.34f, lift = 0.026f, reach = 0.75f, grip = 0.6f, weight = 0.7f, swirl = 0.021f, turn = 0.095f },
            new HairType { name = "Coily", curl = 1f, lift = 0.06f, reach = 0.55f, grip = 0.4f, weight = 0.5f, swirl = 0.016f, turn = 0.06f },
        };

        public const int Straight = 0, Wavy = 1, Curly = 2, Coily = 3;
    }
}
