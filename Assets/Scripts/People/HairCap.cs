using UnityEngine;

namespace Shredmancer.Characters
{
    // The flat type of hair: buzz cuts, flat-tops, stubble and trimmed beards. It's one solid shape that grows out of
    // the head. Hair of any other type has nothing to do with this: that's all HairStrands.
    public static class HairCap
    {
        const float Bare = 0.47f; // just under the skin, where nobody sees it
        public const float Tallest = 0.12f; // metres

        // The grid of points a cap is made of. The same for everybody, so it's worked out once.
        class Grid
        {
            public int columns, rows;
            public bool scalp;
            public Vector3[] directions;
            public Vector2[] uvs;
            public int[] triangles;
            public HairRoots.Mix[] near, nearLip;
        }

        static Grid scalpGrid, beardGrid;

        static Grid ForScalp => scalpGrid ?? (scalpGrid = Lay(60, 34, 180f, -48f, 90f, true));
        static Grid ForBeard => beardGrid ?? (beardGrid = Lay(44, 30, 86f, -86f, 8f, false));

        // How far it stands off the skin, in metres. Longer than this it would fall over.
        public static float Height(float length) => Mathf.Min(length, Tallest);

        static Grid Lay(int columns, int rows, float halfWidth, float low, float high, bool scalp)
        {
            int count = (columns + 1) * (rows + 1);
            var grid = new Grid
            {
                columns = columns, rows = rows, scalp = scalp, directions = new Vector3[count], uvs = new Vector2[count],
                triangles = CharacterMeshes.GridTriangles(columns, rows), near = new HairRoots.Mix[count], nearLip = new HairRoots.Mix[count],
            };
            for (int i = 0; i < count; i++)
            {
                float around = Mathf.Lerp(-halfWidth, halfWidth, (float)(i % (columns + 1)) / columns) * Mathf.Deg2Rad;
                float up = Mathf.Lerp(low, high, (float)(i / (columns + 1)) / rows) * Mathf.Deg2Rad;
                var direction = new Vector3(-Mathf.Sin(around) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(around) * Mathf.Cos(up));
                grid.directions[i] = direction;
                grid.uvs[i] = new Vector2(around * 5f / (2f * Mathf.PI), 0.55f + 0.4f * Mathf.Sin(up)); // the top of the hair picture is the roots
                grid.near[i] = HairRoots.Around(direction, scalp, false);
                if (!scalp) grid.nearLip[i] = HairRoots.Around(direction, false, true);
            }
            return grid;
        }

        // Shapes the mesh after the hair. headSize is how wide the head is in metres. False when nothing grows there.
        public static bool Shape(Mesh mesh, HairStyle style, bool scalp, float headSize)
        {
            Grid grid = scalp ? ForScalp : ForBeard;
            var vertices = new Vector3[grid.directions.Length];
            bool any = false;
            if (!style.TypeOn(scalp).solid)
            {
                mesh.Clear();
                return false;
            }
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 direction = grid.directions[i];
                bool lip = false;
                float edge = scalp ? HairLines.Scalp(style.line, direction) : HairLines.Beard(style.beardLine, direction, out lip);
                float radius = Bare;
                if (edge > 0f)
                {
                    HairRoots.Mix near = lip ? grid.nearLip[i] : grid.near[i];
                    float shown = near.Of(style.lengths);
                    // Nothing about hair is perfectly smooth. Thin hair leaves patches of skin.
                    float lumps = Mathf.Sin(direction.x * 31f + direction.y * 9f) * Mathf.Sin(direction.y * 27f + direction.z * 11f) * Mathf.Sin(direction.z * 29f + direction.x * 7f);
                    float patches = Mathf.Sin(direction.x * 11f + direction.y * 5f) * Mathf.Sin(direction.y * 10f + direction.z * 6f + 1f) + 0.4f * Mathf.Sin(direction.z * 13f + direction.x * 4f);
                    float cover = HairLines.Ramp(0.30f, 0.55f, style.Density(direction, scalp) + patches * 0.25f);
                    float height = Height(shown) * (1f + 0.1f * lumps) / headSize;
                    // Longer hair on top is levelled off, like a drill sergeant's.
                    float level = Mathf.Clamp((0.47f + height) / Mathf.Max(0.3f, direction.y), 0.5f + height * 0.5f, 0.5f + height * 1.6f);
                    float tall = Mathf.Lerp(0.5f + height, level, scalp ? HairLines.Ramp(0.02f, 0.05f, shown) * HairLines.Ramp(0.35f, 0.6f, direction.y) : 0f);
                    radius = Mathf.Lerp(Bare, tall, edge * HairLines.Ramp(0f, 0.004f, shown) * cover);
                    any |= radius > 0.5f;
                }
                vertices[i] = direction * radius;
            }

            mesh.vertices = vertices;
            mesh.uv = grid.uvs;
            mesh.triangles = grid.triangles;
            mesh.RecalculateNormals();
            if (scalp)
            {
                // Where the grid closes at the back, both edges need the same shading or a seam shows.
                Vector3[] normals = mesh.normals;
                for (int r = 0; r <= grid.rows; r++)
                {
                    int first = r * (grid.columns + 1), last = first + grid.columns;
                    normals[first] = normals[last] = (normals[first] + normals[last]).normalized;
                }
                mesh.normals = normals;
            }
            mesh.RecalculateBounds();
            return any;
        }
    }
}
