using System.Collections.Generic;
using UnityEngine;

namespace Shredmancer.Gear
{
    // Cuts shapes out of a flat outline, like a jigsaw cuts a guitar body out of a plank.
    public static class GearMeshes
    {
        // The front faces +Z. The texture is stretched once over the front, the right way round.
        public static Mesh Plank(string name, Vector2[] outline, float back, float front)
        {
            var points = new List<Vector2>(outline);
            if (Area(points) < 0f) points.Reverse(); // always go round the same way
            int n = points.Count;

            Vector2 low = points[0], high = points[0];
            foreach (Vector2 p in points)
            {
                low = Vector2.Min(low, p);
                high = Vector2.Max(high, p);
            }

            // Front, back, then four corners per side so the edges stay hard.
            var vertices = new Vector3[n * 6];
            var normals = new Vector3[n * 6];
            var uvs = new Vector2[n * 6];
            var triangles = new List<int>();

            for (int i = 0; i < n; i++)
            {
                Vector2 a = points[i], b = points[(i + 1) % n];
                vertices[i] = new Vector3(a.x, a.y, front);
                vertices[n + i] = new Vector3(a.x, a.y, back);
                normals[i] = Vector3.forward;
                normals[n + i] = Vector3.back;

                int side = 2 * n + i * 4;
                vertices[side] = new Vector3(a.x, a.y, back);
                vertices[side + 1] = new Vector3(b.x, b.y, back);
                vertices[side + 2] = new Vector3(b.x, b.y, front);
                vertices[side + 3] = new Vector3(a.x, a.y, front);
                Vector3 outward = new Vector3(b.y - a.y, a.x - b.x, 0f).normalized;
                for (int corner = 0; corner < 4; corner++) normals[side + corner] = outward;
                triangles.AddRange(new[] { side, side + 1, side + 2, side, side + 2, side + 3 });
            }
            for (int i = 0; i < vertices.Length; i++)
                uvs[i] = new Vector2((high.x - vertices[i].x) / (high.x - low.x), (vertices[i].y - low.y) / (high.y - low.y));

            foreach (int corner in Triangulate(points)) triangles.Add(corner);
            int[] face = triangles.GetRange(n * 6, triangles.Count - n * 6).ToArray();
            for (int i = 0; i < face.Length; i += 3)
                triangles.AddRange(new[] { n + face[i], n + face[i + 2], n + face[i + 1] });

            var mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Spins a profile (radius, height) around the Y axis, like a lathe. Go from the bottom to the top along
        // the outside. Put a point in twice for a hard edge. A flat picture is laid on top like a record label,
        // the right way round once the top is turned to face +Z; otherwise the picture is wrapped around the side.
        public static Mesh Lathe(string name, Vector2[] profile, bool flatPicture, int sides = 32)
        {
            int stride = sides + 1;
            float widest = 0f;
            foreach (Vector2 p in profile) widest = Mathf.Max(widest, p.x);

            var vertices = new Vector3[stride * profile.Length];
            var uvs = new Vector2[vertices.Length];
            for (int r = 0; r < profile.Length; r++)
            for (int c = 0; c <= sides; c++)
            {
                float angle = c * 2f * Mathf.PI / sides;
                var point = new Vector3(-Mathf.Sin(angle) * profile[r].x, profile[r].y, Mathf.Cos(angle) * profile[r].x);
                vertices[r * stride + c] = point;
                uvs[r * stride + c] = flatPicture
                    ? new Vector2(0.5f - point.x / (2f * widest), 0.5f - point.z / (2f * widest))
                    : new Vector2((float)c / sides, (float)r / (profile.Length - 1));
            }

            var triangles = new int[sides * (profile.Length - 1) * 6];
            int t = 0;
            for (int r = 0; r < profile.Length - 1; r++)
            for (int c = 0; c < sides; c++)
            {
                int a = r * stride + c, above = a + stride;
                foreach (int corner in new[] { a, above, a + 1, a + 1, above, above + 1 }) triangles[t++] = corner;
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            Vector3[] normals = mesh.normals;
            for (int r = 0; r < profile.Length; r++) // hide the seam
                normals[r * stride] = normals[r * stride + sides] = (normals[r * stride] + normals[r * stride + sides]).normalized;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }

        // Rounds off an outline: a smooth curve through all of its points.
        public static Vector2[] Smooth(Vector2[] points, int steps = 5)
        {
            int n = points.Length;
            var smooth = new Vector2[n * steps];
            for (int i = 0; i < n; i++)
            {
                Vector2 before = points[(i + n - 1) % n], a = points[i], b = points[(i + 1) % n], after = points[(i + 2) % n];
                for (int s = 0; s < steps; s++)
                {
                    float t = (float)s / steps;
                    smooth[i * steps + s] = 0.5f * (2f * a + (b - before) * t
                        + (2f * before - 5f * a + 4f * b - after) * (t * t)
                        + (3f * a - before - 3f * b + after) * (t * t * t));
                }
            }
            return smooth;
        }

        // Ear clipping: keep cutting off corners that have nothing inside them.
        static List<int> Triangulate(List<Vector2> points)
        {
            var left = new List<int>();
            for (int i = 0; i < points.Count; i++) left.Add(i);
            var triangles = new List<int>();

            while (left.Count > 3)
            {
                int ear = 0;
                for (int i = 0; i < left.Count; i++)
                    if (IsEar(points, left, i)) { ear = i; break; }
                AddCorner(triangles, left, ear);
                left.RemoveAt(ear);
            }
            AddCorner(triangles, left, 1);
            return triangles;
        }

        static void AddCorner(List<int> triangles, List<int> left, int i)
        {
            triangles.Add(left[(i + left.Count - 1) % left.Count]);
            triangles.Add(left[i]);
            triangles.Add(left[(i + 1) % left.Count]);
        }

        static bool IsEar(List<Vector2> points, List<int> left, int i)
        {
            int before = left[(i + left.Count - 1) % left.Count], here = left[i], after = left[(i + 1) % left.Count];
            Vector2 a = points[before], b = points[here], c = points[after];
            if (Turn(a, b, c) <= 0f) return false; // an inward corner
            foreach (int other in left)
            {
                if (other == before || other == here || other == after) continue;
                Vector2 p = points[other];
                if (Turn(a, b, p) >= 0f && Turn(b, c, p) >= 0f && Turn(c, a, p) >= 0f) return false;
            }
            return true;
        }

        static float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        static float Area(List<Vector2> points)
        {
            float area = 0f;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 a = points[i], b = points[(i + 1) % points.Count];
                area += a.x * b.y - b.x * a.y;
            }
            return area * 0.5f;
        }
    }
}
