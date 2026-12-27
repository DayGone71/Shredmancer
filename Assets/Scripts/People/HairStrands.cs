using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Shredmancer.Characters
{
    // All hair that isn't flat, from the first few millimetres on. Every place where hair grows has its own strand, with
    // its own length. Moving hundreds of them one by one would be slow, so there are fewer locks, which fall, swing and
    // stay out of the body. Each strand follows the closest lock. A lock is a chain of points, the first one stuck to the scalp.
    [DefaultExecutionOrder(100)] // after the body has moved
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class HairStrands : MonoBehaviour
    {
        public Transform head, hips, torso;
        public float shoulderWidth, bodyDepth; // of the body it lies on, in the hips' own metres
        const float Shortest = 0.006f; // metres. Below this, nothing is left to see

        struct Lock
        {
            public HairType type;
            public bool lip, forehead, shown; // the forehead and the crown: from there, hair can fall into the face
            public Vector3 root, away; // in the head's own space; "away" is where hold pushes the hair
            public float length, hold;
            public bool curtain;       // long hair from the forehead parts instead of hanging over the face
            public float sideways;     // which way it parts
            public bool swept;         // or it's combed straight back, so you can see the hair line
        }

        struct Strand
        {
            public int place;          // in HairRoots, or -1 in a crowd
            public HairRoots.Mix near; // a crowd has fewer strands, each as long as the hair around it
            public HairType type;
            public int guide, rings;   // the lock it follows
            public Vector3 root;       // from the middle of the head, 1 long
            public Quaternion turn;    // from the root of its lock to its own
            public float width, phase, length;
        }

        HairStyle style;
        Lock[] locks;
        Strand[] strands;
        int[] strandAt; // which strand grows from each place in HairRoots, -1 = none
        int points, passes, curved;
        float step, headSize;
        Vector3[] curves; // every lock as a smooth curve around the middle of the head, as if the head were upright
        const int Sides = 4;
        bool crowd;
        Vector3[] now, before; // every point of every lock, in the world
        Vector3[] vertices, normals;
        Mesh mesh;
        float leftover;
        bool waiting; // it was made, but hasn't fallen into place yet
        Vector3 lastHead;
        Renderer body;

        // Starts over, for new lines, another type or another thickness. Returns false when no hair is long enough.
        public bool Grow(HairStyle newStyle, float newHeadSize, bool forCrowd)
        {
            style = newStyle;
            headSize = newHeadSize;
            crowd = forCrowd;
            points = crowd ? 6 : 10;
            curved = crowd ? points : points * 2 - 1;
            passes = crowd ? 2 : 4;
            step = crowd ? 1f / 60f : 1f / 120f;
            body = GetComponent<Renderer>();
            ChooseLocks();
            body.enabled = locks.Length > 0;
            if (locks.Length == 0) return false;
            CreateMesh();
            if (crowd) waiting = true; // they'll be put somewhere else first, so don't comb them twice
            else Restart();
            return true;
        }

        internal void Follow(HairStyle same) => style = same;

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        // Which strands there are, and the locks they need. Thin hair has fewer.
        void ChooseLocks()
        {
            var found = new List<Strand>();
            strandAt = new int[HairRoots.Count];
            for (int i = 0; i < strandAt.Length; i++) strandAt[i] = -1;

            // Where locks could be: first the scalp, then the beard, then the lip.
            var spots = new List<Vector3>();
            int wide = crowd ? 34 : 150, crest = crowd ? 6 : 12, across = crowd ? 4 : 9, down = crowd ? 2 : 5, lips = crowd ? 2 : 6;
            for (int i = 0; i < wide; i++) spots.Add(HairRoots.Spiral(i, wide));
            for (int i = 0; i < crest; i++) spots.Add(HairRoots.Directions[HairRoots.Scalp - 24 + i * 24 / crest]); // for mohawks
            int scalpEnd = spots.Count;
            for (int i = 0; i < across * down; i++)
                spots.Add(HairRoots.Face(Mathf.Lerp(-74f, 74f, (i % across + 0.5f) / across), Mathf.Lerp(-12f, -70f, (i / across + 0.5f) / down)));
            int beardEnd = spots.Count;
            for (int i = 0; i < lips; i++) spots.Add(HairRoots.Face(Mathf.Lerp(-19f, 19f, i / (lips - 1f)), -23f));

            if (!crowd)
            {
                for (int i = 0; i < HairRoots.Count; i++)
                    Try(HairRoots.Directions[i], i, HairRoots.OnScalp(i), HairRoots.OnLip(i), i, HairRoots.OnScalp(i) ? 0.056f : 0.036f);
            }
            else
            {
                const int places = 120, chins = 27;
                for (int i = 0; i < places; i++) Try(HairRoots.Spiral(i, places), -1, true, false, i, 0.108f);
                for (int i = 0; i < 12; i++) Try(HairRoots.Directions[HairRoots.Scalp - 24 + i * 2], -1, true, false, i, 0.08f);
                for (int i = 0; i < chins; i++)
                    Try(HairRoots.Face(Mathf.Lerp(-74f, 74f, (i % 9 + i / 9 % 2 * 0.5f + 0.25f) / 9f), Mathf.Lerp(-14f, -66f, i / 9 / 2f)), -1, false, false, i, 0.07f);
                for (int i = 0; i < 4; i++) Try(HairRoots.Face(-18f + 12f * i, -23f), -1, false, true, i, 0.05f);
            }

            // A lock sits in the middle of the strands that follow it, so it keeps to the hair line too.
            var middles = new Vector3[spots.Count];
            foreach (Strand strand in found) middles[strand.guide] += strand.root;
            var number = new int[spots.Count];
            var needed = new List<Lock>();
            for (int i = 0; i < spots.Count; i++)
            {
                if (middles[i].sqrMagnitude < 0.0001f) continue;
                number[i] = needed.Count;
                bool scalp = i < scalpEnd;
                Vector3 direction = middles[i].normalized;
                HairType type = style.TypeOn(scalp);
                needed.Add(new Lock
                {
                    type = type,
                    forehead = scalp && (direction.z > -0.1f || direction.y > 0.93f), // from the very top it can fall either way
                    root = direction * 0.485f,
                    lip = i >= beardEnd,
                    away = (direction + new Vector3(0f, scalp ? 0.35f : -0.4f, scalp ? -0.1f : 0.1f) * (1f - 0.8f * type.fluff)).normalized,
                    sideways = direction.x < 0f ? -1f : 1f,
                });
            }
            locks = needed.ToArray();
            strands = found.ToArray();
            for (int i = 0; i < strands.Length; i++)
            {
                strands[i].guide = number[strands[i].guide];
                strands[i].turn = Quaternion.FromToRotation(locks[strands[i].guide].root, strands[i].root);
            }
            Measure();

            void Try(Vector3 from, int place, bool scalp, bool lip, int i, float width)
            {
                HairType type = style.TypeOn(scalp);
                if (type.solid) return;
                Vector3 direction = scalp ? HairLines.Settle(style.line, from) : from;
                float edge = scalp ? HairLines.Scalp(style.line, direction) : HairLines.Beard(style.beardLine, direction, out _);
                if (edge < 0.35f) return;
                float dense = style.Density(direction, scalp);
                if (dense < 0.02f || Mathf.Repeat(i * 0.754878f + 0.3f, 1f) > dense) return;
                var strand = new Strand
                {
                    place = place, type = type, root = direction, phase = i * 1.7f, width = width * headSize / 0.42f,
                    rings = crowd ? points : type.rings,
                };
                if (place < 0)
                {
                    strand.near = HairRoots.Around(from, scalp, lip);
                    if (strand.near.Of(style.lengths) * type.reach < Shortest) return; // nobody is going to grow it
                }
                float closest = 9f;
                for (int n = scalp ? 0 : lip ? beardEnd : scalpEnd, end = scalp ? scalpEnd : lip ? spots.Count : beardEnd; n < end; n++)
                {
                    float far = (spots[n] - direction).sqrMagnitude;
                    if (direction.z > 0f && spots[n].x * direction.x < 0f) far += 0.1f; // hair on both sides of a parting never mixes
                    if (far >= closest) continue;
                    closest = far;
                    strand.guide = n;
                }
                if (place >= 0) strandAt[place] = found.Count;
                found.Add(strand);
            }
        }

        // How long everything is now. A lock is as long as its longest strand.
        void Measure()
        {
            var gelled = new float[locks.Length];
            var all = new float[locks.Length];
            for (int i = 0; i < locks.Length; i++) locks[i].length = 0f;
            for (int i = 0; i < strands.Length; i++)
            {
                ref Strand strand = ref strands[i];
                strand.length = (strand.place >= 0 ? style.lengths[strand.place] : strand.near.Of(style.lengths)) * strand.type.reach;
                float gel = strand.place >= 0 ? style.gel[strand.place] : strand.near.Of(style.gel);
                gelled[strand.guide] += gel * (strand.length + 0.001f);
                all[strand.guide] += strand.length + 0.001f;
                locks[strand.guide].length = Mathf.Max(locks[strand.guide].length, strand.length);
            }
            for (int i = 0; i < locks.Length; i++)
            {
                ref Lock hair = ref locks[i];
                hair.hold = HairStyle.Hold(hair.type, gelled[i] / all[i], hair.length);
                hair.shown = hair.length > Shortest;
                // A moustache hangs down, and gel turns it into handlebars.
                if (hair.lip) hair.away = new Vector3(Mathf.Sign(hair.root.x), Mathf.Lerp(-1.6f, 0.7f, gelled[i] / all[i]), 0.5f).normalized;
                hair.swept = hair.forehead && style.back && !style.forward && hair.type.fluff <= 0f;
                hair.curtain = hair.forehead && !style.forward && !hair.swept && hair.length > 0.13f;
            }
        }

        // After growing, cutting or gelling. What's still there stays where it is.
        public void Refit()
        {
            if (locks.Length == 0 || waiting) return;
            var were = (Lock[])locks.Clone();
            Measure();
            for (int i = 0; i < locks.Length; i++)
            {
                Lock old = were[i], hair = locks[i];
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

        // The points of the strand from one place in HairRoots, from the root to the tip. False if there is none.
        public bool Path(int place, List<Vector3> path)
        {
            path.Clear();
            int i = strandAt[place];
            if (i < 0 || strands[i].length <= Shortest) return false;
            for (int p = 0; p < points; p++) path.Add(head.position + head.rotation * Along(strands[i], (float)p / (points - 1)));
            return true;
        }

        public bool Has(int place) => strandAt[place] >= 0;
        public float WidthAt(int place) => strandAt[place] < 0 ? 0.03f : strands[strandAt[place]].width;

        // Grows the hair again and lets it hang still.
        public void Restart()
        {
            waiting = false;
            if (locks.Length == 0) return;
            now = new Vector3[locks.Length * points];
            before = new Vector3[now.Length];
            for (int i = 0; i < locks.Length; i++) Lay(i);
            // No lock touches another one, so every processor core can take a few of them.
            Surroundings around = LookAround();
            Parallel.For(0, locks.Length, i =>
            {
                for (int n = 0; n < 90; n++) Move(i, around, 0.94f);
            });
            lastHead = head.position;
            leftover = 0f;
            UpdateMesh();
        }

        // Somebody was put down facing another way. The hair comes along without swinging.
        public void Turn(Quaternion turn)
        {
            if (locks.Length == 0 || waiting) return;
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
            float around = head.lossyScale.x * 0.5f + 0.012f;
            for (int p = 0; p < points; p++)
            {
                float far = locks[i].length * p / (points - 1);
                Vector3 point = root + direction * far;
                if (locks[i].swept && locks[i].hold < 0.5f)
                {
                    float along = Mathf.Min(far / around, SweepEnd);
                    point = head.position + turn * Swept(locks[i].root, along) * around + Vector3.down * (far - along * around);
                }
                else if (locks[i].curtain && locks[i].hold < 0.5f)
                {
                    // Around the head to its own side, so nothing starts out hanging over the nose.
                    Vector3 from = locks[i].root.normalized;
                    float along = far / around, start = Mathf.Atan2(from.y, from.x * locks[i].sideways), ring = Mathf.Sqrt(from.x * from.x + from.y * from.y);
                    float angle = Mathf.Max(start - along, Mathf.Min(start, -0.1f)), left = Mathf.Max(0f, along - (start - angle)) * around;
                    var side = new Vector3(Mathf.Cos(angle) * ring * locks[i].sideways, Mathf.Sin(angle) * ring, from.z);
                    point = head.position + turn * side * around + Vector3.down * left;
                }
                now[i * points + p] = before[i * points + p] = point;
            }
        }

        void LateUpdate()
        {
            if (locks == null || locks.Length == 0) return;
            if (waiting || (head.position - lastHead).sqrMagnitude > 1f) // put somewhere else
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
                Simulate(0f);
            }
            UpdateMesh();
        }

        // Where the head and the body are during one step.
        struct Surroundings
        {
            public Vector3 centre, low, high, across, yoke, front, parting;
            public Quaternion turn, back;
            public float size, headRadius, torsoRadius, frontRadius, grown, fastest, slowest;

            public readonly Vector3 Outside(Vector3 point, float around)
            {
                point = HairLocks.PushOut(point, centre, around);
                point = HairLocks.PushOut(point, HairLocks.NearestOnSegment(point, low, high), torsoRadius);
                point = HairLocks.PushOut(point, HairLocks.NearestOnSegment(point, yoke - across, yoke + across), 0.10f * grown);
                return HairLocks.PushOut(point, front, frontRadius);
            }
        }

        Surroundings LookAround()
        {
            Vector3 scale = torso.lossyScale, spine = torso.up * Mathf.Max(0.01f, scale.y - scale.x * 0.5f);
            float size = head.lossyScale.x, grown = hips.lossyScale.x;
            Quaternion turn = head.rotation;
            return new Surroundings
            {
                centre = head.position,
                turn = turn,
                back = Quaternion.Inverse(turn),
                size = size,
                grown = grown,
                headRadius = size * 0.5f + 0.012f,
                low = torso.position - spine,
                high = torso.position + spine,
                torsoRadius = scale.x * 0.48f + 0.01f,
                across = hips.rotation * Vector3.right * (shoulderWidth * grown),
                yoke = hips.TransformPoint(new Vector3(0f, 0.60f, 0f)),
                front = hips.TransformPoint(new Vector3(0f, 0.42f, 0f)),
                frontRadius = (0.17f + bodyDepth) * grown,
                fastest = 12f * step, // metres in one step
                slowest = 0.12f * step,
                parting = turn * new Vector3(26f * step * size, 0f, 0f),
            };
        }

        void Simulate(float keep)
        {
            Surroundings around = LookAround();
            for (int i = 0; i < locks.Length; i++) Move(i, around, keep);
        }

        // One step of one lock. This can run outside Unity's own thread, so it can't use any transforms.
        // keep = how much speed is left after a step, 0 = whatever suits the type.
        void Move(int i, in Surroundings around, float keep)
        {
            Lock hair = locks[i];
            if (!hair.shown) return;
            int first = i * points, last = first + points;
            float lift = hair.type.lift;
            Vector3 fall = Vector3.down * (9.81f * hair.type.weight * step * step);
            float gap = hair.length / (points - 1), stiff = Mathf.Min(0.35f, hair.hold * hair.hold * hair.hold * 1260f * step * step);
            float carry = (keep > 0f ? keep : hair.type.swing) * (1f - 0.12f * hair.hold); // hair that stands up doesn't wobble for long
            Vector3 root = around.centre + around.turn * (hair.root * around.size), away = around.turn * hair.away * gap;
            now[first] = root;
            float sweep = hair.swept ? 260f * step * step * (1f - hair.hold) : 0f;
            float reached; // it only gets off the head a bit further along, or it would keep pulling on its root

            // From the root to the tip, every point follows the one before it at exactly the right
            // distance. Nothing is ever pulled two ways at once, so nothing can shake itself loose.
            for (int n = first + 1; n < last; n++)
            {
                reached = around.headRadius + Mathf.Min(lift, (n - first) * gap * 0.35f);
                Vector3 old = now[n], velocity = (old - before[n]) * carry;
                float speed = velocity.magnitude;
                if (speed > around.fastest) velocity *= around.fastest / speed;
                else if (speed < around.slowest) velocity *= speed / around.slowest; // so it comes to rest

                Vector3 point = old + velocity + fall;
                if (stiff > 0.001f) point += (root + away * (n - first) - point) * stiff;
                if (sweep > 0f)
                {
                    // Over the top of the head towards the back, as far as the crown. From there on it just falls.
                    float along = (n - first) * gap / around.headRadius;
                    float strength = sweep * Mathf.Clamp01((SweepEnd - along) * 2f);
                    if (strength > 0f) point += (around.centre + around.turn * Swept(hair.root, along) * (around.headRadius + lift * 0.5f) - point) * strength;
                }
                if (hair.curtain)
                {
                    // Combed out of the face. Moving "old" along means it gains no speed from this, and slows down a little.
                    Vector3 local = around.back * (point - around.centre) / around.size;
                    float room = 0.42f - local.x * hair.sideways;
                    // It fades out towards the ears and the parting: a hard edge would make hair flip in and out of it.
                    float reach = Mathf.Clamp01(local.z / 0.25f) * Mathf.Clamp01((0.46f - local.y) / 0.15f);
                    if (reach > 0f && room > 0f)
                    {
                        Vector3 comb = around.parting * (hair.sideways * room * reach);
                        point += comb;
                        old = Vector3.Lerp(old + comb, point, 0.3f * reach);
                    }
                }

                Vector3 leader = now[n - 1], wanted = point, pushed = Vector3.zero;
                for (int pass = 0; pass < passes; pass++)
                {
                    point = Follow(leader, point, gap, away);
                    Vector3 free = around.Outside(point, reached);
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

        const float SweepEnd = 1.7f; // in head radii along the head

        // Where combed back hair passes, this far along the head from its root.
        static Vector3 Swept(Vector3 root, float along)
        {
            float cos = Mathf.Cos(along), sin = Mathf.Sin(along);
            return new Vector3(root.x, root.y * cos + root.z * sin, root.z * cos - root.y * sin).normalized;
        }

        static Vector3 Follow(Vector3 leader, Vector3 point, float gap, Vector3 otherwise)
        {
            Vector3 link = point - leader;
            float far = link.magnitude;
            return leader + (far > 0.0001f ? link * (gap / far) : otherwise);
        }

        // Where a strand is, 0 at the root and 1 at the tip, from the middle of the head as if the head were upright.
        Vector3 Along(in Strand strand, float t)
        {
            ref Lock hair = ref locks[strand.guide];
            float at = t * (curved - 1) * Mathf.Min(1f, strand.length / hair.length);
            int start = strand.guide * curved, below = Mathf.Min((int)at, curved - 2);
            Vector3 a = curves[start + below], b = curves[start + below + 1];
            float part = at - below;
            var along = new Vector3(a.x + (b.x - a.x) * part, a.y + (b.y - a.y) * part, a.z + (b.z - a.z) * part);
            // On the head, and when it stands up, it keeps its own place around the head. Where it hangs free,
            // it keeps its distance to the lock, and the ends come together a bit.
            float around = Mathf.Max(hair.hold, 1f - Mathf.Clamp01((along.magnitude / (headSize * 0.5f) - 1.15f) / 0.6f));
            if (around >= 1f) return strand.turn * along;
            Vector3 beside = along + (strand.root * 0.485f - hair.root) * (headSize * (1f - 0.5f * t * Mathf.Clamp01(strand.length * 4f)));
            return around <= 0f ? beside : Vector3.Lerp(beside, strand.turn * along, around);
        }

        // Each strand is a flattened tube that narrows to a point.
        void CreateMesh()
        {
            if (mesh == null) mesh = new Mesh { name = "Hair strands" };
            mesh.Clear();
            mesh.MarkDynamic();
            int count = 0;
            foreach (Strand strand in strands) count += strand.rings * (Sides + 1);
            vertices = new Vector3[count];
            normals = new Vector3[count];
            curves = new Vector3[locks.Length * curved];
            var uvs = new Vector2[count];
            var triangles = new List<int>();
            int v = 0;
            for (int i = 0; i < strands.Length; i++)
            {
                int rings = strands[i].rings;
                foreach (int corner in CharacterMeshes.GridTriangles(Sides, rings - 1)) triangles.Add(corner + v);
                float strip = Mathf.Repeat(i * 0.618034f, 1f); // each strand shows another strip of the picture
                for (int p = 0; p < rings; p++)
                for (int s = 0; s <= Sides; s++)
                    uvs[v++] = new Vector2(strip + 0.16f * s / Sides, Mathf.Lerp(0.95f, 0.03f, (float)p / (rings - 1)));
            }
            mesh.indexFormat = count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles.ToArray();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        static readonly float[] Cos = { 1f, 0f, -1f, 0f, 1f }, Sin = { 0f, 1f, 0f, -1f, 0f };

        void UpdateMesh()
        {
            Vector3 middle = head.position;
            Quaternion upright = Quaternion.Inverse(head.rotation), turn = Quaternion.Inverse(transform.rotation) * head.rotation;
            float shrink = 1f / transform.lossyScale.x;
            Vector3 origin = Quaternion.Inverse(transform.rotation) * (middle - transform.position) * shrink;
            for (int i = 0; i < locks.Length; i++)
                if (locks[i].shown)
                    for (int p = 0; p < curved; p++) curves[i * curved + p] = upright * (Point(i * points, p) - middle);

            float tuft = crowd ? 0.21f : 0.112f; // half the angle between two strands, and a bit, so no scalp shows between them
            int v = 0;
            // Turned the way the mesh is.
            Vector3 right = turn * Vector3.right, up = turn * Vector3.up, ahead = turn * Vector3.forward;
            for (int i = 0; i < strands.Length; i++)
            {
                ref Strand strand = ref strands[i];
                int rings = strand.rings;
                if (strand.length <= Shortest)
                {
                    // Folded up inside the head.
                    for (int end = v + rings * (Sides + 1); v < end; v++) vertices[v] = origin;
                    continue;
                }
                HairType type = strand.type;
                float hold = locks[strand.guide].hold, length = strand.length;
                float spacing = length / (rings - 1), swirl = Mathf.Min(type.swirl, length * 0.12f) * (1f - 0.6f * hold);
                float winding = 2f * Mathf.PI * spacing / Mathf.Max(type.turn, spacing * 3.2f); // or a crowd's few rings would miss the curls
                float widest = Mathf.Min(strand.width, length * 1.5f + 0.012f) * 0.5f;
                float thin = Mathf.Lerp(0.45f, 0.9f, hold); // spikes are round, falling hair is flat
                Vector3 outward = strand.root + new Vector3(0f, 0.8f, 0f), here = Along(strand, 0f), before = here;
                // It starts a bit behind its root, under the hair next to it, or the skin would show where hair falls to both sides.
                Vector3 tuck = (Along(strand, 1f / (rings - 1)) - here).normalized * (Mathf.Min(0.022f, length * 0.2f) * (1f - hold));
                for (int p = 0; p < rings; p++)
                {
                    Vector3 next = p == rings - 1 ? here : Along(strand, Spread(type, (p + 1f) / (rings - 1)));
                    Vector3 along = (next - before).normalized;
                    Vector3 side = Vector3.Cross(along, outward).normalized;
                    if (side.sqrMagnitude < 0.5f) side = Vector3.Cross(along, Vector3.up).normalized; // it points straight out
                    if (side.sqrMagnitude < 0.5f) side = Vector3.right;
                    outward = Vector3.Cross(side, along); // carried down the strand so it doesn't twist

                    float t = Spread(type, (float)p / (rings - 1)), half = widest * Mathf.Sqrt(Mathf.Max(0.01f, 1f - t * t));
                    Vector3 centre = p == 0 ? here - tuck : here;
                    if (swirl > 0f)
                    {
                        float angle = p * winding + strand.phase, size = swirl * Mathf.Min(1f, t * 3f);
                        centre += side * (Mathf.Sin(angle) * size) + outward * (Mathf.Cos(angle) * size * (1f - type.flat));
                        half *= 0.8f;
                    }
                    float lump = 0f;
                    if (type.fluff > 0f)
                    {
                        // A tuft: together they fill the space around the head, however long they are.
                        float room = tuft * centre.magnitude, end = Mathf.Max(0f, t - 0.72f) / 0.28f;
                        half = Mathf.Min(room, length * 0.7f + 0.01f) * Mathf.Sqrt(Mathf.Max(0f, 1f - end * end));
                        thin = 1f;
                        lump = 0.16f;
                    }
                    Vector3 drawn = origin + Turned(centre) * shrink, across = Turned(side), over = Turned(outward);
                    // Flat across, round over the top. The last corner is the first one again.
                    float wide = half * shrink;
                    if (type.fluff > 0f)
                    {
                        // An afro catches the light as one ball, not as a bunch of separate tufts.
                        Vector3 ball = Turned(centre).normalized * (1.5f * type.fluff);
                        for (int s = 0; s <= Sides; s++)
                        {
                            Vector3 normal = across * Cos[s] + over * Sin[s];
                            vertices[v] = drawn + normal * (wide * (1f + lump * Mathf.Sin(p * 2.3f + s % Sides * 2.5f + strand.phase)));
                            normals[v++] = (normal + ball).normalized;
                        }
                    }
                    else
                    {
                        Vector3 reach = across * wide, rise = over * (wide * thin);
                        vertices[v] = vertices[v + 4] = drawn + reach;
                        vertices[v + 1] = drawn + rise;
                        vertices[v + 2] = drawn - reach;
                        vertices[v + 3] = drawn - rise;
                        normals[v] = normals[v + 4] = across;
                        normals[v + 1] = over;
                        normals[v + 2] = -across;
                        normals[v + 3] = -over;
                        v += Sides + 1;
                    }
                    before = here;
                    here = next;
                }
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.RecalculateBounds();

            Vector3 Turned(Vector3 a) => new Vector3(
                right.x * a.x + up.x * a.y + ahead.x * a.z, right.y * a.x + up.y * a.y + ahead.y * a.z, right.z * a.x + up.z * a.y + ahead.z * a.z);
        }

        // Tufts need most of their rings at the end, to be round.
        static float Spread(HairType type, float t) => type.fluff > 0f ? 1f - (1f - t) * (1f - t) : t;

        // The curve of a lock through its points. In the creator it also has a place halfway between every two.
        Vector3 Point(int first, int at)
        {
            if (curved == points) return now[first + at];
            int p = at / 2;
            if (at % 2 == 0) return now[first + p];
            Vector3 a = now[first + Mathf.Max(0, p - 1)], b = now[first + p], c = now[first + p + 1], d = now[first + Mathf.Min(points - 1, p + 2)];
            return (b + c) * 0.5625f - (a + d) * 0.0625f;
        }
    }
}
