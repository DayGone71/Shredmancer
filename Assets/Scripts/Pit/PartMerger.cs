using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shredmancer.Pit
{
    // Makes a body cheap to draw. A person is about 40 separate capsules and spheres, and every light
    // in the club draws each of them again. This turns them into one skinned mesh, with the old parts
    // as its bones, so it moves exactly the same but is drawn once per material.
    public static class PartMerger
    {
        // Everybody is made of the same few balls and capsules, and asking Unity for a mesh copies it every time.
        class Shape
        {
            public Vector3[] vertices, normals;
            public Vector2[] uvs;
            public Vector4[] tangents;
            public int[] triangles;
        }

        static readonly ConditionalWeakTable<Mesh, Shape> known = new ConditionalWeakTable<Mesh, Shape>();

        static Shape Read(Mesh mesh)
        {
            if (known.TryGetValue(mesh, out Shape shape)) return shape;
            int count = mesh.vertexCount;
            shape = new Shape { vertices = mesh.vertices, normals = mesh.normals, uvs = mesh.uv, tangents = mesh.tangents, triangles = mesh.triangles };
            if (shape.uvs.Length != count) shape.uvs = new Vector2[count];
            if (shape.tangents == null || shape.tangents.Length != count)
            {
                shape.tangents = new Vector4[count];
                for (int i = 0; i < count; i++) shape.tangents[i] = new Vector4(1f, 0f, 0f, 1f);
            }
            if (mesh.name == "Sphere" || mesh.name == "Capsule" || mesh.name == "Cylinder") known.Add(mesh, shape); // the rest is only used once
            return shape;
        }

        // Parts with a script on them (hair, mouths) stay as they are.
        public static void Merge(Transform root, Transform middle)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tangents = new List<Vector4>();
            var weights = new List<BoneWeight>();
            var bones = new List<Transform>();
            var materials = new List<Material>();
            var pieces = new List<List<int>>();

            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                Mesh mesh = filter.sharedMesh;
                if (renderer == null || !renderer.enabled || filter.GetComponent<MonoBehaviour>() != null) continue;
                if (mesh == null || !mesh.isReadable || mesh.subMeshCount != 1 || renderer.sharedMaterial == null) continue;

                int piece = materials.IndexOf(renderer.sharedMaterial);
                if (piece < 0)
                {
                    piece = materials.Count;
                    materials.Add(renderer.sharedMaterial);
                    pieces.Add(new List<int>());
                }

                Shape shape = Read(mesh);
                int first = vertices.Count;
                List<int> triangles = pieces[piece];
                foreach (int corner in shape.triangles) triangles.Add(first + corner);
                vertices.AddRange(shape.vertices);
                uvs.AddRange(shape.uvs);
                tangents.AddRange(shape.tangents);

                // Bones that are stretched would bend the shading, so bend it the other way first.
                Vector3 size = filter.transform.lossyScale;
                foreach (Vector3 normal in shape.normals)
                    normals.Add(new Vector3(normal.x / (size.x * size.x), normal.y / (size.y * size.y), normal.z / (size.z * size.z)).normalized);

                var weight = new BoneWeight { boneIndex0 = bones.Count, weight0 = 1f };
                for (int i = 0; i < shape.vertices.Length; i++) weights.Add(weight);
                bones.Add(filter.transform);
                Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
            }
            if (bones.Count == 0) return;

            var merged = new Mesh { name = root.name + " merged" };
            if (vertices.Count > 65000) merged.indexFormat = IndexFormat.UInt32;
            merged.SetVertices(vertices);
            merged.SetNormals(normals);
            merged.SetUVs(0, uvs);
            merged.SetTangents(tangents);
            merged.boneWeights = weights.ToArray();
            var poses = new Matrix4x4[bones.Count]; // every corner is already where its own bone wants it
            for (int i = 0; i < poses.Length; i++) poses[i] = Matrix4x4.identity;
            merged.bindposes = poses;
            merged.subMeshCount = pieces.Count;
            for (int i = 0; i < pieces.Count; i++) merged.SetTriangles(pieces[i], i, false);
            merged.bounds = new Bounds(Vector3.zero, Vector3.one * 4f);

            var body = new GameObject("Merged body").AddComponent<SkinnedMeshRenderer>();
            body.transform.SetParent(root, false);
            body.sharedMesh = merged;
            body.sharedMaterials = materials.ToArray();
            body.bones = bones.ToArray();
            body.rootBone = middle;
            body.localBounds = merged.bounds; // around the hips, arms and legs included
            body.quality = SkinQuality.Bone1;
        }
    }
}
