using System.Collections.Generic;
using UnityEngine;

namespace Shredmancer.EditorTools
{
    // Slightly wrong shapes for the practice room: boxes that aren't square, lumpy cushions,
    // bottles that wobble. The seed decides how each one is wrong, so it always comes out the same.
    // Textures are laid on in metres: "tile" is how many metres one copy of the image covers.
    public static class PracticeRoomMeshes
    {
        // A box standing on its origin. Every corner is pushed by up to "wobble" metres.
        public static Mesh Box(Vector3 size, float wobble, int seed, float tile)
        {
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3(((i & 1) - 0.5f) * size.x, (i >> 1 & 1) * size.y, ((i >> 2 & 1) - 0.5f) * size.z);
                var push = new Vector3(Random(seed, i * 3) - 0.5f, Random(seed, i * 3 + 1) - 0.5f, Random(seed, i * 3 + 2) - 0.5f) * (2f * wobble);
                if (corner.y == 0f) push.y = 0f; // stands flat
                corners[i] = corner + push;
            }

            var shape = new Shape();
            // Each side: bottom left, top left, top right, bottom right, seen from outside.
            int[][] sides =
            {
                new[] { 0, 2, 3, 1 }, new[] { 5, 7, 6, 4 }, new[] { 4, 6, 2, 0 },
                new[] { 1, 3, 7, 5 }, new[] { 2, 6, 7, 3 }, new[] { 4, 0, 1, 5 },
            };
            for (int s = 0; s < 6; s++)
            {
                Vector3 a = corners[sides[s][0]], b = corners[sides[s][1]], c = corners[sides[s][2]], d = corners[sides[s][3]];
                float width = (d - a).magnitude / tile, height = (b - a).magnitude / tile;
                var start = new Vector2(Random(seed, 40 + s), Random(seed, 50 + s)); // a different bit of the image
                // Lay the image's grain (its vertical) along the longer edge.
                if (height >= width)
                    shape.Quad(a, b, c, d, start, start + new Vector2(0f, height), start + new Vector2(width, height), start + new Vector2(width, 0f));
                else
                    shape.Quad(a, b, c, d, start, start + new Vector2(height, 0f), start + new Vector2(height, width), start + new Vector2(0f, width));
            }
            return shape.ToMesh("Box");
        }

        // A flat picture, standing on its middle and seen from -Z, like Unity's own Quad.
        // "curl" lifts the bottom corners off the wall.
        public static Mesh Sheet(float width, float height, float curl, Rect image)
        {
            const int steps = 6;
            var shape = new Shape();
            for (int r = 0; r <= steps; r++)
            for (int c = 0; c <= steps; c++)
            {
                float u = (float)c / steps, v = (float)r / steps;
                float lift = curl * Mathf.Pow(1f - v, 3f) * (0.35f + Mathf.Pow(Mathf.Abs(u * 2f - 1f), 2f) * (u > 0.5f ? 1f : 0.4f));
                shape.Point(new Vector3((u - 0.5f) * width, (v - 0.5f) * height, -lift),
                    new Vector2(image.x + u * image.width, image.y + v * image.height));
            }
            shape.Grid(steps, steps, 0);
            return shape.ToMesh("Sheet");
        }

        // A soft lump standing on its origin. squareness 1 = ball, higher = more like a box.
        public static Mesh Cushion(Vector3 size, float squareness, float lumps, int seed, float tile)
        {
            const int columns = 28, rows = 14;
            var shape = new Shape();
            for (int r = 0; r <= rows; r++)
            for (int c = 0; c < columns; c++)
            {
                float up = ((float)r / rows - 0.5f) * Mathf.PI, around = -c * 2f * Mathf.PI / columns;
                float ring = Bulge(Mathf.Cos(up), squareness);
                var p = new Vector3(Bulge(Mathf.Cos(around), squareness) * ring, Bulge(Mathf.Sin(up), squareness), Bulge(Mathf.Sin(around), squareness) * ring);
                float lump = 1f + lumps * (Wave(p * 2.3f, seed) + 0.6f * Wave(p * 5.1f, seed + 9));
                p = Vector3.Scale(p * lump, size * 0.5f) + Vector3.up * (size.y * 0.5f);
                p.y = Mathf.Max(p.y, 0f);
                // Laid over the top like cloth, hanging down the sides.
                float drop = size.y - p.y;
                shape.Point(p, new Vector2(p.x + Mathf.Sign(p.x) * drop * 0.5f, p.z + Mathf.Sign(p.z) * drop * 0.5f) / tile);
            }
            shape.Ring(columns, rows, 0);
            return shape.ToMesh("Cushion");
        }

        // Spins an outline around the Y axis: bottles, buckets, candles, bulbs.
        // The outline goes from the bottom up; x = radius, y = height.
        public static Mesh Turned(Vector2[] outline, int sides, float wobble, int seed)
        {
            var shape = new Shape();
            // Every part of the outline gets its own points, which keeps the rims sharp.
            for (int part = 0; part < outline.Length - 1; part++)
            {
                int first = shape.Count;
                for (int end = 0; end < 2; end++)
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s * 2f * Mathf.PI / sides;
                    Vector2 o = outline[part + end];
                    float radius = o.x * (1f + wobble * Wave(new Vector3(Mathf.Cos(angle), o.y * 9f, Mathf.Sin(angle)) * 1.7f, seed));
                    shape.Point(new Vector3(Mathf.Cos(angle) * radius, o.y, Mathf.Sin(angle) * radius), new Vector2((float)s / sides, part + end));
                }
                shape.Grid(sides, 1, first);
            }
            return shape.ToMesh("Turned");
        }

        // A slice of pizza lying flat, tip at the origin and crust towards +Z.
        // The image is one whole pizza seen from above; each slice shows the part to the north.
        public static Mesh Slice(float radius, float degrees)
        {
            const int steps = 5;
            var shape = new Shape();
            const float thick = 0.012f, crust = 0.024f;
            for (int i = 0; i < steps; i++)
            {
                Vector3 left = Quaternion.Euler(0f, degrees * ((float)i / steps - 0.5f), 0f) * Vector3.forward * radius;
                Vector3 right = Quaternion.Euler(0f, degrees * ((i + 1f) / steps - 0.5f), 0f) * Vector3.forward * radius;
                Vector3 top = Vector3.up * thick, rim = Vector3.up * crust;
                // Cheese, then the crust rising, then its outside.
                shape.Quad(top, left * 0.84f + top, right * 0.84f + top, top, Above(Vector3.zero, radius), Above(left * 0.84f, radius), Above(right * 0.84f, radius), Above(Vector3.zero, radius));
                shape.Quad(left * 0.84f + top, left * 0.93f + rim, right * 0.93f + rim, right * 0.84f + top, Above(left * 0.84f, radius), Above(left * 0.93f, radius), Above(right * 0.93f, radius), Above(right * 0.84f, radius));
                shape.Quad(right, right * 0.93f + rim, left * 0.93f + rim, left, Above(right, radius), Above(right * 0.93f, radius), Above(left * 0.93f, radius), Above(left, radius));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 edge = Quaternion.Euler(0f, side * degrees * 0.5f, 0f) * Vector3.forward * radius * 0.93f;
                Vector3 a = side < 0 ? edge : Vector3.zero, d = side < 0 ? Vector3.zero : edge;
                Vector2 brown = Above(edge, radius);
                shape.Quad(a, a + Vector3.up * (side < 0 ? crust : thick), d + Vector3.up * (side < 0 ? thick : crust), d, brown, brown, brown, brown);
            }
            return shape.ToMesh("Slice");
        }

        static Vector2 Above(Vector3 p, float radius) => new Vector2(0.5f + p.x / radius * 0.48f, 0.5f + p.z / radius * 0.48f);

        // A cable through the given points.
        public static Mesh Cable(Vector3[] points, float radius)
        {
            const int sides = 5;
            var shape = new Shape();
            for (int p = 0; p < points.Length; p++)
            {
                Vector3 along = (points[Mathf.Min(p + 1, points.Length - 1)] - points[Mathf.Max(p - 1, 0)]).normalized;
                Vector3 side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 over = Vector3.Cross(side, along);
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s * 2f * Mathf.PI / sides;
                    shape.Point(points[p] + (side * Mathf.Cos(angle) + over * Mathf.Sin(angle)) * radius, new Vector2((float)s / sides, p));
                }
            }
            shape.Grid(sides, points.Length - 1, 0);
            return shape.ToMesh("Cable");
        }

        // Always the same number between 0 and 1 for the same seed and index.
        public static float Random(int seed, int index) =>
            Mathf.Repeat(Mathf.Sin(seed * 12.9898f + index * 78.233f + 1.7f) * 4375.85f, 1f);

        static float Bulge(float value, float squareness) => Mathf.Sign(value) * Mathf.Pow(Mathf.Abs(value), 1f / squareness);

        static float Wave(Vector3 p, int seed) =>
            (Mathf.Sin(p.x * 1.9f + seed * 1.3f + p.z) + Mathf.Sin(p.y * 2.3f + seed * 2.1f - p.x) + Mathf.Sin(p.z * 2.1f + seed * 0.7f + p.y)) / 3f;

        // Collects points and squares, for shapes that aren't in here.
        public class Shape
        {
            readonly List<Vector3> points = new List<Vector3>();
            readonly List<Vector2> uvs = new List<Vector2>();
            readonly List<int> triangles = new List<int>();

            public int Count => points.Count;

            public void Point(Vector3 point, Vector2 uv)
            {
                points.Add(point);
                uvs.Add(uv);
            }

            // Bottom left, top left, top right, bottom right, seen from the front.
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = Count;
                Point(a, ua); Point(b, ub); Point(c, uc); Point(d, ud);
                Square(i, i + 1, i + 2, i + 3);
            }

            public void Grid(int columns, int rows, int first)
            {
                for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    int a = first + r * (columns + 1) + c;
                    Square(a, a + columns + 1, a + columns + 2, a + 1);
                }
            }

            // Like Grid, but seen from the other side.
            public void GridBack(int columns, int rows, int first)
            {
                for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    int a = first + r * (columns + 1) + c;
                    Square(a, a + 1, a + columns + 2, a + columns + 1);
                }
            }

            // Like Grid, but the last column joins up with the first.
            public void Ring(int columns, int rows, int first)
            {
                for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    int a = first + r * columns + c, b = first + r * columns + (c + 1) % columns;
                    Square(b, b + columns, a + columns, a);
                }
            }

            void Square(int a, int b, int c, int d)
            {
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(a); triangles.Add(c); triangles.Add(d);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.vertices = points.ToArray();
                mesh.uv = uvs.ToArray();
                mesh.triangles = triangles.ToArray();
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
