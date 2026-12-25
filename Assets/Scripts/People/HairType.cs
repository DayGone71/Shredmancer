namespace Shredmancer.Characters
{
    // How hair behaves. The head has one type and the beard has one. All of them are strands from the root to the tip,
    // except the flat one, which is a solid shape and never has strands.
    public sealed class HairType
    {
        public string name;
        public float reach;  // how much of its length shows: curls pull themselves up
        public float grip;   // how well gel works on it
        public float stand;  // how well it stands up without any gel. Longer hair gets too heavy for that
        public float weight; // how hard it hangs
        public float swing;  // 1 = swings forever
        public float lift;   // how far it stays off the head, in metres
        public float swirl, turn; // the size of a curl and the length of one turn, in metres. No swirl = straight
        public float flat;   // 1 = it only waves from side to side, 0 = proper ringlets
        public float fluff;  // 1 = every strand is a tuft that gets wider towards the end, which adds up to an afro
        public bool solid;   // no strands at all: a buzz cut, a flat-top or a trimmed beard, see HairCap
        public int rings;    // how finely a strand is drawn

        public static readonly HairType[] All =
        {
            new HairType { name = "Straight", rings = 8, reach = 1f, grip = 1f, weight = 1f, swing = 0.988f },
            new HairType { name = "Wavy", rings = 13, reach = 0.94f, grip = 0.85f, weight = 0.9f, swing = 0.982f, lift = 0.008f, swirl = 0.014f, turn = 0.16f, flat = 0.8f },
            new HairType { name = "Curly", rings = 22, reach = 0.75f, grip = 0.6f, weight = 0.8f, swing = 0.955f, lift = 0.022f, swirl = 0.023f, turn = 0.125f },
            new HairType { name = "Coily", rings = 9, reach = 0.55f, grip = 0.5f, stand = 0.85f, weight = 0.6f, swing = 0.94f, swirl = 0.008f, turn = 0.07f, fluff = 1f },
            new HairType { name = "Flat", solid = true, reach = 1f },
        };

        public const int Straight = 0, Wavy = 1, Curly = 2, Coily = 3, Flat = 4;
    }
}
