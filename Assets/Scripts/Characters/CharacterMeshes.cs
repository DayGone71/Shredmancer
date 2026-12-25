using UnityEngine;

namespace Shredmancer.Characters
{
    // Meshes that Unity has no primitive for.
    public static class CharacterMeshes
    {
        // A ball for a head. Unlike Unity's own Sphere, we know exactly where the texture
        // lands: the middle of the image (the face) always points forward, along +Z.
        public static Mesh Head(int columns = 48, int rows = 32)
        {
            int stride = columns + 1;
            var vertices = new Vector3[stride * (rows + 1)];
            var tangents = new Vector4[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            for (int r = 0; r <= rows; r++)
            {
                float latitude = ((float)r / rows - 0.5f) * Mathf.PI;
                for (int c = 0; c <= columns; c++)
                {
                    int i = r * stride + c;
                    float longitude = ((float)c / columns - 0.5f) * 2f * Mathf.PI;
                    float ring = Mathf.Cos(latitude);
                    vertices[i] = 0.5f * new Vector3(-Mathf.Sin(longitude) * ring, Mathf.Sin(latitude), Mathf.Cos(longitude) * ring);
                    tangents[i] = new Vector4(-Mathf.Cos(longitude), 0f, -Mathf.Sin(longitude), -1f);
                    uvs[i] = new Vector2((float)c / columns, (float)r / rows);
                }
            }

            var mesh = new Mesh { name = "Head" };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = GridTriangles(columns, rows);

            var normals = new Vector3[vertices.Length];
            for (int i = 0; i < normals.Length; i++) normals[i] = vertices[i].normalized;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.RecalculateBounds();
            return mesh;
        }

        // The part of the head around the mouth, a hair's breadth in front of it. Every mouth picture is
        // painted for exactly this window of the face texture (2048 x 1024 pixels, counted from the top left).
        public static Mesh MouthPatch(int columns = 24, int rows = 20)
        {
            const float left = 768f / 2048f, right = 1280f / 2048f, bottom = 1f - 944f / 1024f, top = 1f - 560f / 1024f;
            int stride = columns + 1;
            var vertices = new Vector3[stride * (rows + 1)];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            for (int r = 0; r <= rows; r++)
            for (int c = 0; c <= columns; c++)
            {
                int i = r * stride + c;
                float longitude = (Mathf.Lerp(left, right, (float)c / columns) - 0.5f) * 2f * Mathf.PI;
                float latitude = (Mathf.Lerp(bottom, top, (float)r / rows) - 0.5f) * Mathf.PI;
                float ring = Mathf.Cos(latitude);
                normals[i] = new Vector3(-Mathf.Sin(longitude) * ring, Mathf.Sin(latitude), Mathf.Cos(longitude) * ring);
                vertices[i] = normals[i] * 0.502f;
                uvs[i] = new Vector2((float)c / columns, (float)r / rows);
            }

            var mesh = new Mesh { name = "Mouth Patch" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = GridTriangles(columns, rows);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Two pieces of ball, a hair's breadth behind the eye openings of the face. The usual middle of the eyes is
        // at pixels (902, 470) and (1146, 470) of the face texture, and that's where the texture coordinates are zero.
        public static Mesh EyePatch(int columns = 12, int rows = 10)
        {
            const float halfWidth = 96f, halfHeight = 66f;
            int stride = columns + 1, half = stride * (rows + 1);
            var vertices = new Vector3[half * 2];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            int[] grid = GridTriangles(columns, rows);
            var triangles = new int[grid.Length * 2];
            for (int eye = 0; eye < 2; eye++)
            {
                float middle = eye == 0 ? 902f : 1146f;
                for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= columns; c++)
                {
                    int i = eye * half + r * stride + c;
                    float x = Mathf.Lerp(-halfWidth, halfWidth, (float)c / columns), up = Mathf.Lerp(-halfHeight, halfHeight, (float)r / rows);
                    float longitude = ((middle + x) / 2048f - 0.5f) * 2f * Mathf.PI;
                    float latitude = (0.5f - (470f - up) / 1024f) * Mathf.PI;
                    float ring = Mathf.Cos(latitude);
                    normals[i] = new Vector3(-Mathf.Sin(longitude) * ring, Mathf.Sin(latitude), Mathf.Cos(longitude) * ring);
                    vertices[i] = normals[i] * 0.496f;
                    uvs[i] = new Vector2(x, up) * 0.01f;
                }
                for (int t = 0; t < grid.Length; t++) triangles[eye * grid.Length + t] = grid[t] + eye * half;
            }

            var mesh = new Mesh { name = "Eye Patch" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // A spike, 1 unit tall and 1 unit wide, standing on its base.
        public static Mesh Spike(int sides = 6)
        {
            // Every triangle gets its own corners, which keeps the edges hard.
            var vertices = new Vector3[sides * 3];
            var triangles = new int[vertices.Length];
            for (int s = 0; s < sides; s++)
            {
                vertices[s * 3] = Rim(s, sides);
                vertices[s * 3 + 1] = Vector3.up;
                vertices[s * 3 + 2] = Rim(s + 1, sides);
            }
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;

            var mesh = new Mesh { name = "Spike" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // A flat-top that sits on the Head mesh: short sides that go straight up, and a top as flat as a table.
        public static Mesh FlatTop(int columns = 64)
        {
            const int rows = 7;
            int stride = columns + 1;
            var vertices = new Vector3[stride * (rows + 1)];
            var uvs = new Vector2[vertices.Length];
            for (int c = 0; c <= columns; c++)
            {
                float longitude = ((float)c / columns - 0.5f) * 2f * Mathf.PI;
                float front = Mathf.Clamp01(Mathf.Cos(longitude) * 1.6f);
                // The hairline is high over the forehead and low at the back.
                float hairline = Mathf.Lerp(12f, 41f, front) * Mathf.Deg2Rad;
                float radius = 0.5f * Mathf.Cos(hairline) + 0.006f;
                float wide = Mathf.Lerp(0.455f, 0.42f, front);
                float bristle = 0.007f * Mathf.Sin(c * 2.4f * 7f); // a slightly uneven edge
                for (int r = 0; r <= rows; r++)
                {
                    float height, ring;
                    if (r == 0) { height = 0.5f * Mathf.Sin(hairline) - 0.01f; ring = radius - 0.012f; }
                    else if (r == 1) { height = 0.5f * Mathf.Sin(hairline) + 0.02f; ring = radius + 0.004f; }
                    else if (r == 2) { height = 0.45f; ring = Mathf.Max(wide, radius * 0.9f) + 0.004f; }
                    else if (r == 3) { height = 0.575f + bristle; ring = wide + 0.012f; }
                    else if (r == 4) { height = 0.605f + bristle; ring = wide - 0.012f; }
                    else { height = 0.612f; ring = wide * (rows - r) / 3f; }
                    int i = r * stride + c;
                    vertices[i] = new Vector3(-Mathf.Sin(longitude) * ring, height, Mathf.Cos(longitude) * ring);
                    uvs[i] = new Vector2((float)c / columns * 2f, 0.76f + 0.23f * r / rows); // the hair above the face in the texture
                }
            }

            var mesh = new Mesh { name = "Flat-top" };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = GridTriangles(columns, rows);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Vector3 Rim(int side, int sides)
        {
            float angle = side * 2f * Mathf.PI / sides;
            return new Vector3(Mathf.Cos(angle) * 0.5f, 0f, Mathf.Sin(angle) * 0.5f);
        }

        // Two triangles for every square of a grid that is (columns + 1) points wide.
        public static int[] GridTriangles(int columns, int rows)
        {
            var triangles = new int[columns * rows * 6];
            int t = 0;
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                int a = r * (columns + 1) + c;
                int above = a + columns + 1;
                triangles[t++] = a; triangles[t++] = above; triangles[t++] = a + 1;
                triangles[t++] = a + 1; triangles[t++] = above; triangles[t++] = above + 1;
            }
            return triangles;
        }
    }
}
