using UnityEngine;

namespace Shredmancer.Characters
{
    // Loose locks of hair that swing when the head moves. Each lock is a chain of points:
    // the first is stuck to the scalp, the rest fall, swing and get pulled back into line.
    [ExecuteAlways] // so the hair also shows in the Scene view, outside Play mode
    [DefaultExecutionOrder(100)] // after the body has moved
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class HairLocks : MonoBehaviour
    {
        public Transform head;   // the ball, 1 unit wide before scaling
        public Transform torso;  // the capsule, so hair lies on the back instead of inside it
        public int lockCount = 44;
        public float length = 0.5f;
        public float rootWidth = 0.10f;
        [Range(0.9f, 1f)] public float swing = 0.988f; // higher = wilder
        public bool dreads;      // round, lumpy and as thick at the end as at the root

        const int Points = 8;
        const int Sides = 6;
        const float Step = 1f / 120f;

        Vector3[] roots;               // on the scalp, in the head's own space
        Vector3[] now, before;         // every point of every lock, in the world
        float[] lockLength;
        Vector3[] vertices;
        Mesh mesh;
        float leftover;

        void OnEnable()
        {
            if (head != null) Restart();
        }

        void OnDisable()
        {
            if (mesh != null) DestroyImmediate(mesh);
        }

        // Grows the hair again and lets it hang still.
        public void Restart()
        {
            ChooseRoots();
            now = new Vector3[lockCount * Points];
            before = new Vector3[now.Length];
            for (int i = 0; i < lockCount; i++)
            for (int p = 0; p < Points; p++)
            {
                Vector3 root = head.TransformPoint(roots[i]);
                Vector3 outward = (root - head.position).normalized;
                int n = i * Points + p;
                now[n] = before[n] = root + (outward * 0.3f + Vector3.down * 0.7f) * (lockLength[i] * p / (Points - 1));
            }
            for (int i = 0; i < 180; i++) Simulate();
            leftover = 0f;
            CreateMesh();
            UpdateMesh();
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || now == null) return;
            leftover += Mathf.Min(Time.deltaTime, 0.05f);
            while (leftover >= Step)
            {
                leftover -= Step;
                Simulate();
            }
            UpdateMesh();
        }

        // Spreads the locks evenly over the scalp, leaving the face free.
        void ChooseRoots()
        {
            roots = new Vector3[lockCount];
            lockLength = new float[lockCount];
            int found = 0;
            for (int i = 0; found < lockCount; i++)
            {
                float height = 0.93f - 1.0f * Mathf.Repeat(i * 0.618034f, 1f);
                float around = i * 2.399963f;
                float ring = Mathf.Sqrt(1f - height * height);
                var direction = new Vector3(Mathf.Sin(around) * ring, height, Mathf.Cos(around) * ring);
                if (direction.z > 0.12f) continue;
                roots[found] = direction * 0.48f;
                lockLength[found] = length * (0.8f + 0.35f * Mathf.Repeat(i * 0.7548777f, 1f));
                found++;
            }
        }

        void Simulate()
        {
            Vector3 headCentre = head.position;
            float headRadius = head.lossyScale.x * 0.5f + 0.012f;
            Vector3 fall = Vector3.down * (9.81f * Step * Step);
            Vector3 spine = torso.up * (torso.lossyScale.y - torso.lossyScale.x * 0.5f);
            Vector3 low = torso.position - spine, high = torso.position + spine;
            float torsoRadius = torso.lossyScale.x * 0.46f;

            for (int i = 0; i < lockCount; i++)
            {
                int first = i * Points;
                float gap = lockLength[i] / (Points - 1);
                now[first] = head.TransformPoint(roots[i]);

                for (int n = first + 1; n < first + Points; n++)
                {
                    Vector3 velocity = (now[n] - before[n]) * swing;
                    before[n] = now[n];
                    now[n] += velocity + fall;
                }

                for (int pass = 0; pass < 4; pass++)
                for (int n = first + 1; n < first + Points; n++)
                {
                    // Keep the distance to the point before it, then stay out of the body.
                    Vector3 link = now[n] - now[n - 1];
                    Vector3 correction = link * (1f - gap / Mathf.Max(link.magnitude, 0.0001f));
                    if (n == first + 1) now[n] -= correction;
                    else
                    {
                        now[n] -= correction * 0.5f;
                        now[n - 1] += correction * 0.5f;
                    }
                    now[n] = PushOut(now[n], headCentre, headRadius);
                    now[n] = PushOut(now[n], NearestOnSegment(now[n], low, high), torsoRadius);
                }
            }
        }

        internal static Vector3 PushOut(Vector3 point, Vector3 centre, float radius)
        {
            Vector3 offset = point - centre;
            float distance = offset.magnitude;
            return distance >= radius || distance < 0.0001f ? point : centre + offset * (radius / distance);
        }

        internal static Vector3 NearestOnSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 line = b - a;
            return a + line * Mathf.Clamp01(Vector3.Dot(point - a, line) / line.sqrMagnitude);
        }

        // Each lock is a flattened tube that narrows to a point.
        void CreateMesh()
        {
            if (mesh != null) DestroyImmediate(mesh);
            mesh = new Mesh { name = "Hair locks", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();

            int ringSize = Sides + 1;
            int perLock = Points * ringSize;
            int[] tube = CharacterMeshes.GridTriangles(Sides, Points - 1);
            vertices = new Vector3[lockCount * perLock];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[lockCount * tube.Length];

            for (int i = 0; i < lockCount; i++)
            {
                for (int t = 0; t < tube.Length; t++) triangles[i * tube.Length + t] = tube[t] + i * perLock;

                // Each lock shows a different strip of the hair painted on the head texture.
                float strip = Mathf.Repeat(i * 0.618034f, 1f) * 0.22f;
                for (int p = 0; p < Points; p++)
                for (int s = 0; s < ringSize; s++)
                    uvs[i * perLock + p * ringSize + s] =
                        new Vector2(strip + 0.05f * s / Sides, Mathf.Lerp(0.70f, 0.12f, (float)p / (Points - 1)));
            }

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void UpdateMesh()
        {
            Vector3 headCentre = head.position;
            int v = 0;
            for (int i = 0; i < lockCount; i++)
            {
                int first = i * Points;
                Vector3 outward = (now[first] - headCentre).normalized;
                for (int p = 0; p < Points; p++)
                {
                    int n = first + p;
                    Vector3 along = (now[Mathf.Min(n + 1, first + Points - 1)] - now[Mathf.Max(n - 1, first)]).normalized;
                    Vector3 side = Vector3.Cross(along, outward).normalized;
                    outward = Vector3.Cross(side, along); // carried down the lock so it doesn't twist

                    float t = (float)p / (Points - 1);
                    float halfWidth = rootWidth * 0.5f * (dreads ? p == Points - 1 ? 0.45f : 0.9f + 0.3f * Mathf.Sin(i * 2.4f + p * 2.1f) : Mathf.Sqrt(Mathf.Max(0.02f, 1f - t * t)));
                    for (int s = 0; s <= Sides; s++)
                    {
                        float angle = s * 2f * Mathf.PI / Sides;
                        Vector3 offset = side * (Mathf.Cos(angle) * halfWidth) + outward * (Mathf.Sin(angle) * halfWidth * (dreads ? 0.9f : 0.45f));
                        vertices[v++] = transform.InverseTransformPoint(now[n] + offset);
                    }
                }
            }
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        }
    }
}
