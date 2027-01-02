using System.Collections.Generic;
using Shredmancer.Characters;
using Shredmancer.Drinks;
using UnityEngine;

namespace Shredmancer.Outdoors
{
    // The shapes for feeding the ducks, made while the game runs, so the Park never has to be built again for them.
    public static class DuckParts
    {
        // What's left of a slice after tearing. All of them lie where they were in the whole slice, seen from the front.
        public enum Slice { Whole, LeftHalf, RightHalf, TopQuarter, LastQuarter }

        const float Half = 0.05f, Thick = 0.011f; // metres, from the middle

        static readonly Color Crust = new Color(0.55f, 0.32f, 0.13f), Crumb = new Color(0.90f, 0.78f, 0.56f);

        struct Corner { public Vector2 at; public bool torn; } // torn: the side from here to the next corner

        // ---------- Bread ----------

        public static Transform Bread(Slice slice, Transform parent, int layer)
        {
            List<Corner> line = Outline(slice);
            Vector2 middle = Middle(slice);
            List<Vector3> soft = new List<Vector3>(), hard = new List<Vector3>();
            for (int i = 0; i < line.Count; i++)
            {
                Vector2 a = line[i].at, b = line[(i + 1) % line.Count].at;
                foreach (float side in new[] { -1f, 1f }) // front and back, a bit fuller in the middle
                    Triangle(soft, At(middle, side * 1.25f), At(a, side), At(b, side), Vector3.forward * side);
                List<Vector3> rim = line[i].torn ? soft : hard;
                var outwards = new Vector3(b.y - a.y, a.x - b.x, 0f);
                Triangle(rim, At(a, -1f), At(b, -1f), At(a, 1f), outwards);
                Triangle(rim, At(b, -1f), At(b, 1f), At(a, 1f), outwards);
            }
            Transform bread = Group("Bread", parent);
            Put("Crumb", bread, Flat(soft), Crumb, 0.05f, layer);
            Put("Crust", bread, Flat(hard), Crust, 0.15f, layer);
            return bread;

            static Vector3 At(Vector2 place, float side) => new Vector3(place.x, place.y, side * Thick);
        }

        public static Vector2 Middle(Slice slice)
        {
            Vector2 sum = Vector2.zero;
            List<Corner> line = Outline(slice);
            foreach (Corner corner in line) sum += corner.at;
            return sum / line.Count;
        }

        static List<Corner> Outline(Slice slice)
        {
            const int Corners = 32;
            var line = new List<Corner>();
            for (int i = 0; i < Corners; i++)
            {
                float angle = (i + 0.5f) * 2f * Mathf.PI / Corners, x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                float round = Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 4f) + Mathf.Pow(Mathf.Abs(y), 4f), -0.25f); // a square with round corners
                x *= round * (y > 0.25f ? 1.12f : 0.95f); // wider at the top, like a loaf
                line.Add(new Corner { at = new Vector2(x, y * round) * Half });
            }
            switch (slice)
            {
                case Slice.LeftHalf: return Tear(line, Vector2.left);
                case Slice.RightHalf: return Tear(line, Vector2.right);
                case Slice.TopQuarter: return Tear(Tear(line, Vector2.right), Vector2.up);
                case Slice.LastQuarter: return Tear(Tear(line, Vector2.right), Vector2.down);
                default: return line;
            }
        }

        // Keeps the part that lies that way. The torn side is ragged, and fits the other part.
        static List<Corner> Tear(List<Corner> line, Vector2 way)
        {
            const int Rags = 7;
            var along = new Vector2(Mathf.Abs(way.y), Mathf.Abs(way.x));
            var across = new Vector2(Mathf.Abs(way.x), Mathf.Abs(way.y));
            var left = new List<Corner>();
            int leaves = -1;
            Vector2 back = Vector2.zero;
            for (int i = 0; i < line.Count; i++)
            {
                Corner a = line[i], b = line[(i + 1) % line.Count];
                float here = Vector2.Dot(a.at, way), there = Vector2.Dot(b.at, way);
                if (here > 0f) left.Add(a);
                if (here > 0f == there > 0f) continue;
                Vector2 edge = Vector2.Lerp(a.at, b.at, here / (here - there));
                if (here > 0f) leaves = left.Count;
                else back = edge;
                left.Add(new Corner { at = edge, torn = here > 0f || a.torn });
            }
            Vector2 from = left[leaves].at;
            for (int i = 1; i < Rags; i++)
            {
                Vector2 place = Vector2.Lerp(from, back, (float)i / Rags);
                float rag = Mathf.Sin(Vector2.Dot(place, along) * 1900f) * 0.0028f;
                left.Insert(leaves + i, new Corner { at = place + across * rag, torn = true });
            }
            return left;
        }

        // ---------- Simple shapes ----------

        // Its foot is at 0, like in the scene builders.
        public static Mesh Box(Vector3 size)
        {
            var corners = new List<Vector3>();
            foreach (Vector3 way in new[] { Vector3.right, Vector3.up, Vector3.forward })
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 one = new Vector3(way.y, way.z, way.x), two = new Vector3(way.z, way.x, way.y);
                    Vector3 P(float a, float b) => Vector3.Scale(way * side + one * a + two * b, size * 0.5f) + Vector3.up * (size.y * 0.5f);
                    Triangle(corners, P(-1f, -1f), P(1f, -1f), P(-1f, 1f), way * side);
                    Triangle(corners, P(1f, -1f), P(1f, 1f), P(-1f, 1f), way * side);
                }
            return Flat(corners);
        }

        // A picture that faces +Z, with its middle at 0.
        public static Mesh Picture(float wide, float high)
        {
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(wide, -high) / 2f, new Vector3(wide, high) / 2f, new Vector3(-wide, high) / 2f, new Vector3(-wide, -high) / 2f },
                normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward },
                uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            mesh.RecalculateBounds();
            return mesh;
        }

        // From one point to another, round at both ends: a finger, an arm, a post.
        public static Transform Limb(string name, Transform parent, Vector3 from, Vector3 to, float thick, Color colour, float smooth, int layer)
        {
            const int Round = 5;
            float length = (to - from).magnitude;
            var line = new Vector2[Round * 2];
            for (int i = 0; i < Round; i++)
            {
                float angle = i * 0.5f * Mathf.PI / (Round - 1);
                line[i] = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * thick;
                line[Round * 2 - 1 - i] = new Vector2(Mathf.Sin(angle) * thick, length + Mathf.Cos(angle) * thick);
            }
            Transform limb = Put(name, parent, DrinkModel.Turned(line), colour, smooth, layer);
            limb.localPosition = from;
            limb.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            return limb;
        }

        public static Transform Group(string name, Transform parent)
        {
            Transform thing = new GameObject(name).transform;
            thing.SetParent(parent, false);
            return thing;
        }

        public static Transform Put(string name, Transform parent, Mesh mesh, Color colour, float smooth, int layer = 0, Texture2D picture = null)
        {
            Transform thing = Group(name, parent);
            thing.gameObject.layer = layer;
            thing.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            Material material = PersonParts.Loaded != null ? new Material(PersonParts.Loaded.cloth) : new Material(Shader.Find("Standard"));
            material.color = colour;
            material.mainTexture = picture;
            material.SetFloat("_Glossiness", smooth);
            thing.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return thing;
        }

        // In the order that makes its front face that way.
        static void Triangle(List<Vector3> corners, Vector3 a, Vector3 b, Vector3 c, Vector3 front)
        {
            bool right = Vector3.Dot(Vector3.Cross(b - a, c - a), front) > 0f;
            corners.Add(a);
            corners.Add(right ? b : c);
            corners.Add(right ? c : b);
        }

        // Every side flat, with sharp edges.
        static Mesh Flat(List<Vector3> corners)
        {
            var normals = new Vector3[corners.Count];
            var order = new int[corners.Count];
            for (int i = 0; i < corners.Count; i++)
            {
                int first = i - i % 3;
                normals[i] = Vector3.Cross(corners[first + 1] - corners[first], corners[first + 2] - corners[first]).normalized;
                order[i] = i;
            }
            var mesh = new Mesh { vertices = corners.ToArray(), normals = normals, uv = new Vector2[corners.Count], triangles = order };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
