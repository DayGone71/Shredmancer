using System.Collections.Generic;
using UnityEngine;

namespace Shredmancer.Characters
{
    // Tops that fit anybody. They are shrink-wrapped around whatever the body is made of, so a belly,
    // a bust or huge shoulders push the cloth out by themselves.
    public static class PersonClothes
    {
        public const float Neck = 0.75f; // metres above the hips

        // The picture on a top runs from Lowest to Neck, wherever the hem is.
        const float Lowest = -0.12f;
        const int Columns = 48, Rows = 26;

        struct Lump
        {
            public Vector3 position, scale;
            public Quaternion back;
            public bool capsule;
        }

        // room:  metres between the skin and the cloth.
        // loose: 0 = hugs every curve, 1 = hangs straight down from the widest place above.
        // open:  how much of the front is left open, as a share of the way around. Open tops show their lining.
        public static Mesh Top(WindmillBody body, float hem, float room, float loose, float open)
        {
            List<Lump> lumps = Lumps(body);
            var reach = new float[(Rows + 1) * (Columns + 1)];
            float rowHeight = (Neck - hem) / Rows;
            for (int r = Rows; r >= 0; r--)
            for (int c = 0; c <= Columns; c++)
            {
                float y = hem + rowHeight * r;
                Vector3 direction = Direction(c, open);
                float furthest = 0.075f;
                foreach (Lump lump in lumps) furthest = Mathf.Max(furthest, Exit(lump, y, direction));
                if (r < Rows && y < 0.52f) furthest = Mathf.Max(furthest, reach[At(r + 1, c)] - rowHeight * Mathf.Lerp(3f, 0.12f, loose));
                reach[At(r, c)] = furthest;
            }
            // Over wide hips the cloth widens bit by bit, instead of jutting out at the hem.
            for (int r = 1; r <= Rows; r++)
            for (int c = 0; c <= Columns; c++)
                if (hem + rowHeight * r < 0.40f) reach[At(r, c)] = Mathf.Max(reach[At(r, c)], reach[At(r - 1, c)] - rowHeight * 0.75f);
            for (int pass = 0; pass < 3; pass++) reach = Smooth(reach, open <= 0f);

            var vertices = new Vector3[reach.Length];
            var uvs = new Vector2[reach.Length];
            for (int r = 0; r <= Rows; r++)
            for (int c = 0; c <= Columns; c++)
            {
                float y = hem + rowHeight * r;
                Vector3 direction = Direction(c, open);
                vertices[At(r, c)] = direction * (reach[At(r, c)] + room) + Vector3.up * y;
                uvs[At(r, c)] = new Vector2(Share(c, open), Mathf.InverseLerp(Lowest, Neck, y));
            }
            return Finish(vertices, uvs, open);
        }

        static int At(int row, int column) => row * (Columns + 1) + column;

        // 0.5 = the front, unless it's open: then the edges are at the front and the middle is the back.
        static float Share(int column, float open)
        {
            float share = (float)column / Columns;
            return open <= 0f ? share : 0.5f + open * 0.5f + share * (1f - open);
        }

        static Vector3 Direction(int column, float open)
        {
            float angle = (Share(column, open) - 0.5f) * 2f * Mathf.PI;
            return new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
        }

        // Rounds off the creases between the lumps. Never moves inwards.
        static float[] Smooth(float[] reach, bool closed)
        {
            var smooth = new float[reach.Length];
            for (int r = 0; r <= Rows; r++)
            for (int c = 0; c <= Columns; c++)
            {
                int left = c > 0 ? c - 1 : closed ? Columns - 1 : 0, right = c < Columns ? c + 1 : closed ? 1 : Columns;
                float around = reach[At(r, left)] + reach[At(r, right)] + reach[At(Mathf.Max(r - 1, 0), c)] + reach[At(Mathf.Min(r + 1, Rows), c)];
                smooth[At(r, c)] = Mathf.Max(reach[At(r, c)], around * 0.25f);
            }
            return smooth;
        }

        // Everything the top has to go around, measured from the hips.
        static List<Lump> Lumps(WindmillBody body)
        {
            var lumps = new List<Lump>();
            foreach (Transform part in body.hips) Add(part, Vector3.zero);
            foreach (Transform part in body.transform)
                if (part.name == "Pelvis" || part.name == "Glute") Add(part, body.hips.localPosition);
            return lumps;

            void Add(Transform part, Vector3 from)
            {
                bool capsule = part.name == "Torso" || part.name == "Shoulders";
                if (!capsule && !IsBody(part.name)) return;
                lumps.Add(new Lump { position = part.localPosition - from, scale = part.localScale, back = Quaternion.Inverse(part.localRotation), capsule = capsule });
            }
        }

        public static bool IsBody(string part) =>
            part == "Torso" || part == "Shoulders" || part == "Ribcage" || part == "Chest" || part == "Belly" || part == "Ab" || part == "Bust" || part == "Pelvis" || part == "Glute";

        // How far from the spine you leave a lump when you walk in this direction, at this height. 0 = you never meet it.
        static float Exit(Lump lump, float y, Vector3 direction)
        {
            // In the lump's own space it's a plain ball or capsule, 1 wide.
            Vector3 start = lump.back * (new Vector3(0f, y, 0f) - lump.position), along = lump.back * direction;
            start = new Vector3(start.x / lump.scale.x, start.y / lump.scale.y, start.z / lump.scale.z);
            along = new Vector3(along.x / lump.scale.x, along.y / lump.scale.y, along.z / lump.scale.z);
            if (!lump.capsule) return Ball(start, along);

            float furthest = Mathf.Max(Ball(start - Vector3.up * 0.5f, along), Ball(start + Vector3.up * 0.5f, along));
            Vector3 flatStart = new Vector3(start.x, 0f, start.z), flatAlong = new Vector3(along.x, 0f, along.z);
            float tube = Ball(flatStart, flatAlong);
            return Mathf.Abs(start.y + along.y * tube) <= 0.5f ? Mathf.Max(furthest, tube) : furthest;
        }

        static float Ball(Vector3 start, Vector3 along)
        {
            float a = Vector3.Dot(along, along), b = Vector3.Dot(start, along), c = Vector3.Dot(start, start) - 0.25f;
            float inside = b * b - a * c;
            return a < 1e-6f || inside <= 0f ? 0f : Mathf.Max(0f, (Mathf.Sqrt(inside) - b) / a);
        }

        static Mesh Finish(Vector3[] vertices, Vector2[] uvs, float open)
        {
            int[] triangles = CharacterMeshes.GridTriangles(Columns, Rows);
            var mesh = new Mesh { vertices = vertices, uv = uvs, triangles = triangles };
            mesh.RecalculateNormals();
            Vector3[] normals = mesh.normals;
            Object.DestroyImmediate(mesh); // only its normals were needed
            if (open <= 0f)
                for (int r = 0; r <= Rows; r++)
                {
                    int first = At(r, 0), last = At(r, Columns);
                    normals[first] = normals[last] = (normals[first] + normals[last]).normalized;
                }

            // The inside, for looking up a hem or into an open jacket.
            int count = vertices.Length;
            var bothVertices = new Vector3[count * 2];
            var bothNormals = new Vector3[count * 2];
            var bothUvs = new Vector2[count * 2];
            var bothTriangles = new int[triangles.Length * 2];
            for (int i = 0; i < count; i++)
            {
                bothVertices[i] = bothVertices[i + count] = vertices[i];
                bothNormals[i] = normals[i];
                bothNormals[i + count] = -normals[i];
                bothUvs[i] = uvs[i];
                bothUvs[i + count] = new Vector2(0.02f, 0.02f);
            }
            for (int i = 0; i < triangles.Length; i++)
            {
                bothTriangles[i] = triangles[i];
                bothTriangles[triangles.Length + i] = triangles[triangles.Length - 1 - i] + count;
            }
            mesh = new Mesh { name = "Top", vertices = bothVertices, uv = bothUvs, triangles = bothTriangles, normals = bothNormals };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
