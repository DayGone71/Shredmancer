using System.Collections.Generic;
using UnityEngine;

namespace Shredmancer.Characters
{
    // What a barber does to a Hairdo. All of them work on what you see: points on the screen, seen from a camera.
    // They only change the lengths and the gel in its HairStyle.
    public static class HairTools
    {
        static readonly List<Vector3> path = new List<Vector3>(), rest = new List<Vector3>();

        // Cuts everything that hangs across a line on the screen. Hair behind the head is out of reach.
        // Returns how many locks lost their ends.
        public static int Cut(Hairdo hair, HairRegion region, Camera view, Vector2 from, Vector2 to, HairClippings floor)
        {
            HairStyle style = hair.style;
            float deepest = view.WorldToScreenPoint(hair.Head.position).z + 0.25f * hair.HeadSize;
            var left = new float[HairRoots.Count]; // what share of each lock is left. 0 = it wasn't hanging there
            int cut = 0;
            for (int i = 0; i < left.Length; i++)
            {
                if (!HairRoots.In(region, i) || !hair.Path(i, path, out bool loose)) continue;
                if (loose) left[i] = 1f;
                if (!Crossing(path, view, from, to, deepest, out float share)) continue;
                cut++;
                Drop(share, style, hair, i, floor);
                if (loose)
                {
                    left[i] = share;
                    style.lengths[i] *= share;
                }
                else ShaveTo(hair, i, hair.CapHeight(i, style.lengths[i]) * share);
            }

            // Thin hair has places that don't show a lock. They follow the closest one that does,
            // or the old length would come back when the hair gets thicker.
            for (int i = 0; i < left.Length && cut > 0; i++)
            {
                if (left[i] > 0f || !HairRoots.In(region, i) || hair.Strands.Has(i)) continue;
                float nearest = 0.2f, share = 1f;
                for (int n = 0; n < left.Length; n++)
                {
                    if (left[n] <= 0f || HairRoots.OnScalp(n) != HairRoots.OnScalp(i)) continue;
                    float far = (HairRoots.Directions[n] - HairRoots.Directions[i]).sqrMagnitude;
                    if (far >= nearest) continue;
                    nearest = far;
                    share = left[n];
                }
                style.lengths[i] *= share;
            }
            return cut;
        }

        // Clippers: shaves the hair under a circle on the screen. Returns how many places it shaved.
        public static int Buzz(Hairdo hair, HairRegion region, Camera view, Vector2 at, float radius, HairClippings floor)
        {
            int cut = 0;
            foreach (int i in Under(hair, region, view, at, radius))
            {
                if (hair.style.lengths[i] <= HairStyle.Stubble) continue;
                if (hair.Path(i, path, out _)) Drop(0.05f, hair.style, hair, i, floor);
                hair.style.CutTo(i, HairStyle.Stubble);
                cut++;
            }
            return cut;
        }

        // Rubs in gel, which makes hair stand up. Returns whether there was anything to gel.
        public static bool Gel(Hairdo hair, HairRegion region, Camera view, Vector2 at, float radius, float amount)
        {
            bool any = false;
            foreach (int i in Under(hair, region, view, at, radius))
            {
                if (hair.style.lengths[i] < 0.01f || hair.style.gel[i] >= 1f) continue;
                hair.style.gel[i] = Mathf.Min(1f, hair.style.gel[i] + amount);
                any = true;
            }
            return any;
        }

        // The places on this side of the head that a round tool touches.
        static IEnumerable<int> Under(Hairdo hair, HairRegion region, Camera view, Vector2 at, float radius)
        {
            Transform head = hair.Head;
            for (int i = 0; i < HairRoots.Count; i++)
            {
                if (!HairRoots.In(region, i) || hair.style.Edge(i) < 0.05f) continue;
                Vector3 skin = head.TransformPoint(HairRoots.Directions[i] * 0.5f);
                if (Vector3.Dot(head.rotation * HairRoots.Directions[i], (view.transform.position - skin).normalized) < 0.05f) continue;
                Vector3 seen = view.WorldToScreenPoint(skin);
                if ((new Vector2(seen.x, seen.y) - at).sqrMagnitude < radius * radius) yield return i;
            }
        }

        // Where a lock first crosses the line, as a share of its length from the root.
        static bool Crossing(List<Vector3> lockPath, Camera view, Vector2 from, Vector2 to, float deepest, out float share)
        {
            Vector2 line = to - from;
            Vector3 a = view.WorldToScreenPoint(lockPath[0]);
            for (int p = 1; p < lockPath.Count; p++)
            {
                Vector3 b = view.WorldToScreenPoint(lockPath[p]);
                Vector2 piece = b - a, gap = from - (Vector2)a;
                float across = piece.x * line.y - piece.y * line.x;
                if (Mathf.Abs(across) > 1e-6f)
                {
                    float along = (gap.x * line.y - gap.y * line.x) / across, onLine = (gap.x * piece.y - gap.y * piece.x) / across;
                    if (along >= 0f && along <= 1f && onLine >= 0f && onLine <= 1f && Mathf.Lerp(a.z, b.z, along) < deepest)
                    {
                        share = Mathf.Max(0.02f, (p - 1 + along) / (lockPath.Count - 1));
                        return true;
                    }
                }
                a = b;
            }
            share = 1f;
            return false;
        }

        // Finds the length at which hair close to the head stands this far off it.
        static void ShaveTo(Hairdo hair, int root, float height)
        {
            float low = 0f, high = hair.style.lengths[root];
            for (int i = 0; i < 18; i++)
            {
                float middle = (low + high) * 0.5f;
                if (hair.CapHeight(root, middle) < height) low = middle;
                else high = middle;
            }
            hair.style.CutTo(root, Mathf.Max(high, HairStyle.Stubble));
        }

        // Hands the end of a lock to gravity.
        static void Drop(float share, HairStyle style, Hairdo hair, int root, HairClippings floor)
        {
            if (floor == null) return;
            float at = share * (path.Count - 1);
            int below = Mathf.Min((int)at, path.Count - 2);
            rest.Clear();
            rest.Add(Vector3.Lerp(path[below], path[below + 1], at - below));
            for (int p = below + 1; p < path.Count; p++) rest.Add(path[p]);
            floor.Add(rest, hair.Strands.WidthAt(root), style);
        }
    }
}
