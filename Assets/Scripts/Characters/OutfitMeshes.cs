using System;
using UnityEngine;

namespace Shredmancer.Characters
{
    // Clothes, horns and jewellery that Unity has no primitive for. Anything worn on the
    // body is measured from the BodyShape, so it fits every body type.
    public static class OutfitMeshes
    {
        // A top that hugs the torso, from low to high (metres above the hips). In its texture the
        // middle is the front, and the picture's bottom and top are the garment's.
        public static Mesh Garment(BodyShape shape, float low, float high)
        {
            return Surface(48, 28, false, (u, v) =>
            {
                float y = Mathf.Lerp(low, high, v);
                Vector2 size = Fitted(shape, y);
                return Around(u, size.x, y, size.y);
            });
        }

        // A short flared skirt with a hem like the edge of a bat's wing. It drapes over whatever is behind it.
        public static Mesh Skirt(BodyShape shape, int points = 9, float length = 0.34f, float flare = 0.13f)
        {
            return Surface(points * 8, 14, true, (u, v) => OnSkirt(shape, u, 1f - v, points, length, flare));
        }

        // The point a fraction u around the skirt (0.5 = front) and a fraction down from its waistband.
        public static Vector3 OnSkirt(BodyShape shape, float u, float down, int points = 9, float length = 0.34f, float flare = 0.13f)
        {
            float scallop = Mathf.Abs(Mathf.Sin(u * points * Mathf.PI)); // 0 at the tip of a rib, 1 between two
            float y = 0.11f - (length - 0.08f * scallop) * down;
            Vector2 size = Fitted(shape, Mathf.Max(y, -0.02f));
            float out_ = 0.006f + flare * Mathf.Pow(down, 1.2f) * (1f - 0.12f * scallop);
            Vector3 point = Around(u, size.x + out_, y, size.y + out_);

            // Cloth hangs straight down from the widest thing above it, so it never goes back in.
            var flat = new Vector3(point.x, 0f, point.z);
            float reach = 0f;
            for (float above = y; above < 0.11f; above += 0.01f) reach = Mathf.Max(reach, GluteReach(shape, flat.normalized, above));
            if (reach + 0.015f > flat.magnitude) flat = flat.normalized * (reach + 0.015f);
            return new Vector3(flat.x, y, flat.z);
        }

        // Half the width and half the depth of a close-fitting top at this height above the hips.
        static Vector2 Fitted(BodyShape shape, float y)
        {
            const float room = 0.014f;
            float width = shape.torso;
            float waist = 0.23f * width * shape.waist, waistDepth = 0.17f * width * Mathf.Lerp(1f, shape.waist, 0.5f);
            float round = Round((y - 0.56f) / 0.2f); // the rounded top of the torso
            float chest = Round((y - 0.5f) / 0.21f); // and of the ribcage
            float ribs = Mathf.SmoothStep(0f, 1f, (y - 0.18f) / 0.24f);
            float hip = Mathf.SmoothStep(0f, 1f, (0.24f - y) / 0.26f);
            float across = Mathf.Max(waist * round, Mathf.Lerp(waist * round, 0.235f * width * chest, ribs), Mathf.Lerp(waist, 0.20f * width * shape.hips, hip));
            float deep = Mathf.Max(waistDepth * round, Mathf.Lerp(waistDepth * round, 0.175f * width * chest, ribs), Mathf.Lerp(waistDepth, 0.165f * width, hip));
            return new Vector2(across + room, deep + room);

            float Round(float past) => Mathf.Sqrt(Mathf.Max(0.02f, 1f - Mathf.Max(0f, past) * Mathf.Max(0f, past)));
        }

        // How far the glutes stick out in this direction. The numbers match MetalheadBuilder.BuildShape.
        static float GluteReach(BodyShape shape, Vector3 direction, float y)
        {
            if (shape.glutes <= 0f) return 0f;
            float tall = Mathf.Lerp(0.18f, 0.30f, shape.glutes) * 0.5f, wide = tall * shape.hips;
            float up = (y + 0.03f) / tall;
            if (up * up >= 1f) return 0f;
            float furthest = 0f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.095f * shape.torso * shape.hips, z = -0.10f * shape.torso - 0.05f * shape.glutes;
                // Where a line from the middle leaves the ball.
                float a = direction.x * direction.x / (wide * wide) + direction.z * direction.z / (tall * tall);
                float b = direction.x * x / (wide * wide) + direction.z * z / (tall * tall);
                float c = x * x / (wide * wide) + z * z / (tall * tall) + up * up - 1f;
                float inside = b * b - a * c;
                if (inside > 0f) furthest = Mathf.Max(furthest, (b + Mathf.Sqrt(inside)) / a);
            }
            return furthest;
        }

        // Two bat wings standing up from the shoulders, for a collar.
        public static Mesh Wings()
        {
            const int perWing = 18, rows = 6, ribs = 3;
            Mesh left = Wing(-1f), right = Wing(1f);
            return Join("Wings", left, right);

            Mesh Wing(float side) => Surface(perWing, rows, true, (u, v) =>
            {
                float angle = Mathf.Lerp(28f, 118f, u) * Mathf.Deg2Rad; // measured from the back
                float scallop = Mathf.Abs(Mathf.Sin(u * ribs * Mathf.PI));
                float tall = Mathf.Lerp(0.31f, 0.13f, u) * (1f - 0.34f * scallop);
                float out_ = Mathf.Lerp(0.105f, 0.29f, Mathf.Pow(v, 0.8f));
                return new Vector3(side * Mathf.Sin(angle) * out_ * 1.15f, 0.645f + tall * v, -Mathf.Cos(angle) * out_ * 0.9f);
            });
        }

        // A curled, twisted lock of hair shaped like a horn. It stands on the origin and curves outwards along +X.
        public static Mesh Horn()
        {
            return Surface(16, 26, false, (u, v) =>
            {
                // Leans out at the bottom and curls back in at the top. The lean turns steadily, so the middle is an arc.
                const float lean = 1.05f, turn = 1.75f, long_ = 0.62f;
                float now = lean - turn * v;
                var middle = new Vector3(Mathf.Cos(now) - Mathf.Cos(lean), Mathf.Sin(lean) - Mathf.Sin(now), 0f) * (long_ / turn);
                var outward = new Vector3(Mathf.Cos(now), -Mathf.Sin(now), 0f);
                float angle = u * 2f * Mathf.PI;
                float twist = 1f + 0.09f * Mathf.Sin(angle * 2f + v * 24f);
                float radius = 0.15f * Mathf.Pow(1f - v * 0.985f, 0.8f) * twist;
                return middle + (outward * Mathf.Cos(angle) - Vector3.forward * Mathf.Sin(angle)) * radius;
            }, 0.02f, 0.24f, 0.32f, 0.68f);
        }

        // A fringe that lies on the head, short in the middle and longer at the temples.
        public static Mesh Bangs()
        {
            return Surface(60, 10, true, (u, v) =>
            {
                float across = u * 2f - 1f;
                float ragged = 2.2f * Mathf.Abs(Mathf.Sin(u * 34f)) + 1.5f * Mathf.Sin(u * 61f);
                float low = Mathf.Lerp(26f, -14f, Mathf.Pow(Mathf.Abs(across), 3.2f)) + ragged;
                float latitude = Mathf.Lerp(low, 74f, v) * Mathf.Deg2Rad;
                float longitude = across * 62f * Mathf.Deg2Rad;
                float radius = 0.5f + 0.045f * Mathf.Sqrt(Mathf.Max(0f, 1f - v * v)) - 0.012f * Mathf.Abs(across);
                return new Vector3(-Mathf.Sin(longitude) * Mathf.Cos(latitude), Mathf.Sin(latitude), Mathf.Cos(longitude) * Mathf.Cos(latitude)) * radius;
            }, 0.02f, 0.27f, 0.30f, 0.68f);
        }

        // The end of a devil's tail, 1 unit tall, pointing down from the origin.
        public static Mesh Spade()
        {
            return Surface(20, 14, false, (u, v) =>
            {
                float down = 1f - v;
                float wide = down < 0.35f ? Mathf.Lerp(0.06f, 0.42f, Mathf.Pow(down / 0.35f, 1.4f)) : 0.42f * Mathf.Pow((1f - down) / 0.65f, 0.8f);
                float drop = down < 0.35f ? down * 0.8f : Mathf.Lerp(0.28f, 1f, (down - 0.35f) / 0.65f);
                return Around(u, wide, -drop, Mathf.Min(wide, 0.13f));
            }, 0.02f, 0.24f, 0.32f, 0.68f);
        }

        // A ring 1 unit across, lying flat around the Y axis.
        public static Mesh Ring(float thickness = 0.07f)
        {
            return Surface(32, 8, false, (u, v) =>
            {
                float around = u * 2f * Mathf.PI, tube = v * 2f * Mathf.PI;
                float radius = 0.5f - thickness * 0.5f * Mathf.Cos(tube);
                return new Vector3(-Mathf.Sin(around) * radius, -Mathf.Sin(tube) * thickness * 0.5f, Mathf.Cos(around) * radius);
            });
        }

        // ---------- Helpers ----------

        // u goes around the body, with 0.5 at the front, the same way as on the Head mesh.
        static Vector3 Around(float u, float across, float y, float deep)
        {
            float angle = (u - 0.5f) * 2f * Mathf.PI;
            return new Vector3(-Mathf.Sin(angle) * across, y, Mathf.Cos(angle) * deep);
        }

        // Bends a flat grid into the shape that "place" describes. Two-sided ones can be seen from the inside too.
        static Mesh Surface(int columns, int rows, bool twoSided, Func<float, float, Vector3> place,
                            float uFrom = 0f, float uTo = 1f, float vFrom = 0f, float vTo = 1f)
        {
            int stride = columns + 1, count = stride * (rows + 1);
            var vertices = new Vector3[count];
            var uvs = new Vector2[count];
            for (int r = 0; r <= rows; r++)
            for (int c = 0; c <= columns; c++)
            {
                float u = (float)c / columns, v = (float)r / rows;
                vertices[r * stride + c] = place(u, v);
                uvs[r * stride + c] = new Vector2(Mathf.Lerp(uFrom, uTo, u), Mathf.Lerp(vFrom, vTo, v));
            }
            int[] triangles = CharacterMeshes.GridTriangles(columns, rows);
            Mesh front = Finish(vertices, uvs, triangles);

            // Where the grid closes on itself, both edges need the same shading or a seam shows.
            Vector3[] normals = front.normals;
            for (int r = 0; r <= rows; r++)
            {
                int first = r * stride, last = first + columns;
                if ((vertices[first] - vertices[last]).sqrMagnitude > 1e-8f) continue;
                normals[first] = normals[last] = (normals[first] + normals[last]).normalized;
            }
            front.normals = normals;
            if (!twoSided) return front;

            var flipped = (int[])triangles.Clone();
            Array.Reverse(flipped);
            return Join("Surface", front, Finish(vertices, uvs, flipped));
        }

        static Mesh Finish(Vector3[] vertices, Vector2[] uvs, int[] triangles)
        {
            var mesh = new Mesh();
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh Join(string name, Mesh a, Mesh b)
        {
            Vector3[] vertices = Both(a.vertices, b.vertices), normals = Both(a.normals, b.normals);
            Vector2[] uvs = Both(a.uv, b.uv);
            int[] triangles = Both(a.triangles, b.triangles);
            int shift = a.vertices.Length;
            for (int i = a.triangles.Length; i < triangles.Length; i++) triangles[i] += shift;

            var mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.normals = normals;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;

            T[] Both<T>(T[] first, T[] second)
            {
                var all = new T[first.Length + second.Length];
                first.CopyTo(all, 0);
                second.CopyTo(all, first.Length);
                return all;
            }
        }
    }
}
