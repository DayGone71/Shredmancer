using System.Collections.Generic;
using UnityEngine;

namespace Shredmancer.Characters
{
    // Hair that's long enough to move. Every lock is a chain of points: the first is stuck to the scalp, the rest
    // fall, swing and stay out of the body. It works like HairLocks, but follows a HairStyle.
    [DefaultExecutionOrder(100)] // after the body has moved
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class HairStrands : MonoBehaviour
    {
        public Transform head, hips, torso;
        public float shoulderWidth, bodyDepth; // of the body it lies on, in the hips' own metres
        [Range(0.9f, 1f)] public float swing = 0.988f; // higher = wilder

        struct Lock
        {
            public int place;          // in HairRoots, or -1 in a crowd
            public HairRoots.Mix near; // a crowd has fewer locks, each following the hair around it
            public bool scalp, forehead, shown; // the forehead and the crown: from there, hair can fall into the face
            public Vector3 root, away; // in the head's own space; "away" is where hold pushes the hair
            public float length, width, hold, phase;
            public bool curtain;       // long hair from the forehead parts instead of hanging over the face
            public float sideways;     // which way it parts
        }

        HairStyle style;
        Lock[] locks;
        int[] lockAt; // which lock grows from each place in HairRoots, -1 = none
        int points, sides, passes, detail;
        float step, headSize, weight;
        bool crowd;
        Vector3[] now, before; // every point of every lock, in the world
        Vector3[] vertices, normals;
        Mesh mesh;
        float leftover;
        Vector3 lastHead;
        Renderer body;

        // Starts over, for new lines, another type or another thickness. Returns false when no hair is long enough.
        public bool Grow(HairStyle newStyle, float newHeadSize, bool forCrowd)
        {
            style = newStyle;
            headSize = newHeadSize;
            crowd = forCrowd;
            weight = style.Type.weight;
            points = crowd ? 6 : 10;
            sides = crowd ? 4 : style.Type.swirl > 0f ? 5 : 6;
            passes = crowd ? 2 : 4;
            step = crowd ? 1f / 60f : 1f / 120f;
            detail = crowd || style.Type.swirl <= 0f ? 1 : style.type == HairType.Wavy ? 2 : 3;
            body = GetComponent<Renderer>();
            ChooseLocks();
            body.enabled = locks.Length > 0;
            if (locks.Length == 0) return false;
            CreateMesh();
            Restart();
            return true;
        }

        internal void Follow(HairStyle same) => style = same;

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        // One lock for every place where hair grows, or a few wide ones in a crowd. Thin hair has fewer.
        void ChooseLocks()
        {
            var found = new List<Lock>();
            lockAt = new int[HairRoots.Count];
            for (int i = 0; i < lockAt.Length; i++) lockAt[i] = -1;
            if (!crowd)
            {
                for (int i = 0; i < HairRoots.Count; i++)
                    if (style.Edge(i) > 0.35f) Try(HairRoots.Directions[i], i, HairRoots.OnScalp(i), HairRoots.OnLip(i), i, 1f);
            }
            else
            {
                const int places = 34, chins = 8;
                for (int i = 0; i < places; i++) Few(HairRoots.Spiral(i, places), true, false, i);
                for (int i = 0; i < 6; i++) Few(HairRoots.Directions[HairRoots.Scalp - 13 + i * 2], true, false, i); // for mohawks
                for (int i = 0; i < chins; i++) Few(HairRoots.Face(Mathf.Lerp(-58f, 58f, (i + 0.5f) / chins), i % 2 == 0 ? -46f : -62f), false, false, i);
                for (int side = -1; side <= 1; side += 2) Few(HairRoots.Face(side * 19f, -23f), false, true, 7);
            }
            locks = found.ToArray();

            void Few(Vector3 direction, bool scalp, bool lip, int i)
            {
                float edge = scalp ? HairLines.Scalp(style.line, direction) : HairLines.Beard(style.beardLine, direction, out _);
                if (edge > 0.35f) Try(direction, -1, scalp, lip, i, 1.55f);
            }

            void Try(Vector3 direction, int place, bool scalp, bool lip, int i, float wider)
            {
                float thick = style.ThicknessAt(scalp);
                if (thick < 0.05f || Mathf.Repeat(i * 0.618034f, 1f) > 0.25f + thick * 1.2f) return;
                var hair = new Lock
                {
                    place = place,
                    scalp = scalp,
                    forehead = scalp && direction.z > -0.1f,
                    root = direction * 0.485f,
                    away = (direction + new Vector3(0f, scalp ? 0.35f : -0.4f, scalp ? -0.1f : 0.1f)).normalized,
                    width = (scalp ? 0.080f : crowd ? 0.055f : 0.042f) * (0.55f + 0.55f * thick) * wider * headSize / 0.42f,
                    phase = i * 1.7f,
                    sideways = direction.x < 0.02f ? -1f : 1f,
                };
                if (place < 0) hair.near = HairRoots.Around(direction, scalp, lip);
                Measure(ref hair);
                if (lip) hair.away = new Vector3(Mathf.Sign(direction.x), 0.15f + hair.hold, 0.35f).normalized; // gel makes handlebars
                if (crowd && !hair.shown) return; // nobody is going to grow it
                if (place >= 0) lockAt[place] = found.Count;
                found.Add(hair);
            }
        }

        void Measure(ref Lock hair)
        {
            float length = hair.place >= 0 ? style.lengths[hair.place] : hair.near.Of(style.lengths);
            hair.length = length * style.Type.reach;
            hair.hold = style.Hold(hair.place >= 0 ? style.gel[hair.place] : hair.near.Of(style.gel));
            hair.shown = HairCap.NeedsStrands(style, hair.scalp, hair.length, hair.hold);
            hair.curtain = hair.forehead && !style.forward && hair.length > 0.13f;
        }

        // After growing, cutting or gelling. What's still there stays where it is.
        public void Refit()
        {
            for (int i = 0; i < locks.Length; i++)
            {
                Lock old = locks[i], hair = old;
                Measure(ref hair);
                locks[i] = hair;
                int first = i * points;
                if (hair.shown && !old.shown) Lay(i);
                else if (hair.shown && hair.length < old.length)
                {
                    // The points move up along the lock until the last one is where it was cut.
                    float share = hair.length / old.length;
                    for (int p = 1; p < points; p++)
                    {
                        float at = p * share;
                        int below = Mathf.Min((int)at, points - 2);
                        now[first + p] = Vector3.Lerp(now[first + below], now[first + below + 1], at - below);
                        before[first + p] = Vector3.Lerp(before[first + below], before[first + below + 1], at - below);
                    }
                }
            }
            UpdateMesh();
        }

        // The points of the lock from one place in HairRoots, from the root to the tip. False if there is none.
        public bool Path(int place, List<Vector3> path)
        {
            path.Clear();
            int i = lockAt[place];
            if (i < 0 || !locks[i].shown) return false;
            for (int p = 0; p < points; p++) path.Add(now[i * points + p]);
            return true;
        }

        public bool Has(int place) => lockAt[place] >= 0;
        public float WidthAt(int place) => lockAt[place] < 0 ? 0.03f : locks[lockAt[place]].width;

        // Grows the hair again and lets it hang still.
        public void Restart()
        {
            now = new Vector3[locks.Length * points];
            before = new Vector3[now.Length];
            for (int i = 0; i < locks.Length; i++) Lay(i);
            for (int i = 0; i < 90; i++) Simulate(0.94f);
            lastHead = head.position;
            leftover = 0f;
            UpdateMesh();
        }

        // Somebody was put down facing another way. The hair comes along without swinging.
        public void Turn(Quaternion turn)
        {
            if (locks.Length == 0) return;
            Vector3 middle = transform.position;
            for (int i = 0; i < now.Length; i++)
            {
                now[i] = middle + turn * (now[i] - middle);
                before[i] = middle + turn * (before[i] - middle);
            }
            UpdateMesh();
        }

        // Straight out of the head, and a bit down.
        void Lay(int i)
        {
            Quaternion turn = head.rotation;
            Vector3 root = head.TransformPoint(locks[i].root), away = turn * locks[i].away;
            Vector3 fall = (away * 0.4f + Vector3.down * 0.6f).normalized;
            if (locks[i].curtain) fall = (turn * new Vector3(locks[i].sideways, 0.1f, 0.2f)).normalized;
            Vector3 direction = Vector3.Lerp(fall, away, locks[i].hold);
            for (int p = 0; p < points; p++)
                now[i * points + p] = before[i * points + p] = root + direction * (locks[i].length * p / (points - 1));
        }

        void LateUpdate()
        {
            if (now == null || locks.Length == 0) return;
            if ((head.position - lastHead).sqrMagnitude > 1f) // put somewhere else
            {
                Restart();
                return;
            }
            lastHead = head.position;
            if (!body.isVisible) return;
            leftover += Mathf.Min(Time.deltaTime, 0.05f);
            if (leftover < step) return;
            while (leftover >= step)
            {
                leftover -= step;
                Simulate(swing);
            }
            UpdateMesh();
        }

        void Simulate(float keep)
        {
            Vector3 centre = head.position, scale = torso.lossyScale;
            Quaternion turn = head.rotation, back = Quaternion.Inverse(turn);
            float size = head.lossyScale.x, headRadius = size * 0.5f + 0.012f + style.Type.lift, grown = hips.lossyScale.x;
            Vector3 fall = Vector3.down * (9.81f * weight * step * step);
            Vector3 spine = torso.up * Mathf.Max(0.01f, scale.y - scale.x * 0.5f);
            Vector3 low = torso.position - spine, high = torso.position + spine;
            float torsoRadius = scale.x * 0.48f + 0.01f;
            Vector3 across = hips.rotation * Vector3.right * (shoulderWidth * grown), yoke = hips.TransformPoint(new Vector3(0f, 0.60f, 0f));
            Vector3 front = hips.TransformPoint(new Vector3(0f, 0.42f, 0f));
            float frontRadius = (0.17f + bodyDepth) * grown;

            float fastest = 12f * step, slowest = 0.12f * step; // metres in one step
            Vector3 parting = turn * new Vector3(26f * step * size, 0f, 0f);

            for (int i = 0; i < locks.Length; i++)
            {
                Lock hair = locks[i];
                if (!hair.shown) continue;
                int first = i * points, last = first + points;
                float gap = hair.length / (points - 1), stiff = Mathf.Min(0.35f, hair.hold * hair.hold * hair.hold * 1260f * step * step);
                float carry = keep * (1f - 0.12f * hair.hold); // hair that stands up doesn't wobble for long
                Vector3 root = centre + turn * (hair.root * size), away = turn * hair.away * gap;
                now[first] = root;

                // From the root to the tip, every point follows the one before it at exactly the right
                // distance. Nothing is ever pulled two ways at once, so nothing can shake itself loose.
                for (int n = first + 1; n < last; n++)
                {
                    Vector3 old = now[n], velocity = (old - before[n]) * carry;
                    float speed = velocity.magnitude;
                    if (speed > fastest) velocity *= fastest / speed;
                    else if (speed < slowest) velocity *= speed / slowest; // so it comes to rest

                    Vector3 point = old + velocity + fall;
                    if (stiff > 0.001f) point += (root + away * (n - first) - point) * stiff;
                    if (hair.curtain)
                    {
                        // Combed out of the face. Moving "old" along means it gains no speed from this, and slows down a little.
                        Vector3 local = back * (point - centre) / size;
                        float room = 0.42f - local.x * hair.sideways;
                        // It fades out towards the ears and the parting: a hard edge would make hair flip in and out of it.
                        float reach = Mathf.Clamp01(local.z / 0.25f) * Mathf.Clamp01((0.46f - local.y) / 0.15f);
                        if (reach > 0f && room > 0f)
                        {
                            Vector3 comb = parting * (hair.sideways * room * reach);
                            point += comb;
                            old = Vector3.Lerp(old + comb, point, 0.3f * reach);
                        }
                    }

                    Vector3 leader = now[n - 1], wanted = point, pushed = Vector3.zero;
                    for (int pass = 0; pass < passes; pass++)
                    {
                        point = Follow(leader, point, gap, away);
                        Vector3 free = Outside(point);
                        if ((free - point).sqrMagnitude < 1e-12f) break;
                        pushed = free - point;
                        point = free;
                    }
                    point = Follow(leader, point, gap, away);
                    now[n] = point;
                    if (pushed.sqrMagnitude > 0f)
                    {
                        // It slides along what it lies on and never bounces off.
                        Vector3 outward = pushed.normalized;
                        old += outward * Vector3.Dot(point - old, outward);
                    }
                    before[n] = old;
                    // The point before this one feels the pull, or the hair would swing as if it had no weight.
                    if (n > first + 1) before[n - 1] += (point - wanted) * 0.75f;
                }
            }

            Vector3 Outside(Vector3 point)
            {
                point = HairLocks.PushOut(point, centre, headRadius);
                point = HairLocks.PushOut(point, HairLocks.NearestOnSegment(point, low, high), torsoRadius);
                point = HairLocks.PushOut(point, HairLocks.NearestOnSegment(point, yoke - across, yoke + across), 0.10f * grown);
                return HairLocks.PushOut(point, front, frontRadius);
            }
        }

        static Vector3 Follow(Vector3 leader, Vector3 point, float gap, Vector3 otherwise)
        {
            Vector3 link = point - leader;
            float far = link.magnitude;
            return leader + (far > 0.0001f ? link * (gap / far) : otherwise);
        }

        int RingsPerLock => (points - 1) * detail + 1;

        // Each lock is a flattened tube that narrows to a point.
        void CreateMesh()
        {
            if (mesh == null) mesh = new Mesh { name = "Hair strands" };
            mesh.Clear();
            mesh.MarkDynamic();
            int ring = sides + 1, rings = RingsPerLock, perLock = rings * ring;
            int[] tube = CharacterMeshes.GridTriangles(sides, rings - 1);
            vertices = new Vector3[locks.Length * perLock];
            normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[locks.Length * tube.Length];
            for (int i = 0; i < locks.Length; i++)
            {
                for (int t = 0; t < tube.Length; t++) triangles[i * tube.Length + t] = tube[t] + i * perLock;
                float strip = Mathf.Repeat(i * 0.618034f, 1f); // each lock shows another strip of the picture
                for (int p = 0; p < rings; p++)
                for (int s = 0; s < ring; s++)
                    uvs[i * perLock + p * ring + s] = new Vector2(strip + 0.22f * s / sides, Mathf.Lerp(0.95f, 0.03f, (float)p / (rings - 1)));
            }
            mesh.indexFormat = vertices.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void UpdateMesh()
        {
            Vector3 origin = transform.position, headCentre = head.position;
            Quaternion back = Quaternion.Inverse(transform.rotation);
            float shrink = 1f / transform.lossyScale.x;
            HairType type = style.Type;
            int rings = RingsPerLock, v = 0;
            for (int i = 0; i < locks.Length; i++)
            {
                Lock hair = locks[i];
                int first = i * points;
                if (!hair.shown)
                {
                    // Folded up inside the head.
                    Vector3 nowhere = back * (headCentre - origin) * shrink;
                    for (int end = v + rings * (sides + 1); v < end; v++) vertices[v] = nowhere;
                    continue;
                }
                float spacing = hair.length / (rings - 1), swirl = Mathf.Min(type.swirl, hair.length * 0.12f) * (1f - 0.6f * hair.hold);
                float winding = 2f * Mathf.PI * spacing / Mathf.Max(type.turn, spacing * 3.2f); // or a crowd's few points would miss the curls
                Vector3 outward = (now[first] - headCentre).normalized, last = Point(first, rings - 1), before = now[first], here = now[first];
                for (int p = 0; p < rings; p++)
                {
                    Vector3 next = p == rings - 1 ? last : Point(first, p + 1);
                    Vector3 along = (next - before).normalized;
                    Vector3 side = Vector3.Cross(along, outward).normalized;
                    if (side.sqrMagnitude < 0.5f) side = Vector3.Cross(along, head.up).normalized; // it points straight out
                    if (side.sqrMagnitude < 0.5f) side = head.right;
                    outward = Vector3.Cross(side, along); // carried down the lock so it doesn't twist

                    float t = (float)p / (rings - 1);
                    float half = hair.width * 0.5f * Mathf.Sqrt(Mathf.Max(0.01f, 1f - t * t));
                    float thin = Mathf.Lerp(0.45f, 0.9f, hair.hold); // spikes are round, falling hair is flat
                    Vector3 centre = here;
                    if (swirl > 0f)
                    {
                        float angle = p * winding + hair.phase, size = swirl * Mathf.Min(1f, t * 3f);
                        centre += side * (Mathf.Sin(angle) * size) + outward * (Mathf.Cos(angle) * size * (1f - type.flat));
                        half *= Mathf.Lerp(1f, 0.72f, type.curl);
                    }
                    for (int s = 0; s <= sides; s++)
                    {
                        float angle = s * 2f * Mathf.PI / sides, cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                        vertices[v] = back * (centre + side * (cos * half) + outward * (sin * half * thin) - origin) * shrink;
                        normals[v++] = back * (side * (cos * thin) + outward * sin).normalized;
                    }
                    before = here;
                    here = next;
                }
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.RecalculateBounds();
        }

        // Curls need more rings than there are points to simulate, so the rings in between follow a smooth curve.
        Vector3 Point(int first, int ring)
        {
            int p = ring / detail, part = ring % detail;
            if (part == 0) return now[first + p];
            float t = (float)part / detail;
            Vector3 a = now[first + Mathf.Max(0, p - 1)], b = now[first + p], c = now[first + p + 1], d = now[first + Mathf.Min(points - 1, p + 2)];
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - 3f * c + d - a) * (t * t * t));
        }
    }
}
