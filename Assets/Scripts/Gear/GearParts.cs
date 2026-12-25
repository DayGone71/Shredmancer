using UnityEngine;

namespace Shredmancer.Gear
{
    // Small helpers for putting gear together out of simple shapes.
    public static class GearParts
    {
        public static Transform Shape(PrimitiveType shape, string name, Transform parent, Material material, Vector3 position, Vector3 size)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(part.GetComponent<Collider>()); // nothing bumps into it yet
            return Place(part, name, parent, material, position, size);
        }

        public static Transform FromMesh(Mesh mesh, Transform parent, Material material, Vector3 position)
        {
            var part = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            return Place(part, mesh.name, parent, material, position, Vector3.one);
        }

        // A round bar between two points. Unity's cylinder is 2 tall and 1 wide.
        public static Transform Rod(string name, Transform parent, Material material, Vector3 from, Vector3 to, float radius)
        {
            Transform rod = Shape(PrimitiveType.Cylinder, name, parent, material, (from + to) * 0.5f,
                new Vector3(radius * 2f, (to - from).magnitude * 0.5f, radius * 2f));
            rod.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            return rod;
        }

        static Transform Place(GameObject part, string name, Transform parent, Material material, Vector3 position, Vector3 size)
        {
            part.name = name;
            part.GetComponent<Renderer>().sharedMaterial = material;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            return part.transform;
        }
    }
}
