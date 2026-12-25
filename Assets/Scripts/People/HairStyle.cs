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
        public int type, beardType; // in HairType.All
        public float[] density = { 1f, 1f, 1f, 1f, 1f, 1f }; // how many strands grow in each HairRegion: 0 = none, 1 = all of them
        public bool forward, back; // which way long hair in front is combed. Neither = it parts around the eyes
        public Color roots = new Color(0.12f, 0.08f, 0.06f), tips = new Color(0.20f, 0.13f, 0.09f);

        // For every place in HairRoots: metres of hair when pulled straight, and how much gel is in it (0 to 1).
        public float[] lengths = new float[HairRoots.Count], gel = new float[HairRoots.Count];

        public HairType TypeOn(bool scalp) => HairType.All[Mathf.Clamp(scalp ? type : beardType, 0, HairType.All.Length - 1)];
        public bool Fits => lengths != null && gel != null && lengths.Length == HairRoots.Count && gel.Length == HairRoots.Count
                            && density != null && density.Length == 6;

        // How far the hair reaches from the head, after the curls have pulled it up.
        public float Shown(int root) => lengths[root] * TypeOn(HairRoots.OnScalp(root)).reach;

        // How densely it grows at a spot: the zone's own thickness times the pattern of the hair line.
        public float Density(Vector3 direction, bool scalp) =>
            scalp ? density[(int)HairRoots.On(direction)] * HairLines.Density(line, direction) : density[(int)HairRegion.Beard];

        public float GetDensity(HairRegion region) => density[region == HairRegion.Head ? (int)HairRegion.Top : (int)region];

        public void SetDensity(HairRegion region, float value)
        {
            for (int i = 1; i < density.Length; i++)
                if (i == (int)region || region == HairRegion.Head && i != (int)HairRegion.Beard) density[i] = value;
        }

        // How firmly it stands up: by itself, as long as it isn't too heavy, or with gel.
        public static float Hold(HairType type, float gelled, float shown)
        {
            float alone = Mathf.Max(type.stand * Mathf.Lerp(1f, 0.35f, HairLines.Ramp(0.32f, 0.6f, shown)), 0.7f * HairLines.Ramp(0.07f, 0.02f, shown));
            return 1f - (1f - alone) * (1f - Mathf.Clamp01(gelled) * type.grip);
        }

        public Vector3 Place(int root) => HairRoots.OnScalp(root) ? HairLines.Settle(line, HairRoots.Directions[root]) : HairRoots.Directions[root];

        public float Edge(int root) =>
            HairRoots.OnScalp(root) ? HairLines.Scalp(line, Place(root)) : HairLines.Beard(beardLine, HairRoots.Directions[root], out _);

        // ---------- The barber ----------

        // Bald is bald: without a line, nothing grows, not even out of sight.
        public bool CanGrow(HairRegion region) => region == HairRegion.Beard ? beardLine != HairLines.NoBeard : line != HairLines.None;

        // Every zone grows at its own speed, and so does every hair, so the ends are never perfectly even.
        // The game can call this as days pass.
        public void Grow(HairRegion region, float metres)
        {
            if (!CanGrow(region)) return;
            for (int i = 0; i < lengths.Length; i++)
            {
                if (!HairRoots.In(region, i)) continue;
                float speed = HairRoots.OnScalp(i) ? HairLines.Speed(line, HairRoots.Directions[i]) : 1f;
                float before = lengths[i], most = TypeOn(HairRoots.OnScalp(i)).solid ? HairCap.Tallest : Longest;
                lengths[i] = Mathf.Max(before, Mathf.Min(most, before + metres * speed * Speed(i)));
                if (lengths[i] > before) gel[i] *= before / lengths[i]; // new hair has no gel in it, so it gets heavy and falls
            }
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

        // Another type of hair at the same length. It starts without gel, so you see how it behaves by itself.
        public void ChangeType(HairRegion region, int newType)
        {
            if (region == HairRegion.Beard) beardType = newType;
            else type = newType;
            Wash(region == HairRegion.Beard ? HairRegion.Beard : HairRegion.Head);
        }

        // A haircut from when there were fewer places. Every place takes over from the closest old one.
        public bool Modernise()
        {
            if (lengths == null || lengths.Length != HairRoots.OldCount) return false;
            Vector3[] old = HairRoots.Old();
            var now = new float[HairRoots.Count];
            for (int i = 0; i < now.Length; i++)
            {
                int first = HairRoots.OnScalp(i) ? 0 : HairRoots.OldScalp, end = HairRoots.OnScalp(i) ? HairRoots.OldScalp : old.Length, best = first;
                for (int n = first; n < end; n++)
                    if (Vector3.Dot(old[n], HairRoots.Directions[i]) > Vector3.Dot(old[best], HairRoots.Directions[i])) best = n;
                now[i] = lengths[best];
            }
            lengths = now;
            gel = new float[now.Length];
            beardType = type;
            back = HairLines.CombedBack(line);
            return Fits;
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
