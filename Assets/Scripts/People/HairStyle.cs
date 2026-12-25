using System;
using UnityEngine;

namespace Shredmancer.Characters
{
    // Somebody's hair: where it can grow (the lines), how it behaves (the type), and how long it is at every root.
    // There are no ready-made hairstyles. Growing, buzzing and cutting only change the lengths, so a haircut can be
    // saved, and can grow out again.
    [Serializable]
    public class HairStyle
    {
        public const float Longest = 1.1f, Stubble = 0.004f; // metres

        public int line, beardLine;
        public int type;
        public float thickness = 1f, beardThickness = 1f; // 0 = bald, 1 = a full head
        public bool forward; // false = long hair in front parts around the eyes, true = it's combed over the face
        public Color roots = new Color(0.12f, 0.08f, 0.06f), tips = new Color(0.20f, 0.13f, 0.09f);

        // For every place in HairRoots: metres of hair when pulled straight, and how much gel is in it (0 to 1).
        public float[] lengths = new float[HairRoots.Count], gel = new float[HairRoots.Count];

        public HairType Type => HairType.All[Mathf.Clamp(type, 0, HairType.All.Length - 1)];
        public bool Fits => lengths != null && gel != null && lengths.Length == HairRoots.Count && gel.Length == HairRoots.Count;

        // How far the hair reaches from the head, after the curls have pulled it up.
        public float Shown(int root) => lengths[root] * Type.reach;

        public float ThicknessAt(bool scalp) => scalp ? thickness : beardThickness;

        // How firmly it stands up.
        public float Hold(float gelled) => Mathf.Clamp01(gelled) * Type.grip;

        public float Edge(int root) =>
            HairRoots.OnScalp(root) ? HairLines.Scalp(line, HairRoots.Directions[root]) : HairLines.Beard(beardLine, HairRoots.Directions[root], out _);

        // ---------- The barber ----------

        // Every hair grows at its own speed, so the ends are never perfectly even. The game can call this as days pass.
        public void Grow(HairRegion region, float metres)
        {
            for (int i = 0; i < lengths.Length; i++)
                if (HairRoots.In(region, i)) lengths[i] = Mathf.Min(Longest, lengths[i] + metres * Speed(i));
        }

        static float Speed(int root) => 0.88f + 0.24f * Mathf.Repeat(root * 0.7548777f, 1f);

        // Shorter hair stays as it is.
        public void Buzz(HairRegion region, float metres = Stubble)
        {
            for (int i = 0; i < lengths.Length; i++)
                if (HairRoots.In(region, i)) CutTo(i, metres);
        }

        public void CutTo(int root, float metres)
        {
            lengths[root] = Mathf.Min(lengths[root], metres);
            if (lengths[root] < 0.01f) gel[root] = 0f; // it went with the hair
        }

        // Somebody who just got a new hair line or beard line should see it, so there's a bit of hair to start with.
        public void Sprout(bool scalp)
        {
            int first = scalp ? 0 : HairRoots.Scalp, end = scalp ? HairRoots.Scalp : HairRoots.Count;
            for (int i = first; i < end; i++)
                if (lengths[i] >= Stubble) return;
            for (int i = first; i < end; i++) lengths[i] = 0.012f;
        }

        public void Wash(HairRegion region)
        {
            for (int i = 0; i < gel.Length; i++)
                if (HairRoots.In(region, i)) gel[i] = 0f;
        }

        // Hair of about this length wherever the direction fits, no matter how long it was.
        public void Set(Func<Vector3, bool> where, float metres, float gelled = 0f)
        {
            for (int i = 0; i < HairRoots.Scalp; i++)
                if (where == null || where(HairRoots.Directions[i])) Set(i, metres, gelled);
        }

        public void SetBeard(float metres, float lipMetres, float lipGel = 0f)
        {
            for (int i = HairRoots.Scalp; i < HairRoots.Count; i++)
                if (HairRoots.OnLip(i)) Set(i, lipMetres, lipGel);
                else Set(i, metres, 0f);
        }

        void Set(int root, float metres, float gelled)
        {
            lengths[root] = metres < 0.02f ? metres : metres * Speed(root);
            gel[root] = gelled;
        }
    }
}
