using UnityEngine;

namespace Shredmancer.Windmill
{
    // How the stage lights look for each genre.
    public class LightLook
    {
        public string genre;       // spelled the same as in the tab editor's genre list
        public Color left, right;  // the two coloured stage lights, and the beams
        public Color smoke;
        public float sweepBeats;   // beats for a beam to swing across and back
        public float sweepDegrees; // how far it swings
        public float pulse;        // 0 = steady glow, 1 = hits hard on every beat
    }

    public static class LightLooks
    {
        // To change a look, change its line. Colours are red, green, blue from 0 to 1.
        public static readonly LightLook[] All =
        {
            Look("Heavy Metal",     C(1.00f, 0.10f, 0.08f), C(0.22f, 0.25f, 1.00f), C(0.75f, 0.72f, 0.75f), 4f, 24f, 0.6f),
            Look("Thrash Metal",    C(1.00f, 0.35f, 0.05f), C(1.00f, 0.90f, 0.75f), C(0.75f, 0.70f, 0.62f), 2f, 32f, 1.0f),
            Look("Black Metal",     C(0.45f, 0.60f, 1.00f), C(0.80f, 0.90f, 1.00f), C(0.72f, 0.78f, 0.88f), 16f, 8f, 0.1f),
            Look("Death Metal",     C(0.90f, 0.03f, 0.03f), C(0.25f, 0.75f, 0.10f), C(0.60f, 0.52f, 0.48f), 2f, 26f, 1.0f),
            Look("Doom Metal",      C(0.45f, 0.10f, 0.75f), C(0.20f, 0.55f, 0.15f), C(0.62f, 0.56f, 0.70f), 16f, 14f, 0.3f),
            Look("Drone",           C(0.80f, 0.25f, 0.05f), C(0.45f, 0.08f, 0.05f), C(0.70f, 0.55f, 0.45f), 32f, 5f, 0.0f),
            Look("Stoner Metal",    C(0.35f, 0.85f, 0.15f), C(1.00f, 0.50f, 0.05f), C(0.62f, 0.72f, 0.55f), 8f, 26f, 0.2f),
            Look("Prog Metal",      C(0.00f, 0.80f, 0.75f), C(0.85f, 0.15f, 0.90f), C(0.65f, 0.75f, 0.78f), 7f, 30f, 0.4f),
            Look("Post-Metal",      C(0.35f, 0.45f, 0.60f), C(0.75f, 0.60f, 0.45f), C(0.68f, 0.70f, 0.74f), 16f, 10f, 0.1f),
            Look("Power Metal",     C(0.15f, 0.40f, 1.00f), C(1.00f, 0.75f, 0.15f), C(0.85f, 0.85f, 0.90f), 4f, 38f, 0.7f),
            Look("Symphonic Metal", C(0.55f, 0.20f, 0.95f), C(1.00f, 0.80f, 0.45f), C(0.80f, 0.76f, 0.86f), 8f, 28f, 0.3f),
            Look("Folk Metal",      C(0.25f, 0.70f, 0.20f), C(1.00f, 0.60f, 0.20f), C(0.76f, 0.76f, 0.66f), 4f, 22f, 0.6f),
            Look("Christian Metal", C(1.00f, 0.90f, 0.25f), C(0.95f, 0.95f, 1.00f), C(0.90f, 0.88f, 0.80f), 8f, 18f, 0.3f),
            Look("Glam Metal",      C(1.00f, 0.15f, 0.60f), C(0.10f, 0.80f, 1.00f), C(0.90f, 0.72f, 0.85f), 2f, 40f, 0.8f),
            Look("Nu-Metal",        C(0.75f, 1.00f, 0.05f), C(0.95f, 0.05f, 0.10f), C(0.68f, 0.70f, 0.62f), 2f, 28f, 1.0f),
        };

        // Riffs with no genre, or one that has no look yet, get the first look.
        public static LightLook For(string genre)
        {
            foreach (LightLook look in All)
                if (look.genre == genre) return look;
            return All[0];
        }

        static Color C(float red, float green, float blue) => new Color(red, green, blue);

        static LightLook Look(string genre, Color left, Color right, Color smoke, float sweepBeats, float sweepDegrees, float pulse) =>
            new LightLook
            {
                genre = genre, left = left, right = right, smoke = smoke,
                sweepBeats = sweepBeats, sweepDegrees = sweepDegrees, pulse = pulse,
            };
    }
}
