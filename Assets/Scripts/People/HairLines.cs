using UnityEngine;

namespace Shredmancer.Characters
{
    // Where hair grows: the hair lines for the scalp and the beard lines for the face. To add one, add its
    // name and its shape at the same place in both lists.
    public static class HairLines
    {
        public static readonly string[] Names = { "Full", "Widow's peak", "Receding", "Bald on top", "None" };
        public static readonly string[] BeardNames = { "None", "Full", "High cheeks", "Patchy", "Goatee", "Moustache" };

        public const int Full = 0, WidowsPeak = 1, Receding = 2, BaldOnTop = 3, None = 4;
        public const int NoBeard = 0, FullBeard = 1, HighCheeks = 2, Patchy = 3, Goatee = 4, Moustache = 5;

        // The lower edge of the hair: pairs of (degrees around from the nose, degrees above the middle of the head).
        static readonly Vector2[][] Shapes =
        {
            Behind(new Vector2(0f, 42f), new Vector2(38f, 38f), new Vector2(50f, 22f), new Vector2(58f, 0f)),
            Behind(new Vector2(0f, 33f), new Vector2(9f, 39f), new Vector2(22f, 49f), new Vector2(38f, 43f), new Vector2(50f, 22f), new Vector2(58f, 0f)),
            Behind(new Vector2(0f, 50f), new Vector2(14f, 53f), new Vector2(32f, 67f), new Vector2(50f, 57f), new Vector2(60f, 22f), new Vector2(64f, 0f)),
            Behind(new Vector2(0f, 90f), new Vector2(60f, 90f), new Vector2(66f, 10f)),
        };

        // Behind the ears everybody is the same.
        static Vector2[] Behind(params Vector2[] front)
        {
            var line = new Vector2[front.Length + 4];
            front.CopyTo(line, 0);
            line[front.Length] = new Vector2(68f, -12f);
            line[front.Length + 1] = new Vector2(88f, -10f);
            line[front.Length + 2] = new Vector2(112f, -28f);
            line[front.Length + 3] = new Vector2(180f, -38f);
            return line;
        }

        // The upper edge of the beard.
        static readonly Vector2[] Cheeks =
        {
            new Vector2(0f, -41f), new Vector2(19f, -40f), new Vector2(27f, -20f), new Vector2(46f, -17f), new Vector2(62f, -5f), new Vector2(90f, 0f),
        };
        static readonly Vector2[] CheeksHigh =
        {
            new Vector2(0f, -41f), new Vector2(19f, -40f), new Vector2(25f, -16f), new Vector2(38f, -4f), new Vector2(56f, 4f), new Vector2(90f, 6f),
        };

        // 0 where nothing grows, 1 well inside the line. The direction is from the middle of the head, with the face along +Z.
        public static float Scalp(int line, Vector3 direction)
        {
            if (line < 0 || line >= Shapes.Length) return 0f;
            Angles(direction, out float around, out float up);
            float edge = Ramp(0f, 7f, up - Along(Shapes[line], around));
            if (line == BaldOnTop) edge *= Ramp(36f, 26f, up);
            return edge;
        }

        public static float Beard(int line, Vector3 direction, out bool lip)
        {
            Angles(direction, out float around, out float up);
            float moustache = Ramp(-29f, -26f, up) * Ramp(-18f, -21f, up) * Ramp(25f, 19f, around), beard = 0f;
            if (line == FullBeard || line == HighCheeks || line == Patchy)
                beard = Ramp(0f, 5f, Along(line == HighCheeks ? CheeksHigh : Cheeks, around) - up) * Ramp(80f, 70f, around);
            else if (line == Goatee)
                beard = Ramp(-38f, -42f, up) * Ramp(28f, 20f, around);
            beard *= Ramp(-82f, -70f, up);
            if (line == NoBeard) moustache = 0f;
            if (line == Patchy)
            {
                // The same bald spots every time: that's just how this face is.
                float spots = Mathf.Sin(direction.x * 13f + 1f) * Mathf.Sin(direction.y * 17f + direction.x * 5f) + 0.6f * Mathf.Sin(direction.x * 23f + direction.y * 19f);
                beard *= Ramp(-0.05f, 0.25f, spots + Ramp(24f, 10f, around) * 0.5f);
                moustache *= Ramp(1f, 9f, around);
            }
            lip = moustache > beard;
            return Mathf.Max(moustache, beard);
        }

        static void Angles(Vector3 d, out float around, out float up)
        {
            around = Mathf.Abs(Mathf.Atan2(d.x, d.z)) * Mathf.Rad2Deg;
            up = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
        }

        static float Along(Vector2[] line, float x)
        {
            for (int i = 1; i < line.Length; i++)
                if (x <= line[i].x) return Mathf.Lerp(line[i - 1].y, line[i].y, Mathf.InverseLerp(line[i - 1].x, line[i].x, x));
            return line[line.Length - 1].y;
        }

        // 0 at "from", 1 at "to", in either order.
        internal static float Ramp(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, (x - from) / (to - from));
    }
}
