using System.Collections.Generic;
using UnityEngine;

namespace Shredmancer.Characters
{
    // Cut hair: it falls, tumbles and stays on the floor until somebody sweeps it up.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class HairClippings : MonoBehaviour
    {
        const int Most = 500, Points = 4, Sides = 3, Corners = Points * (Sides + 1);
        const float Floor = 0.006f;

        struct Piece
        {
            public Vector3 middle, speed, spin;
            public Quaternion turn;
            public bool lying;
        }

        readonly List<Piece> pieces = new List<Piece>();
        readonly List<Vector3[]> shapes = new List<Vector3[]>(); // the corners of each piece, around its own middle
        readonly List<Vector3[]> shades = new List<Vector3[]>(); // and which way they face
        Vector3[] vertices, normals;
        Mesh mesh;
        Material material;
        int next; // the oldest piece, which makes room when the floor is full
        bool moving;

        public void Use(Material cloth)
        {
            material = new Material(cloth);
            GetComponent<MeshRenderer>().sharedMaterial = material;
            mesh = new Mesh { name = "Cut hair" };
            mesh.MarkDynamic();
            vertices = new Vector3[Most * Corners];
            normals = new Vector3[vertices.Length];
            int[] tube = CharacterMeshes.GridTriangles(Sides, Points - 1);
            var triangles = new int[Most * tube.Length];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = tube[i % tube.Length] + i / tube.Length * Corners;
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }

        public void Sweep()
        {
            pieces.Clear();
            shapes.Clear();
            shades.Clear();
            next = 0;
            System.Array.Clear(vertices, 0, vertices.Length);
            mesh.vertices = vertices;
        }

        // path: where the cut-off end is now, from the cut to the tip.
        public void Add(List<Vector3> path, float width, HairStyle style)
        {
            float length = 0f;
            for (int p = 1; p < path.Count; p++) length += (path[p] - path[p - 1]).magnitude;
            if (length < 0.004f) return;
            material.color = Color.Lerp(style.roots, style.tips, 0.6f);

            Vector3 middle = path[0], tip = path[path.Count - 1];
            for (int p = 1; p < path.Count; p++) middle += path[p];
            middle /= path.Count;
            var shape = new Vector3[Corners];
            var shade = new Vector3[Corners];
            Vector3 along = (tip - path[0]).normalized, side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 up = Vector3.Cross(side, along);
            for (int p = 0; p < Points; p++)
            {
                float t = (float)p / (Points - 1), at = t * (path.Count - 1);
                int below = Mathf.Min((int)at, path.Count - 2);
                Vector3 centre = Vector3.Lerp(path[below], path[below + 1], at - below) - middle;
                float half = Mathf.Min(width * 0.35f, length * 0.4f) * (1f - 0.9f * t * t);
                for (int s = 0; s <= Sides; s++)
                {
                    float angle = s * 2f * Mathf.PI / Sides;
                    Vector3 way = side * Mathf.Cos(angle) + up * (Mathf.Sin(angle) * 0.5f);
                    shape[p * (Sides + 1) + s] = centre + way * half;
                    shade[p * (Sides + 1) + s] = way.normalized;
                }
            }

            var piece = new Piece
            {
                middle = middle,
                speed = new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(-0.2f, 0.3f), Random.Range(-0.25f, 0.25f)),
                spin = Random.insideUnitSphere * 260f,
                turn = Quaternion.identity,
            };
            if (pieces.Count < Most)
            {
                pieces.Add(piece);
                shapes.Add(shape);
                shades.Add(shade);
            }
            else
            {
                pieces[next] = piece;
                shapes[next] = shape;
                shades[next] = shade;
                next = (next + 1) % Most;
            }
            moving = true;
        }

        void LateUpdate()
        {
            if (!moving) return;
            moving = false;
            float time = Mathf.Min(Time.deltaTime, 0.05f);
            for (int i = 0; i < pieces.Count; i++)
            {
                Piece piece = pieces[i];
                if (piece.lying) continue;
                moving = true;
                piece.speed += Vector3.down * (9.81f * time);
                piece.speed *= Mathf.Exp(-3.2f * time); // hair is light, so the air holds it up a little
                piece.middle += piece.speed * time;
                piece.turn = Quaternion.Euler(piece.spin * time) * piece.turn;
                if (piece.middle.y < Floor)
                {
                    piece.middle.y = Floor + 0.0004f * (i % 10);
                    piece.lying = true;
                }
                pieces[i] = piece;

                for (int c = 0; c < Corners; c++)
                {
                    Vector3 corner = piece.turn * shapes[i][c];
                    // Lying down, it's as flat as hair gets.
                    if (piece.lying) corner.y *= 0.04f;
                    vertices[i * Corners + c] = piece.middle + corner;
                    normals[i * Corners + c] = piece.lying ? Vector3.up : piece.turn * shades[i][c];
                }
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.RecalculateBounds();
        }
    }
}
