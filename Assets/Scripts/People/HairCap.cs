using UnityEngine;

namespace Shredmancer.Characters
{
    // The hair that lies close to the head: stubble, crew cuts, short beards and the puff of an afro.
    // Long hair grows out of it as HairStrands, so no scalp shows between the locks.
    public static class HairCap
    {
        const float Bare = 0.47f; // just under the skin, where nobody sees it
        const float ScalpPuff = 0.30f, BeardPuff = 0.07f; // the biggest afro, in metres
        const float Shortest = 0.035f; // anything that sticks out less than this belongs to the cap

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

        // How far the cap stands off the skin, in metres.
        public static float Height(HairStyle style, bool scalp, float shown, float hold)
        {
            float curl = style.Type.curl;
            float flat = Mathf.Min(shown, Mathf.Lerp(0.022f, 0.06f, hold));
            float round = Mathf.Min(shown * 0.8f, scalp ? ScalpPuff : BeardPuff);
            return Mathf.Lerp(flat, Mathf.Max(flat, round), curl * curl) * Mathf.Lerp(0.45f, 1f, style.ThicknessAt(scalp));
        }

        // Whether hair sticks out of the cap far enough to need strands. An afro is all cap.
        public static bool NeedsStrands(HairStyle style, bool scalp, float shown, float hold) =>
            shown - Height(style, scalp, shown, hold) > Mathf.Lerp(Shortest, 0.12f, style.Type.curl);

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
            float reach = style.Type.reach, curl = style.Type.curl, enough = HairLines.Ramp(0.02f, 0.15f, style.ThicknessAt(scalp));
            bool any = false;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 direction = grid.directions[i];
                bool lip = false;
                float edge = scalp ? HairLines.Scalp(style.line, direction) : HairLines.Beard(style.beardLine, direction, out lip);
                float radius = Bare;
                if (edge > 0f)
                {
                    HairRoots.Mix near = lip ? grid.nearLip[i] : grid.near[i];
                    float shown = near.Of(style.lengths) * reach, height = 0.005f + Height(style, scalp, shown, style.Hold(near.Of(style.gel)));
                    // Curls are lumpy, and nothing about hair is perfectly smooth.
                    float lumps = Mathf.Sin(direction.x * 31f + direction.y * 9f) * Mathf.Sin(direction.y * 27f + direction.z * 11f) * Mathf.Sin(direction.z * 29f + direction.x * 7f);
                    height += lumps * Mathf.Min(height, 0.05f) * Mathf.Lerp(0.15f, 0.35f, curl);
                    radius = Mathf.Lerp(Bare, 0.5f + height / headSize, edge * HairLines.Ramp(0f, 0.004f, shown) * enough);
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
