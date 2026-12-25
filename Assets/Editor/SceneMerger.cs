using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shredmancer.EditorTools
{
    // Makes scenery cheap to draw. Every light draws every separate thing in its reach again, so this
    // glues everything under one parent together, into one mesh per material.
    // Colliders stay where they are. Things that aren't static (glows that flicker, moving parts) are left alone.
    public static class SceneMerger
    {
        class Pile
        {
            public Material material;
            public ShadowCastingMode shadows;
            public readonly List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<Vector4> tangents = new List<Vector4>();
            public readonly List<int> triangles = new List<int>();
        }

        public static void Merge(Transform root)
        {
            var piles = new List<Pile>();
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (!filter.gameObject.isStatic || renderer == null || !renderer.enabled || renderer.sharedMaterial == null) continue;

                Pile pile = piles.Find(p => p.material == renderer.sharedMaterial && p.shadows == renderer.shadowCastingMode);
                if (pile == null) piles.Add(pile = new Pile { material = renderer.sharedMaterial, shadows = renderer.shadowCastingMode });
                Add(pile, filter.sharedMesh, filter.transform, root);
                Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
            }

            foreach (Pile pile in piles)
            {
                var mesh = new Mesh { name = root.name + " " + pile.material.name };
                if (pile.vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.vertices = pile.vertices.ToArray();
                mesh.normals = pile.normals.ToArray();
                mesh.uv = pile.uvs.ToArray();
                mesh.tangents = pile.tangents.ToArray();
                mesh.triangles = pile.triangles.ToArray();
                mesh.RecalculateBounds();

                var merged = new GameObject("Merged " + pile.material.name, typeof(MeshFilter), typeof(MeshRenderer));
                merged.transform.SetParent(root, false);
                merged.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = merged.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = pile.material;
                renderer.shadowCastingMode = pile.shadows;
            }
        }

        static void Add(Pile pile, Mesh mesh, Transform from, Transform root)
        {
            int first = pile.vertices.Count, count = mesh.vertexCount;
            foreach (Vector3 vertex in mesh.vertices) pile.vertices.Add(root.InverseTransformPoint(from.TransformPoint(vertex)));

            Quaternion turn = Quaternion.Inverse(root.rotation) * from.rotation;
            Vector3 size = from.lossyScale;
            foreach (Vector3 n in mesh.normals) pile.normals.Add((turn * new Vector3(n.x / size.x, n.y / size.y, n.z / size.z)).normalized);

            Vector2[] uv = mesh.uv;
            Vector4[] tangents = mesh.tangents;
            for (int i = 0; i < count; i++)
            {
                pile.uvs.Add(uv != null && uv.Length == count ? uv[i] : Vector2.zero);
                Vector4 t = tangents != null && tangents.Length == count ? tangents[i] : new Vector4(1f, 0f, 0f, 1f);
                Vector3 along = turn * new Vector3(t.x, t.y, t.z);
                pile.tangents.Add(new Vector4(along.x, along.y, along.z, t.w));
            }
            foreach (int corner in mesh.triangles) pile.triangles.Add(first + corner);
        }

        // Everything under this parent, so lights can pick who they shine on with their culling mask.
        public static void SetLayer(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            for (int i = 0; i < root.childCount; i++) SetLayer(root.GetChild(i), layer);
        }
    }
}
