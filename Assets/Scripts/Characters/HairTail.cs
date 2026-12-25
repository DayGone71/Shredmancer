using UnityEngine;

namespace Shredmancer.Characters
{
    // One long tail of hair that swings: a ponytail, or a strand at the temple. Rings can tie it
    // into bubbles, and something can hang from the tip. HairLocks does the same for loose hair.
    [ExecuteAlways] // so the hair also shows in the Scene view, outside Play mode
    [DefaultExecutionOrder(100)] // after the body has moved
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class HairTail : MonoBehaviour
    {
        public Transform head, torso;
        public Vector3 root;                   // where it grows, in the head's own space
        public Vector3 direction = Vector3.up; // which way it leaves the head
        public float length = 0.7f, width = 0.1f;
        public int ties;                       // 0 = loose
        public Transform[] tieRings;
        public Transform tip;
        [Range(0.9f, 1f)] public float swing = 0.988f; // higher = wilder

        const int Points = 14;
        const int RingsPerLink = 4;
        const int Rings = (Points - 1) * RingsPerLink + 1;
        const int Sides = 10;
        const float Step = 1f / 120f;

        Vector3[] now, before; // in the world
        Vector3[] vertices;
        Mesh mesh;
        float leftover;

        float Gap => length * transform.lossyScale.x / (Points - 1);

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
            now = new Vector3[Points];
            before = new Vector3[Points];
            for (int n = 0; n < Points; n++) now[n] = before[n] = head.TransformPoint(root) + head.rotation * direction.normalized * (Gap * n);
            for (int i = 0; i < 360; i++) Simulate(0.96f);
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
                Simulate(swing);
            }
            UpdateMesh();
        }

        void Simulate(float keep)
        {
            float half = width * 0.5f * transform.lossyScale.x;
            float headRadius = head.lossyScale.x * 0.5f + half * 0.8f;
            Vector3 fall = Vector3.down * (9.81f * Step * Step);
            Vector3 spine = torso.up * (torso.lossyScale.y - torso.lossyScale.x * 0.5f);
            Vector3 low = torso.position - spine, high = torso.position + spine;
            float torsoRadius = torso.lossyScale.x * 0.5f + half + 0.03f;

            // The first two points are stuck to the head, which gives the tail its direction.
            now[0] = head.TransformPoint(root);
            now[1] = now[0] + head.rotation * direction.normalized * Gap;
            for (int n = 2; n < Points; n++)
            {
                Vector3 velocity = (now[n] - before[n]) * keep;
                before[n] = now[n];
                now[n] += velocity + fall;
            }

            for (int pass = 0; pass < 6; pass++)
            for (int n = 2; n < Points; n++)
            {
                Vector3 link = now[n] - now[n - 1];
                Vector3 correction = link * (1f - Gap / Mathf.Max(link.magnitude, 0.0001f));
                if (n == 2) now[n] -= correction;
                else
                {
                    now[n] -= correction * 0.5f;
                    now[n - 1] += correction * 0.5f;
                }
                now[n] = HairLocks.PushOut(now[n], head.position, headRadius);
                now[n] = HairLocks.PushOut(now[n], HairLocks.NearestOnSegment(now[n], low, high), torsoRadius);
            }
        }

        void CreateMesh()
        {
            if (mesh != null) DestroyImmediate(mesh);
            mesh = new Mesh { name = "Hair tail", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            vertices = new Vector3[Rings * (Sides + 1)];
            var uvs = new Vector2[vertices.Length];
            for (int r = 0; r < Rings; r++)
            for (int s = 0; s <= Sides; s++)
                uvs[r * (Sides + 1) + s] = new Vector2(0.02f + 0.2f * s / Sides, Mathf.Lerp(0.68f, 0.32f, (float)r / (Rings - 1)));
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = CharacterMeshes.GridTriangles(Sides, Rings - 1);
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void UpdateMesh()
        {
            float scale = transform.lossyScale.x;
            Vector3 side = head.right;
            for (int r = 0; r < Rings; r++)
            {
                float t = (float)r / (Rings - 1);
                Vector3 along = Along(t);
                Vector3 outward = Vector3.Cross(side, along).normalized;
                side = Vector3.Cross(along, outward).normalized; // carried down the tail so it doesn't twist
                float half = HalfWidth(t) * scale;
                Vector3 centre = At(t);
                for (int s = 0; s <= Sides; s++)
                {
                    float angle = s * 2f * Mathf.PI / Sides;
                    vertices[r * (Sides + 1) + s] = transform.InverseTransformPoint(centre + (side * Mathf.Cos(angle) + outward * Mathf.Sin(angle)) * half);
                }
            }
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            for (int i = 0; i < ties; i++) Hang(tieRings[i], TieAt(i));
            if (tip != null) Hang(tip, 1f);
        }

        // Puts a ring or the tip on the tail, with its own Y pointing back up the hair.
        void Hang(Transform thing, float t)
        {
            thing.position = At(t);
            thing.rotation = Quaternion.FromToRotation(Vector3.up, -Along(t));
        }

        float TieAt(int i) => 0.06f + 0.94f * i / ties;

        float HalfWidth(float t)
        {
            if (ties == 0) return width * 0.5f * Mathf.Sqrt(Mathf.Max(0.01f, 1f - t * t));
            if (t < TieAt(0)) return 0.028f;
            float bubble = (t - TieAt(0)) / (0.94f / ties);
            float puff = Mathf.Abs(Mathf.Sin(bubble * Mathf.PI));
            return Mathf.Lerp(0.022f, width * 0.5f * Mathf.Lerp(1f, 0.6f, t), Mathf.Pow(puff, 0.7f));
        }

        // A smooth curve through the points.
        Vector3 At(float t)
        {
            float place = Mathf.Clamp01(t) * (Points - 1);
            int n = Mathf.Min((int)place, Points - 2);
            float f = place - n;
            Vector3 a = now[Mathf.Max(n - 1, 0)], b = now[n], c = now[n + 1], d = now[Mathf.Min(n + 2, Points - 1)];
            return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * (f * f) + (3f * b - a - 3f * c + d) * (f * f * f));
        }

        Vector3 Along(float t) => (At(Mathf.Min(1f, t + 0.02f)) - At(Mathf.Max(0f, t - 0.02f))).normalized;
    }
}
