using System.Collections.Generic;
using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Pit
{
    // The floppy body. It's nine points: two hips, two shoulders, a head, two hands and two feet.
    // Standing up, muscles pull every point towards a pose, but loosely, so a shove whips through the
    // body. With no muscles the points just fall, and that's the ragdoll.
    // Elbows and knees are worked out when it's drawn.
    public class PitFigure
    {
        public enum Arms { Hang, Guard, WindUp, Push, Horns, Flail, Reach, Block, Crossed, Counter, CounterDrink, Drink, Smoke, Talk, Lift, Climb, Surf, Check, Brace }
        public enum Stance { Stand, Wall, Counter }

        // What the body should be doing. The mosher fills this in.
        public float yaw;              // degrees
        public Arms arms;
        public Vector3 reachFor;       // for Arms.Reach, in the world
        public float nod;              // 0..1, head down
        public CrowdMotion motion;     // what the music does to them
        public float jump;             // metres off the floor
        public float crouch;           // 0..1
        public Stance stance;          // what they lean on when they stand still
        public bool footUp;            // on the wall behind them
        public float counterHeight = 1.06f; // metres
        public float liftTo;           // for Arms.Lift and Arms.Climb: metres above their own feet
        public float carried;          // 0, or how high the hips are when it isn't the legs that hold them up
        public float lay;              // 0 = upright, 1 = flat on their back in the air
        public float roll;             // degrees, while they lie there
        public float slump;            // 0..1, the head hangs
        public float shoulder;         // -1 = the left one goes first, 1 = the right one. For Arms.Check and Arms.Brace
        public float gesture;          // 0..1, the right hand: a drag, a sip, or making a point
        public float muscles = 1f;     // 0 = ragdoll
        public float muscleGoal = 1f, muscleSpeed = 1f;
        public Vector3 pulledTowards;  // a helper's hand
        public bool pulled;

        const int HipL = 0, HipR = 1, ShoulderL = 2, ShoulderR = 3, Head = 4, HandL = 5, HandR = 6, FootL = 7, FootR = 8, Count = 9;
        const float ShoulderHeight = 0.60f; // above the hips, like in WindmillBody
        const float ArmLength = (WindmillBody.UpperArm + WindmillBody.Forearm) * 0.98f;

        readonly WindmillBody body;
        readonly Transform root, pelvis;
        readonly float size, hipHeight, headHeight, legLength;
        readonly Vector3[] now = new Vector3[Count], speed = new Vector3[Count], before = new Vector3[Count], goal = new Vector3[Count];
        readonly float[] thickness = new float[Count];
        readonly List<(int a, int b, float shortest, float longest)> links = new List<(int, int, float, float)>();
        float stepPhase, floorHeight, goalHips = 0.9f;
        public static readonly Rect Everywhere = new Rect(-1000f, -1000f, 2000f, 2000f);
        public bool standsStill; // small nudges move them without picking up their feet

        public float StandingHips => goalHips * size; // above the floor
        public Vector3 Hips => (now[HipL] + now[HipR]) * 0.5f;
        public Vector3 Chest => (now[ShoulderL] + now[ShoulderR]) * 0.5f;
        public Vector3 RightHand => now[HandR];
        public Vector3 HeadPoint => now[Head];
        public Vector3 Drift => (speed[HipL] + speed[HipR]) * 0.5f;

        public PitFigure(WindmillBody body)
        {
            this.body = body;
            root = body.transform;
            size = root.localScale.y;
            hipHeight = 0.88f + body.rise;
            legLength = body.legBone * 2f * 0.99f;
            const float headRadius = 0.21f;
            headHeight = 0.76f + headRadius / size;

            // Some parts hang on the root: belt, pelvis, skirt. They have to come along when the body falls over.
            pelvis = new GameObject("Pelvis joint").transform;
            pelvis.SetParent(root, false);
            pelvis.localPosition = new Vector3(0f, hipHeight, 0f);
            var limbs = new HashSet<Transform> { pelvis, body.hips };
            foreach (WindmillBody.Limb[] pair in new[] { body.arms, body.legs })
                foreach (WindmillBody.Limb limb in pair)
                {
                    limbs.Add(limb.upper);
                    limbs.Add(limb.lower);
                    limbs.Add(limb.end);
                }
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform part = root.GetChild(i);
                if (!limbs.Contains(part) && part.GetComponent<HairLocks>() == null) part.SetParent(pelvis, true);
            }

            thickness[HipL] = thickness[HipR] = 0.13f * size * body.torsoWidth;
            thickness[ShoulderL] = thickness[ShoulderR] = 0.13f * size * body.torsoWidth;
            thickness[Head] = headRadius;
            thickness[HandL] = thickness[HandR] = 0.06f * size;
            thickness[FootL] = thickness[FootR] = 0.10f * size;

            Vector3 floor = root.position;
            floorHeight = floor.y;
            yaw = root.eulerAngles.y;
            SetGoals(floor, Vector3.zero);
            for (int i = 0; i < Count; i++) now[i] = goal[i];
            Link(HipL, HipR);
            Link(ShoulderL, ShoulderR);
            Link(HipL, ShoulderL);
            Link(HipR, ShoulderR);
            Link(HipL, ShoulderR);
            Link(HipR, ShoulderL);
            Link(ShoulderL, Head);
            Link(ShoulderR, Head);
            float neckLimit = Vector3.Distance(now[HipL], now[Head]);
            links.Add((HipL, Head, neckLimit * 0.86f, neckLimit * 1.02f));
            links.Add((HipR, Head, neckLimit * 0.86f, neckLimit * 1.02f));
            for (int side = 0; side < 2; side++)
            {
                links.Add((ShoulderL + side, HandL + side, 0.15f * size, ArmLength * size));
                links.Add((HipL + side, FootL + side, 0.35f * size, legLength * size));
            }
            Draw();
        }

        // Makes the body cheap to draw. Its parts can't be copied for the StillCrowd after this.
        public void Merge() => PartMerger.Merge(root, body.hips);

        // Everything that moves by itself: the torso, the neck, then upper, lower and end of both arms and both legs.
        public Transform[] Joints
        {
            get
            {
                var joints = new List<Transform> { body.hips, body.neck };
                foreach (WindmillBody.Limb[] pair in new[] { body.arms, body.legs })
                    foreach (WindmillBody.Limb limb in pair)
                        joints.AddRange(new[] { limb.upper, limb.lower, limb.end });
                return joints.ToArray();
            }
        }

        // Straight into a pose, without getting there first.
        public void Stand(Arms pose, Vector3 floor, float facing, float headDown)
        {
            arms = pose;
            yaw = facing;
            nod = headDown;
            jump = crouch = 0f;
            muscles = muscleGoal = 1f;
            pulled = false;
            floorHeight = floor.y;
            SetGoals(floor, Vector3.zero);
            for (int i = 0; i < Count; i++)
            {
                now[i] = goal[i];
                speed[i] = Vector3.zero;
            }
            // Let the muscles find their balance now, or the knees give a little a moment later.
            for (int i = 0; i < 40; i++) Step(0.02f, floor, Vector3.zero, Everywhere);
            for (int i = 0; i < Count; i++) speed[i] = Vector3.zero;
            Draw();
        }

        void Link(int a, int b)
        {
            float length = Vector3.Distance(now[a], now[b]);
            links.Add((a, b, length, length));
        }

        // Hits the upper body. The feet and the head find out later, which is what makes it whip.
        public void Hit(Vector3 change)
        {
            for (int i = HipL; i <= ShoulderR; i++) speed[i] += change * (i >= ShoulderL ? 1.3f : 0.8f);
        }

        // Feet go one way, head goes the other.
        public void Topple(Vector3 push)
        {
            Vector3 direction = push.sqrMagnitude > 0.01f ? push.normalized : Quaternion.Euler(0f, yaw, 0f) * Vector3.back;
            for (int i = 0; i < Count; i++)
            {
                float up = Mathf.Clamp01((now[i].y - goal[FootL].y) / (1.5f * size));
                speed[i] += direction * Mathf.Lerp(-1.6f, 1.8f, up) + Vector3.up * Mathf.Lerp(2.2f, 0.6f, up);
            }
        }

        // Which way to face when getting up: where the feet point if you're on your back, where the head points if you're not.
        public float YawToGetUp()
        {
            Vector3 spine = Chest - Hips;
            Vector3 forward = Vector3.Cross(now[ShoulderR] - now[ShoulderL], spine);
            Vector3 flat = MoshPit.Flat(forward.y > 0f ? -spine : spine);
            return flat.sqrMagnitude < 0.001f ? yaw : Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
        }

        public void Step(float dt, Vector3 floor, Vector3 velocity, Rect area)
        {
            floorHeight = floor.y;
            muscles = Mathf.MoveTowards(muscles, muscleGoal, muscleSpeed * dt);
            SetGoals(floor, velocity);
            Walk(dt, velocity);

            for (int i = 0; i < Count; i++)
            {
                before[i] = now[i];
                bool foot = i >= FootL, loose = i == Head || i == HandL || i == HandR;
                float pull = foot ? 26f : i == Head ? 15f : i <= HipR ? 17f : 14f; // how quickly the muscles react
                float damping = foot ? 0.9f : loose ? 0.38f : 0.5f;                // under 1 = wobbles
                pull *= Mathf.Sqrt(muscles);

                Vector3 acceleration = Vector3.down * (9.81f * (1f - muscles));
                acceleration += (goal[i] - now[i]) * (pull * pull) + (velocity - speed[i]) * (2f * damping * pull);
                if (pulled && i == HandR) acceleration += (pulledTowards - now[i]) * 150f - speed[i] * 12f;
                speed[i] += acceleration * dt;
                if (speed[i].sqrMagnitude > 144f) speed[i] = speed[i].normalized * 12f;
                now[i] += speed[i] * dt;
            }

            for (int pass = 0; pass < 6; pass++)
            {
                foreach ((int a, int b, float shortest, float longest) in links) Hold(a, b, shortest, longest);
                for (int i = 0; i < Count; i++) KeepInside(i, area);
            }

            float rub = Mathf.Exp(-9f * dt), air = Mathf.Exp(-0.4f * dt);
            for (int i = 0; i < Count; i++)
            {
                speed[i] = (now[i] - before[i]) / dt * air;
                if (now[i].y > floor.y + thickness[i] + 0.01f || muscles > 0.5f) continue;
                speed[i] = new Vector3(speed[i].x * rub, speed[i].y, speed[i].z * rub); // lying on the floor
            }
        }

        // Pulls two points back to the right distance.
        void Hold(int a, int b, float shortest, float longest)
        {
            Vector3 line = now[b] - now[a];
            float distance = Mathf.Max(line.magnitude, 0.0001f);
            float wrong = distance - Mathf.Clamp(distance, shortest, longest);
            if (wrong == 0f) return;
            // Hands and feet are light, so they do most of the giving way.
            float share = b >= HandL ? 0.2f : b == Head ? 0.3f : 0.5f;
            Vector3 fix = line * (wrong / distance);
            now[a] += fix * share;
            now[b] -= fix * (1f - share);
        }

        void KeepInside(int i, Rect area)
        {
            Vector3 p = now[i];
            float thick = thickness[i];
            p.y = Mathf.Max(p.y, floorHeight + thick);
            p.x = Mathf.Clamp(p.x, area.xMin - 0.2f + thick, area.xMax + 0.2f - thick);
            p.z = Mathf.Clamp(p.z, area.yMin - 0.2f + thick, area.yMax + 0.2f - thick);
            now[i] = p;
        }

        // ---- the pose

        void Walk(float dt, Vector3 velocity)
        {
            float pace = velocity.magnitude;
            stepPhase = Mathf.Repeat(stepPhase + Mathf.PI * pace / Stride(pace) * dt / size, 2f * Mathf.PI);
        }

        float Apart(float swing) => Mathf.Lerp(0.25f, 0.20f, swing) + 0.04f * (body.torsoWidth - 1f);

        static float Stride(float pace) => Mathf.Min(0.25f + 0.17f * pace, 0.75f);

        void SetGoals(Vector3 floor, Vector3 velocity)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 moving = Quaternion.Inverse(turn) * velocity; // seen from the body
            float pace = moving.magnitude;
            float settled = stance == Stance.Stand ? 0f : Mathf.Clamp01(1f - pace * 3f);
            float wall = stance == Stance.Wall ? settled : 0f, counter = stance == Stance.Counter ? settled : 0f;
            Vector3 lean = Vector3.ClampMagnitude(moving * 0.07f, 0.35f) + Vector3.forward * (0.06f + 0.18f * nod + 0.25f * crouch - 0.24f * wall + 0.34f * counter);
            lean += new Vector3(-Mathf.Tan(motion.lean * Mathf.Deg2Rad), 0f, Mathf.Tan(motion.bend * Mathf.Deg2Rad));
            float back = -0.13f * wall - 0.10f * counter; // of the hips
            float feet = 0.13f * wall - 0.12f * counter;
            float hips = Mathf.Lerp(hipHeight + 0.08f - 0.05f * Mathf.Min(pace, 2f), 0.42f, crouch) + jump;
            if (standsStill)
            {
                // Low enough for both feet to be flat on the floor, with the knees almost straight.
                float across = Apart(0f) - body.hipWidth, along = feet - back, leg = legLength * 0.999f;
                hips = Mathf.Min(hips, 0.12f + body.heel + jump + Mathf.Sqrt(Mathf.Max(0f, leg * leg - across * across - along * along)));
            }
            if (carried <= 0f && jump <= 0f && crouch <= 0f) goalHips = hips;
            if (carried > 0f) hips = (carried - floor.y) / size;
            float twist = Mathf.Sin(stepPhase) * Mathf.Min(pace * 0.03f, 0.1f);
            bool first = arms == Arms.Check || arms == Arms.Brace;
            if (first)
            {
                twist = shoulder * 0.17f;
                lean += new Vector3(shoulder * 0.12f, 0f, 0.12f);
            }

            float wide = body.shoulderWidth;
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                goal[HipL + side] = new Vector3(s * body.hipWidth - 0.045f * motion.weight, hips, back);
                goal[ShoulderL + side] = new Vector3(s * wide, hips + ShoulderHeight, back + s * twist) + lean * ShoulderHeight;
                if (first) goal[ShoulderL + side].y -= 0.05f * Mathf.Max(0f, s * shoulder); // it drops
                goal[HandL + side] = HandGoal(side, s, hips, wide, lean, twist) + Vector3.forward * (arms == Arms.Counter || arms == Arms.CounterDrink ? 0f : back);

                // Feet swing past each other, and lift on the way forward.
                float phase = stepPhase + side * Mathf.PI;
                float swing = Mathf.Clamp01(standsStill ? (pace - 0.5f) * 2f : pace * 2f);
                Vector3 stride = pace > 0.01f ? moving / pace * (Mathf.Cos(phase) * Stride(pace) * 0.5f * swing) : Vector3.zero;
                float lift = Mathf.Max(0f, -Mathf.Sin(phase)) * 0.2f * swing;
                float apart = Apart(swing);
                goal[FootL + side] = new Vector3(s * apart, 0.12f + body.heel + lift + jump * 1.1f + (carried > 0f ? hips - goalHips : 0f), feet) + stride;
                if (footUp && side == 1) goal[FootR] = Vector3.Lerp(goal[FootR], new Vector3(s * body.hipWidth, 0.44f, -0.22f), wall);
            }
            goal[Head] = new Vector3(0f, hips + headHeight - 0.05f * nod - 0.13f * slump, back + 0.16f * nod + 0.24f * slump + 0.12f * wall) + lean * headHeight;
            Vector3 neck = Vector3.up * (headHeight - ShoulderHeight);
            goal[Head] += Quaternion.Euler(motion.pitch, 0f, motion.roll) * neck - neck;

            if (lay > 0f) LieBack(new Vector3(0f, hips, back));
            for (int i = 0; i < Count; i++) goal[i] = floor + turn * (goal[i] * size);
            if (arms == Arms.Reach) goal[HandR] = reachFor;
        }

        // Turns the whole pose over on its back, around the hips. The feet go forward, and kick a bit.
        void LieBack(Vector3 hips)
        {
            Quaternion over = Quaternion.Euler(-84f * lay, 0f, 0f) * Quaternion.Euler(0f, roll, 0f);
            for (int i = 0; i < Count; i++)
            {
                Vector3 part = goal[i] - hips;
                if (i >= FootL) part.z += lay * (0.12f + 0.16f * Mathf.Sin(Time.time * 5f + (i - FootL) * 2.4f));
                goal[i] = hips + over * part;
            }
        }

        Vector3 HandGoal(int side, float s, float hips, float wide, Vector3 lean, float twist)
        {
            float shoulder = hips + ShoulderHeight;
            Vector3 hand;
            switch (arms)
            {
                case Arms.Guard:
                    hand = new Vector3(s * (wide + 0.02f), shoulder - 0.12f, 0.34f - s * twist * 1.5f);
                    break;
                case Arms.WindUp:
                    hand = new Vector3(s * (wide * 0.8f), shoulder - 0.12f, 0.17f);
                    break;
                case Arms.Push:
                    hand = new Vector3(s * 0.15f, shoulder - 0.04f, 0.66f);
                    break;
                case Arms.Horns when side == 1:
                    hand = new Vector3(wide + 0.06f, shoulder + 0.56f - 0.14f * nod, 0.16f);
                    break;
                case Arms.Lift: // flat hands, straight up
                    hand = new Vector3(s * (wide * 0.9f), Mathf.Min(liftTo / size - 0.05f, shoulder + 0.62f), 0.12f) - lean * 0.5f;
                    break;
                case Arms.Climb:
                    hand = new Vector3(s * 0.26f, liftTo / size, 0.42f) - lean * 0.5f;
                    break;
                case Arms.Surf: // hands in the air
                    float wave = Time.time * 4f + side * 1.7f;
                    hand = new Vector3(s * (wide + 0.24f + 0.05f * Mathf.Sin(wave)), shoulder + 0.44f, 0.14f + 0.12f * Mathf.Cos(wave));
                    break;
                case Arms.Block: // forearms up, chin down
                    hand = new Vector3(s * 0.09f, shoulder + 0.12f, 0.30f);
                    break;
                case Arms.Check: // elbows in, everything behind the shoulder
                    hand = new Vector3(s * wide * 0.35f, shoulder - 0.32f, 0.24f);
                    break;
                case Arms.Brace when s * this.shoulder > 0f: // one forearm up
                    hand = new Vector3(s * wide * 0.55f, shoulder + 0.10f, 0.30f);
                    break;
                case Arms.Brace:
                    hand = new Vector3(s * wide * 0.8f, shoulder - 0.25f, 0.24f);
                    break;
                case Arms.Crossed:
                    hand = new Vector3(s * -0.12f, shoulder - 0.25f - 0.05f * side, 0.27f + 0.03f * side + Mathf.Max(body.chestDepth, body.bellyDepth * 0.7f));
                    break;
                case Arms.Counter:
                case Arms.CounterDrink:
                    hand = new Vector3(s * 0.13f, counterHeight / size + 0.07f, 0.40f) - lean * 0.5f;
                    if (arms == Arms.CounterDrink && side == 1) hand = Vector3.Lerp(hand, new Vector3(0.06f, shoulder + 0.17f, 0.36f), gesture);
                    break;
                case Arms.Drink when side == 1:
                    hand = Vector3.Lerp(new Vector3(0.20f, shoulder - 0.30f, 0.34f), new Vector3(0.06f, shoulder + 0.17f, 0.25f), gesture);
                    break;
                case Arms.Smoke when side == 1:
                    hand = Vector3.Lerp(new Vector3(wide + 0.08f, shoulder - 0.42f, 0.30f), new Vector3(0.05f, shoulder + 0.18f, 0.24f), gesture);
                    break;
                case Arms.Talk when side == 1:
                    hand = Vector3.Lerp(new Vector3(wide - 0.04f, shoulder - 0.34f, 0.32f), new Vector3(wide + 0.14f, shoulder - 0.08f, 0.42f), gesture);
                    break;
                case Arms.Flail:
                    float spin = stepPhase * 2f + side * 2f;
                    hand = new Vector3(s * (wide + 0.45f), shoulder + 0.2f * Mathf.Sin(spin), 0.25f * Mathf.Cos(spin));
                    break;
                default:
                    hand = new Vector3(s * Mathf.Max(0.30f, wide + 0.12f), hips - 0.08f, 0.10f - s * twist * 3f);
                    break;
            }
            return hand + lean * 0.5f;
        }

        // ---- drawing

        public void Draw()
        {
            Vector3 across = (now[HipR] - now[HipL]) + (now[ShoulderR] - now[ShoulderL]);
            Vector3 up = (Chest - Hips).normalized;
            Vector3 forward = Vector3.Cross(across, up);
            if (forward.sqrMagnitude < 0.0001f) return;
            Quaternion torso = Quaternion.LookRotation(forward, up);
            Vector3 bottom = Hips;

            root.SetPositionAndRotation(new Vector3(bottom.x, floorHeight, bottom.z), Quaternion.Euler(0f, yaw, 0f));
            pelvis.SetPositionAndRotation(bottom, torso);
            body.hips.SetPositionAndRotation(bottom, torso);

            Vector3 neckTop = now[Head] - body.neck.position;
            body.neck.rotation = Quaternion.FromToRotation(up, neckTop) * torso;

            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                Vector3 shoulder = bottom + torso * new Vector3(s * body.shoulderWidth, ShoulderHeight, 0f) * size;
                WindmillBody.PlaceLimb(body.arms[side], Local(shoulder), Local(now[HandL + side]), WindmillBody.UpperArm, WindmillBody.Forearm,
                    LocalDirection(torso * new Vector3(s * 0.8f, -0.6f, -0.6f)));

                Vector3 hip = bottom + torso * new Vector3(s * body.hipWidth, -0.04f, 0f) * size;
                WindmillBody.Limb leg = body.legs[side];
                WindmillBody.PlaceLimb(leg, Local(hip), Local(now[FootL + side]), body.legBone, body.legBone, LocalDirection(torso * new Vector3(s * 0.25f, 0f, 1f)));

                // The boot sits at a right angle to the shin.
                Vector3 shin = (leg.end.position - leg.lower.position).normalized;
                Vector3 toes = Vector3.ProjectOnPlane(torso * new Vector3(s * 0.3f, 0f, 1f), shin).normalized;
                leg.end.position += (toes * 0.06f + shin * 0.05f) * size;
                leg.end.rotation = Quaternion.LookRotation(-shin, toes) * Quaternion.AngleAxis(body.toeDrop, Vector3.right);
            }
        }

        Vector3 Local(Vector3 point) => root.InverseTransformPoint(point);
        Vector3 LocalDirection(Vector3 direction) => Quaternion.Inverse(root.rotation) * direction;
    }
}
