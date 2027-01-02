using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Pit
{
    // The part of PitMosher that listens to the music: the head, the face, a word now and then, and
    // walking around the room. It works the same for a real body and for its simple copy.
    public partial class PitMosher
    {
        const float HeadLag = 0.09f; // seconds a real head is behind its muscles, so the muscles start early

        // How much of each stage they're doing right now, so one flows into the next.
        float bobbing, banging, milling, swaying, timing = 1f, reach = 0.4f;
        CrowdLook shownLook;
        float nextLookAt, sayFor, strideNow, stridePhase, strolledFor;
        bool strolling;      // on the way somewhere, as a simple copy

        // The face
        MeshFilter mouthShape;
        Mesh plainMouth;
        Eyes eyes;
        Color skin = new Color(0.76f, 0.55f, 0.42f);

        // ---- the head

        void Feel(float dt)
        {
            HeadMove head = pit.AllHeads ?? Mood.head;
            float change = dt * Mathf.Lerp(0.35f, 0.9f, Mathf.Repeat(quirk * 3f, 1f)); // not everybody at once
            bobbing = Mathf.MoveTowards(bobbing, head == HeadMove.Bob ? 1f : 0f, change);
            banging = Mathf.MoveTowards(banging, head == HeadMove.Bang ? 1f : 0f, change);
            milling = Mathf.MoveTowards(milling, head == HeadMove.Windmill ? 1f : 0f, change);
            swaying = Mathf.MoveTowards(swaying, pit.AllSway ?? Mood.sway, change);
            timing = Mathf.MoveTowards(timing, Mood.timing, change);
            reach = Mathf.MoveTowards(reach, Mood.reach, change);

            sayFor -= dt;
            if (sayFor > 0f)
            {
                bool open = Mathf.Repeat(sayFor * 5f + 0.5f, 1f) < 0.5f;
                if (!Asleep) Show(open ? MouthShape.Talk : MouthShape.Closed);
                else if (open) still.OpenMouth(copy);
                else still.Face(copy, shownLook);
            }
            else if (sayFor > -1f)
            {
                sayFor = -2f;
                mouthFor = 0f;
                if (Asleep) still.Face(copy, shownLook);
            }

            if (Time.time < nextLookAt) return;
            nextLookAt = Time.time + Random.Range(0.4f, 1.4f);
            CrowdLook look = pit.AllLooks ?? Mood.look;
            if (look == shownLook) return;
            shownLook = look;
            if (Asleep) still.Face(copy, look);
            else if (mouthFor < 0f) ShowFace();
        }

        // Where head and body are on this beat. early: seconds. much: 0 to 1.
        CrowdMotion Groove(float early, float much)
        {
            var motion = new CrowdMotion();
            if (spot != null && spot.move == CrowdMove.Chat) motion.pitch = 5f * Gesture();
            if (!pit.Playing) return motion;
            much *= pit.Energy;
            if (spot != null && !IsBarGuy) much *= spot.move == CrowdMove.LeanOnWall ? 0.7f : 0.45f; // busy with something else
            if (strolling || Leaving) much *= 0.4f;

            // Bad timing isn't just being late. It wanders.
            float lost = 1f - timing;
            float off = noddingOff * lost + lost * (0.30f * Mathf.Sin(Time.time * 0.61f + quirk) + 0.16f * Mathf.Sin(Time.time * 1.43f + quirk * 2f));
            float beat = pit.Beat / pit.BeatsPerNod + early / pit.SecondsPerNod + off;
            float round = beat * 2f * Mathf.PI, down = 0.5f + 0.5f * Mathf.Cos(round);

            float bob = bobbing * much, bang = banging * much, mill = milling * much;
            float hard = Mathf.Pow(down, 1.5f); // down with it, and slowly up again
            motion.pitch += bob * (8f + 16f * reach) * down + bang * ((42f + 20f * reach) * hard - 8f);
            motion.bend += bob * (1f + 4f * reach) * down + bang * (6f + 20f * reach) * hard;
            if (mill > 0f)
            {
                // Lowest in front on the beat, then around the side and up over the back.
                float way = quirk % 2f < 1f ? 1f : -1f, wide = 34f + 20f * reach;
                motion.pitch += mill * (wide * Mathf.Cos(round) + 10f);
                motion.roll += mill * wide * way * Mathf.Sin(round);
                motion.bend += mill * (10f + 9f * reach) * (0.7f + Mathf.Cos(round));
                motion.lean += mill * (5f + 7f * reach) * way * Mathf.Sin(round);
            }
            float swing = swaying * much * Mathf.Sin(round * 0.5f + quirk % 2f * 0.2f); // left on one beat, right on the next
            motion.weight = swing;
            motion.lean += 5f * swing;
            motion.roll -= 9f * swing;
            return motion;
        }

        // ---- the face

        void FindFace(WindmillBody body)
        {
            mouth = body.GetComponentInChildren<Mouth>();
            eyes = body.GetComponentInChildren<Eyes>();
            if (mouth != null)
            {
                mouthShape = mouth.GetComponent<MeshFilter>();
                plainMouth = mouthShape.sharedMesh;
            }
            var person = body.GetComponent<Person>();
            if (person != null) skin = person.recipe.skin;
        }

        // Their face when they aren't shouting something.
        void ShowFace()
        {
            if (mouth != null && mouthFor < 0f)
            {
                MouthShape shape = CrowdFaces.Mouth(shownLook);
                Curl(CrowdFaces.Curl(shownLook));
                if (mouth.shape != shape) mouth.Show(shape);
            }
            float lids = CrowdFaces.Lids(shownLook);
            if (eyes == null || lids == lowered) return;
            lowered = lids;
            eyes.Lower(lids, skin);
        }

        float lowered;

        void Curl(float curl)
        {
            Mesh mesh = CrowdFaces.Bent(plainMouth, curl);
            if (mouthShape.sharedMesh != mesh) mouthShape.sharedMesh = mesh;
        }

        // ---- a word

        // False if you're too far away to hear it.
        public bool Say(string line)
        {
            if (IsDown || !pit.Say(this, line)) return false;
            sayFor = 0.5f + line.Length * 0.05f;
            return true;
        }

        // ---- the room

        // Another place on the floor.
        public void GoStand(Vector3 place)
        {
            home = place;
            strolling = Asleep;
            stayUntil = Time.time + Random.Range(6f, 16f);
            wasClose = Mood.closeness;
        }

        // Nobody keeps changing places, unless they feel different about the song.
        public bool Restless => Time.time > stayUntil || Mathf.Abs(Mood.closeness - wasClose) > 0.15f || pit.AllElbowRoom.HasValue;
        float stayUntil, wasClose;

        public void GoOut(Vector3 door)
        {
            LeaveSpot();
            grudge = null;
            home = door;
            Leaving = roaming = true;
            strolling = Asleep;
        }

        public void ComeIn(Vector3 door, Vector3 place)
        {
            position = door;
            velocity = Vector3.zero;
            home = place;
            roaming = true;
            turnYaw = wantYaw = 180f;
            strolledFor = 0f;
            if (Asleep) ShowCopy(); // they were, while they were away
            else Sleep();
            strolling = true;
        }

        // Out of the door, or not here yet.
        public void Vanish()
        {
            LeaveSpot();
            Sleep();
            still.Show(copy, false);
            Leaving = roaming = strolling = false;
        }

        // Walking as a simple copy. It isn't much of a walk, but from where you stand nobody can tell.
        void Stroll(float dt)
        {
            strolledFor += dt;
            Vector3 way = MoshPit.Flat(home - position);
            float left = way.magnitude;
            if (left < 0.06f || strolledFor > 25f && left < 0.5f)
            {
                strolling = false;
                strolledFor = 0f;
                velocity = Vector3.zero;
                if (Leaving) pit.Gone(this);
                else if (spot != null)
                {
                    turnYaw = wantYaw = FacingAt(spot);
                    CopyPose();
                }
                return;
            }
            WalkTo(home, 1.25f);
            // In a crowd you can't always go around. After a while you squeeze through.
            velocity = Vector3.Lerp(wish, way.normalized * Mathf.Min(1.25f, left * 3f + 0.15f), strolledFor > 8f ? 0.8f : 0.25f);
            position += velocity * dt;
            turnYaw = Mathf.MoveTowardsAngle(turnYaw, wantYaw, dt * 220f);
            float pace = velocity.magnitude;
            stridePhase = Mathf.Repeat(stridePhase + pace * 5.2f * dt / size, 2f * Mathf.PI);
            strideNow = Mathf.MoveTowards(strideNow, 20f * Mathf.Min(1f, pace) * Mathf.Sin(stridePhase), dt * 200f);
            if (roaming && spot == null && !Leaving && pit.area.Contains(new Vector2(position.x, position.z))) roaming = false;
        }

        void CopyPose()
        {
            Pose(0f);
            still.Pose(copy, joints, position, turnYaw, false);
            if (Settled)
            {
                Pose(1f);
                still.Pose(copy, joints, position, turnYaw, true);
            }
            TakeThings();
        }

        // He listens, so he stands with his back to the bar. The others have their back to the band.
        Vector3 StandingAt(CrowdSpot where) => IsBarGuy
            ? where.place - Quaternion.Euler(0f, where.facing, 0f) * Vector3.forward * (0.30f * size + 0.5f * belly)
            : where.StandAt(belly, size);

        float FacingAt(CrowdSpot where)
        {
            if (!IsBarGuy) return where.facing;
            Vector3 way = pit.stage - where.place;
            return Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        }

        public void HoldAGrudge(PitPerson against)
        {
            if (spot != null) return;
            Wake();
            grudge = against;
            grudgeWait = Random.Range(0.6f, 1.3f);
        }
    }
}
