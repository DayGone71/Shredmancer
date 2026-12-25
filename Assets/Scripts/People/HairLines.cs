using UnityEngine;

namespace Shredmancer.Characters
{
    // Where hair grows: the hair lines for the scalp and the beard lines for the face. To add one, add its
    // name and its shape at the same place in both lists.
    public static class HairLines
    {
        public static readonly string[] Names = { "Full", "Widow's peak", "Receding", "Bald on top", "Bald", "Thin on top" };
        public static readonly string[] BeardNames = { "None", "Full", "High cheeks", "Patchy", "Goatee", "Moustache" };

        public const int Full = 0, WidowsPeak = 1, Receding = 2, BaldOnTop = 3, None = 4, ThinOnTop = 5;
        public const int NoBeard = 0, FullBeard = 1, HighCheeks = 2, Patchy = 3, Goatee = 4, Moustache = 5;

        // The lower edge of the hair: pairs of (degrees around from the nose, degrees above the middle of the head).
        static readonly Vector2[][] Shapes =
        {
            Behind(new Vector2(0f, 42f), new Vector2(38f, 38f), new Vector2(50f, 22f), new Vector2(58f, 0f)),
            Behind(new Vector2(0f, 27f), new Vector2(10f, 37f), new Vector2(26f, 54f), new Vector2(40f, 47f), new Vector2(50f, 24f), new Vector2(58f, 0f)),
            Behind(new Vector2(0f, 48f), new Vector2(12f, 52f), new Vector2(30f, 74f), new Vector2(50f, 66f), new Vector2(62f, 24f), new Vector2(66f, 0f)),
            Behind(new Vector2(0f, 90f), new Vector2(60f, 90f), new Vector2(66f, 10f)),
            new Vector2[0],
            Behind(new Vector2(0f, 47f), new Vector2(38f, 44f), new Vector2(50f, 24f), new Vector2(58f, 0f)),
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
            if (line < 0 || line >= Shapes.Length || line == None) return 0f;
            Angles(direction, out float around, out float up);
            float edge = Ramp(0f, 7f, up - Along(Shapes[line], around));
            if (line == BaldOnTop) edge *= Ramp(36f, 26f, up);
            return edge;
        }

        // A hair line isn't only an edge: it's also how densely every spot grows (1 = full), and how fast.
        public static float Density(int line, Vector3 direction)
        {
            if (line == ThinOnTop) return Mathf.Lerp(1f, 0.22f, Ramp(0.62f, 0.86f, direction.y) * Ramp(0.85f, 0.55f, direction.z));
            if (line == Receding) return Mathf.Lerp(1f, 0.6f, Ramp(0.1f, 0.5f, direction.z) * Ramp(0.6f, 0.8f, direction.y));
            return 1f;
        }

        public static float Speed(int line, Vector3 direction)
        {
            float speed = HairRoots.On(direction) switch
            {
                HairRegion.Front => 0.86f,
                HairRegion.Sides => 0.92f,
                HairRegion.Top => 0.96f,
                _ => 1f,
            };
            return speed * Mathf.Lerp(0.55f, 1f, Density(line, direction));
        }

        // Hair that parts over the forehead hides the line. These are worth showing off, so they start combed back.
        public static bool CombedBack(int line) => line == WidowsPeak || line == Receding || line == ThinOnTop;

        // Hair that starts just outside the line moves up to it. That makes a full row along the edge, so you
        // can see what shape it has.
        public static Vector3 Settle(int line, Vector3 direction)
        {
            if (line < 0 || line >= Shapes.Length || line == None) return direction;
            Angles(direction, out float around, out float up);
            float edge = Along(Shapes[line], around) + 3.5f;
            if (up >= edge || up < edge - 8f || edge > 80f || around > 75f) return direction;
            return HairRoots.Face(direction.x < 0f ? -around : around, edge);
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
