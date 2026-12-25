using System;
using UnityEngine;

namespace Shredmancer.Characters
{
    // Which part of the head you're working on.
    public enum HairRegion { Head, Front, Top, Sides, Back, Beard }

    // The fixed places on every head where hair can grow. A HairStyle remembers how long the hair is at each one,
    // so what you cut stays cut. Adding or moving places makes saved haircuts useless.
    public static class HairRoots
    {
        const int Spread = 450, Row = 24, BeardColumns = 17, BeardRows = 8, MoustachePlaces = 10;

        public const int Scalp = Spread + Row; // the first ones are on the scalp,
        public const int Beard = BeardColumns * BeardRows; // then come the cheeks and the chin,
        public const int Count = Scalp + Beard + MoustachePlaces; // and then the upper lip

        // From the middle of the head, 1 long, with the face along +Z.
        public static readonly Vector3[] Directions = Place(Spread, Row, BeardColumns, BeardRows, MoustachePlaces);

        // There used to be fewer of them. Only for bringing old haircuts over.
        public const int OldScalp = 164, OldCount = 248;
        public static Vector3[] Old() => Place(150, 14, 13, 6, 6);

        public static bool OnScalp(int root) => root < Scalp;
        public static bool OnLip(int root) => root >= Scalp + Beard;

        static Vector3[] Place(int spread, int row, int columns, int rows, int lip)
        {
            var all = new Vector3[spread + row + columns * rows + lip];
            int n = 0;
            for (int i = 0; i < spread; i++) all[n++] = Spiral(i, spread);
            // A tight row over the middle of the head, or a mohawk would have holes.
            for (int i = 0; i < row; i++)
            {
                float over = Mathf.Lerp(50f, 158f, (i + 0.5f) / row) * Mathf.Deg2Rad;
                all[n++] = new Vector3(i % 2 * 0.1f - 0.05f, Mathf.Sin(over), Mathf.Cos(over)).normalized;
            }
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
                all[n++] = Face(Mathf.Lerp(-82f, 82f, (c + (r % 2) * 0.5f) / (columns - 0.5f)), Mathf.Lerp(-8f, -74f, r / (rows - 1f)));
            for (int i = 0; i < lip; i++) all[n++] = Face(Mathf.Lerp(-21f, 21f, i / (lip - 1f)), -22.5f);
            return all;
        }

        // Spreads places evenly over the scalp, from the top down to the nape.
        public static Vector3 Spiral(int i, int count)
        {
            float height = 0.98f - 1.55f * (i + 0.5f) / count, around = i * 2.399963f, ring = Mathf.Sqrt(1f - height * height);
            return new Vector3(Mathf.Sin(around) * ring, height, Mathf.Cos(around) * ring);
        }

        // Degrees around from the nose, and up from the middle of the head.
        public static Vector3 Face(float around, float up)
        {
            around *= Mathf.Deg2Rad;
            up *= Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(around) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(around) * Mathf.Cos(up));
        }

        public static bool In(HairRegion region, int root)
        {
            if (!OnScalp(root)) return region == HairRegion.Beard;
            return region == HairRegion.Head || region == On(Directions[root]);
        }

        // Which zone of the scalp a direction points at.
        public static HairRegion On(Vector3 d)
        {
            HairRegion home;
            if (Mathf.Abs(d.x) < 0.6f && (d.z > 0.25f && d.y > 0.25f || d.z > 0f && d.y > 0.7f)) // everything that can hang over the face
                home = HairRegion.Front;
            else if (d.y > 0.66f && Mathf.Abs(d.x) < 0.55f) home = HairRegion.Top;
            else if (Mathf.Abs(d.x) > 0.55f) home = HairRegion.Sides;
            else home = HairRegion.Back;
            return home;
        }

        // The places closest to a spot, and how much each one counts there.
        public struct Mix
        {
            public int a, b, c;
            public float shareA, shareB, shareC;

            public float Of(float[] values) => values[a] * shareA + values[b] * shareB + values[c] * shareC;
        }

        public static Mix Around(Vector3 direction, bool scalp, bool lip)
        {
            int first = scalp ? 0 : lip ? Scalp + Beard : Scalp, end = scalp ? Scalp : lip ? Count : Scalp + Beard;
            var mix = new Mix();
            float nearA = 9f, nearB = 9f, nearC = 9f;
            for (int i = first; i < end; i++)
            {
                float far = (Directions[i] - direction).sqrMagnitude;
                if (far < nearA)
                {
                    (nearC, mix.c) = (nearB, mix.b);
                    (nearB, mix.b) = (nearA, mix.a);
                    (nearA, mix.a) = (far, i);
                }
                else if (far < nearB)
                {
                    (nearC, mix.c) = (nearB, mix.b);
                    (nearB, mix.b) = (far, i);
                }
                else if (far < nearC) (nearC, mix.c) = (far, i);
            }
            float a = Weight(nearA), b = Weight(nearB), c = Weight(nearC), all = a + b + c;
            mix.shareA = a / all;
            mix.shareB = b / all;
            mix.shareC = c / all;
            return mix;

            // Steep, so that the edge of a shaved side stays an edge.
            static float Weight(float far)
            {
                float w = 1f / (far + 0.002f);
                return w * w * w;
            }
        }
    }
}
