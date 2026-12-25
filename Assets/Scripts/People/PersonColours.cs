using UnityEngine;

namespace Shredmancer.Characters
{
    // The colours the creator offers and the dice pick from.
    public static class PersonColours
    {
        public static readonly Color[] Skin =
        {
            new Color(0.93f, 0.78f, 0.69f), new Color(0.88f, 0.68f, 0.55f), new Color(0.81f, 0.60f, 0.40f), new Color(0.71f, 0.48f, 0.34f),
            new Color(0.58f, 0.38f, 0.26f), new Color(0.45f, 0.28f, 0.19f), new Color(0.32f, 0.20f, 0.14f), new Color(0.86f, 0.84f, 0.80f),
        };

        public static readonly Color[] Eyes =
        {
            new Color(0.30f, 0.17f, 0.08f), new Color(0.45f, 0.29f, 0.12f), new Color(0.42f, 0.44f, 0.20f), new Color(0.22f, 0.45f, 0.26f),
            new Color(0.25f, 0.47f, 0.70f), new Color(0.50f, 0.62f, 0.70f), new Color(0.40f, 0.42f, 0.45f),
        };

        // The first ones grow by themselves, the rest come out of a bottle.
        public const int NaturalHair = 8;
        public static readonly Color[] Hair =
        {
            new Color(0.06f, 0.05f, 0.06f), new Color(0.13f, 0.08f, 0.06f), new Color(0.25f, 0.14f, 0.08f), new Color(0.40f, 0.24f, 0.12f),
            new Color(0.72f, 0.54f, 0.28f), new Color(0.58f, 0.22f, 0.08f), new Color(0.48f, 0.47f, 0.47f), new Color(0.82f, 0.80f, 0.76f),
            new Color(0.70f, 0.05f, 0.08f), new Color(0.90f, 0.25f, 0.55f), new Color(0.40f, 0.12f, 0.60f), new Color(0.10f, 0.28f, 0.75f),
            new Color(0.08f, 0.60f, 0.60f), new Color(0.20f, 0.65f, 0.15f), new Color(0.95f, 0.45f, 0.05f), new Color(0.95f, 0.85f, 0.20f),
        };
    }
}
