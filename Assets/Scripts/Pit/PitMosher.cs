using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Pit
{
    // Somebody in the crowd: what they want, and how they fall over and get up again.
    //   In the pit:     run at somebody, shove or slam into them, catch your breath, do it again.
    //   Around the pit: nod to the band, throw horns, and shove anyone who falls out back in.
    //   Away from it:   lean on the wall, hang at the bar, chat, smoke. See CrowdSpot.
    //   Either way:     somebody's down? Get them up. That's the rule.
    // Those around the pit are asleep until something happens near them: still there, still in the way,
    // but drawn by the StillCrowd and not thinking about anything.
    public partial class PitMosher : PitPerson
    {
        enum State { Up, Down, Rising }

        PitFigure figure;
        Mouth mouth;
        State state;
        float ring;           // 0..1, their place in the ring of moshers
        public Vector3 home;  // where to stand when nothing's going on
        Vector3 wish;         // how fast they want to go, and where
        float wantYaw, turnYaw;

        float rest;           // seconds until the next charge
        float boredom;        // seconds left to reach whoever they're after
        PitPerson target;
        float shoveClock = -1f; // seconds into a shove, or -1
        bool shoved;
        Shoulders shoulder;   // None = with both hands
        PitPerson grudge;     // somebody shoved them with no music on
        float grudgeWait;
        PitPerson helping;
        float pullClock, helpedClock;
        float downFor, patience;
        float hornsFor, calm, noddingOff, mouthFor;

        bool moshes;          // in the pit, or one of those around it
        CrowdSpot spot;       // where they hang around, or null
        bool roaming;         // allowed off the floor in front of the stage
        float belly, size;
        float quirk;          // a random number that makes them do things at another moment than the next one
        float keen;           // how high they jump. 0 = they don't
        PitPerson expecting;  // they've seen who's coming and get their arms up
        float nextGlance, expectUntil;
        Shoulders braceWith = Shoulders.Both;
        float stumbled;       // seconds left of getting their feet back under them
        GameObject[] held = new GameObject[0]; // a cup and a cigarette
        bool puffed;
        Transform[] joints;

        StillCrowd still;     // where their simple copy is, if they have one
        int copy;
        float hop;            // metres off the floor
        float quiet;          // seconds since anything happened to them
        PitFigure.Arms stance;
        const float FallAsleepAfter = 1.5f;

        public int Number { get; set; }                   // nobody else has it
        public CrowdMood Mood { get; set; } = new CrowdMood(); // what the music does to them. Anybody can change it
        public bool IsBarGuy { get; set; }
        public bool Leaving { get; private set; }

        public bool Moshes => moshes;
        public bool Asleep { get; private set; }
        float pushedUntil;
        public override bool Resting => Asleep && Time.time > pushedUntil;
        public override void Pushed() => pushedUntil = Time.time + 0.5f;
        public float Drunk { get; set; } // 0..1. They trip more
        public float Rowdy => pit.Rowdy;     // what everybody had together
        public bool Watched { get; set; } // you're close enough to see the difference

        public override bool IsDown => state != State.Up;
        public override bool InPit => moshes && !IsDown && trip == Trip.None && carrying == null;
        public override float Roughness => moshes ? 1f : 0.3f;
        public override Vector3 Facing => Quaternion.Euler(0f, turnYaw, 0f) * Vector3.forward;
        public override Vector3 Hand => figure.RightHand;
        public bool Busy => helping != null || shoveClock >= 0f || trip != Trip.None || carrying != null;
        public override bool NeedsHand => state == State.Down;
        public bool Recruit { get; private set; }         // from the crowd, only in the pit for now
        public bool Jumps { get; set; }                   // by themselves, whatever the pit does
        public bool OnTheFloor => spot == null && !roaming && !Leaving;
        public CrowdMove Doing => Leaving ? CrowdMove.Leave : trip != Trip.None ? tripMove : spot != null ? spot.move : moshes ? pit.Move : Jumps ? CrowdMove.Jump : CrowdMove.Watch;
        public Rect Limits => roaming ? pit.hall : pit.area;
        bool Settled => spot != null && (position - home).sqrMagnitude < 0.02f;
        public Vector3 HeadPlace => Asleep ? position + Vector3.up * (height * 0.92f) : figure.HeadPoint;
        public Vector3 Middle => Asleep ? position + Vector3.up * (height * 0.5f) : figure.Hips;

        public void Join(MoshPit pit, WindmillBody body, bool moshes, Vector3 home, float ring, CrowdSpot spot, StillCrowd still)
        {
            this.ring = ring;
            this.pit = pit;
            this.moshes = moshes;
            this.home = home;
            position = home;
            height = 1.8f * body.transform.localScale.y;
            size = body.transform.localScale.y;
            belly = body.bellyDepth * size;
            quirk = Random.value * 100f;
            Drunk = Mathf.Max(0f, Random.Range(-0.5f, 0.7f)); // about half of them had a few
            keen = Random.value < 0.2f ? 0f : Random.Range(0.6f, 1f);
            bounce = 0.35f + 1.5f * body.bellyDepth;
            FindFace(body);
            turnYaw = wantYaw = Random.Range(-180f, 180f);
            if (!moshes)
            {
                Look(pit.stage - home);
                turnYaw = wantYaw;
                float pick = Random.value;
                stance = pick < 0.12f ? PitFigure.Arms.Horns : pick < 0.24f ? PitFigure.Arms.Guard : PitFigure.Arms.Hang;
            }
            if (spot != null)
            {
                this.spot = spot;
                spot.taken = this;
                roaming = true;
                position = this.home = home = StandingAt(spot);
                turnYaw = wantYaw = FacingAt(spot);
            }
            body.transform.SetPositionAndRotation(home, Quaternion.Euler(0f, turnYaw, 0f));
            figure = new PitFigure(body);
            figure.standsStill = !moshes;
            joints = figure.Joints;
            if (!moshes) Pose(0f);
            if (!moshes) MakeThingsToHold(body.arms[1].end);
            foreach (HairLocks hair in body.GetComponentsInChildren<HairLocks>()) hair.Restart(); // it remembers where it grew
            foreach (HairStrands hair in body.GetComponentsInChildren<HairStrands>()) hair.Restart();
            if (!moshes && still != null)
            {
                this.still = still;
                copy = still.Add(body.transform, joints, skin, System.Array.ConvertAll(held, thing => thing.transform));
            }
            foreach (GameObject thing in held) thing.SetActive(false); // PartMerger leaves these alone
            figure.Merge();
            rest = Random.Range(0.2f, 2.5f);
            noddingOff = Random.Range(-0.06f, 0.06f); // nobody nods exactly like the next one
            if (still == null) TakeThings();
        }

        // Across the hand, so the cup is upright when the forearm is level.
        void MakeThingsToHold(Transform hand)
        {
            if (pit.cupMesh == null) return;
            held = new[] { Thing("Cup", pit.cupMesh, pit.cup, Vector3.zero), Thing("Cigarette", pit.cigaretteMesh, pit.cigarette, new Vector3(0f, -0.045f, 0f)) };

            GameObject Thing(string name, Mesh mesh, Material material, Vector3 place)
            {
                var thing = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                thing.GetComponent<MeshFilter>().sharedMesh = mesh;
                thing.GetComponent<MeshRenderer>().sharedMaterial = material;
                thing.transform.SetPositionAndRotation(hand.position + hand.rotation * place, hand.rotation * Quaternion.Euler(90f, 0f, 0f));
                thing.transform.SetParent(hand, true);
                return thing;
            }
        }

        // ---- hanging around

        // Leaves for the bar, the wall, or friends.
        public void HangAround(CrowdSpot where)
        {
            LeaveSpot();
            spot = where;
            spot.taken = this;
            roaming = strolling = true;
            home = StandingAt(spot);
        }

        public void BackToTheFloor(Vector3 place)
        {
            strolling = true;
            LeaveSpot();
            home = place;
        }

        void LeaveSpot()
        {
            if (spot != null) spot.taken = null;
            spot = null;
            TakeThings();
        }

        public void JoinPit()
        {
            if (moshes) return;
            Wake();
            LeaveSpot();
            Jumps = figure.standsStill = false;
            moshes = Recruit = true;
            ring = Random.value;
            rest = Random.Range(0f, 0.6f);
            pit.Joined(this);
        }

        // Only those who came from the crowd go back to it.
        public void LeavePit()
        {
            if (!Recruit) return;
            moshes = Recruit = false;
            figure.standsStill = true;
            target = null;
            shoveClock = -1f;
            pit.Left(this);
        }

        bool Drinks => spot != null && (spot.move == CrowdMove.HangAtBar ? IsBarGuy || quirk % 10f > 4f : spot.move == CrowdMove.Chat && quirk % 10f > 5f);

        // Shows what's in their hand, on both bodies.
        void TakeThings()
        {
            for (int i = 0; i < held.Length; i++)
            {
                bool shown = Settled && (i == 0 ? Drinks : spot.move == CrowdMove.Smoke);
                if (held[i].activeSelf != shown) held[i].SetActive(shown);
                if (still != null) still.Hold(copy, i, shown);
            }
        }

        PitFigure.Arms Pastime
        {
            get
            {
                switch (spot.move)
                {
                    case CrowdMove.LeanOnWall: return quirk % 3f < 2f ? PitFigure.Arms.Crossed : PitFigure.Arms.Hang;
                    case CrowdMove.HangAtBar when !IsBarGuy: return Drinks ? PitFigure.Arms.CounterDrink : PitFigure.Arms.Counter;
                    case CrowdMove.Smoke: return PitFigure.Arms.Smoke;
                    default: return Drinks ? PitFigure.Arms.Drink : PitFigure.Arms.Talk;
                }
            }
        }

        // What the right hand is up to: 0 = resting, 1 = at the mouth, or making a point.
        float Gesture()
        {
            if (spot == null) return 0f;
            float time = Time.time + quirk;
            if (spot.move == CrowdMove.Chat && !Drinks) // they take turns, a few seconds each
                return Mathf.Max(0f, Mathf.Sin(time * 5.3f)) * Mathf.SmoothStep(0f, 1f, Mathf.Sin(time * 0.7f) * 3f);
            if (spot.move == CrowdMove.LeanOnWall || spot.move == CrowdMove.HangAtBar && !Drinks) return 0f;
            float round = Mathf.Repeat(time, spot.move == CrowdMove.Smoke ? 7f : 11f);
            float there = Mathf.SmoothStep(0f, 1f, round / 0.7f) * Mathf.SmoothStep(0f, 1f, (2.6f - round) / 0.7f);
            if (spot.move != CrowdMove.Smoke) return there;
            if (round < 1f) puffed = false;
            else if (round > 3f && !puffed)
            {
                puffed = true;
                if (Settled && state == State.Up) pit.Puff(position + Facing * 0.2f + Vector3.up * (height * 0.9f));
            }
            return there;
        }

        void LeanOnSomething()
        {
            bool here = Settled;
            figure.stance = !here ? PitFigure.Stance.Stand : spot.move == CrowdMove.LeanOnWall ? PitFigure.Stance.Wall
                : spot.move == CrowdMove.HangAtBar && !IsBarGuy ? PitFigure.Stance.Counter : PitFigure.Stance.Stand;
            figure.footUp = quirk % 7f < 4f;
            bool tired = here && (spot.move == CrowdMove.HangAtBar && !Drinks || spot.move == CrowdMove.LeanOnWall && quirk % 5f < 2f);
            figure.slump = tired ? 1f : 0f;
        }

        // Straight into whatever they do when nothing's going on.
        void Pose(float gesture)
        {
            LeanOnSomething();
            figure.gesture = gesture;
            figure.Stand(Settled ? Pastime : stance, position, turnYaw, 0f);
        }

        // ---- waking up and falling asleep

        public void Sleep()
        {
            if (still == null || Asleep) return;
            Asleep = true;
            velocity = Vector3.zero;
            hop = 0f;
            strolling = (position - home).sqrMagnitude > 0.02f;
            ShowCopy();
            gameObject.SetActive(false);
        }

        // The copy carries on where they left off.
        void ShowCopy()
        {
            CopyPose();
            still.Face(copy, shownLook);
            still.Place(copy, position, turnYaw, new CrowdMotion());
            still.Show(copy, true);
        }

        public void Wake()
        {
            quiet = 0f;
            if (!Asleep) return;
            Asleep = false;
            still.Show(copy, false);
            hornsFor = stance == PitFigure.Arms.Horns ? Random.Range(1f, 3f) : 0f;
            gameObject.SetActive(true); // the hair falls into place by itself
            ShowFace();
            Pose(Gesture());
        }

        void Dream(float dt)
        {
            if (strolling)
            {
                Stroll(dt);
                return;
            }
            velocity = Vector3.zero;
            strideNow = Mathf.MoveTowards(strideNow, 0f, dt * 90f);
            LookAround();
            turnYaw = Mathf.MoveTowardsAngle(turnYaw, wantYaw, dt * 60f);

            // Pushed out of their spot. If the new one is fine they stay there, if not they walk back.
            if ((position - home).sqrMagnitude < (spot != null ? 0.02f : 0.1f)) return;
            if (spot == null && (position - pit.middle).magnitude > pit.radius + radius) home = position;
            else strolling = true;
        }

        // Nothing to do, nobody near, standing where they belong.
        void GetDrowsy(float dt)
        {
            bool walking = (position - home).sqrMagnitude > 0.3f; // which they can do in their sleep, too
            bool busy = Busy || Watched || grudge != null || calm > 0f || balance < 0.95f || !walking && velocity.sqrMagnitude > 0.02f;
            quiet = busy ? 0f : quiet + dt;
            if (quiet > FallAsleepAfter) Sleep();
        }

        // ---- getting hit

        public override void Knock(Vector3 change, float violence, PitPerson by)
        {
            if (Asleep && violence < 1f && change.magnitude < 1.2f) return; // they hardly notice
            Wake();
            figure.Hit(change);
            base.Knock(change, moshes ? violence : violence * 0.45f, by); // they stand there to stop people, so they stand firm
            if (IsDown || violence < CheckViolence) return;
            calm = violence < 1f ? 0.2f : 0.35f; // stagger before doing anything else
            shoveClock = -1f;
            if ((!pit.Moshing || spot != null) && by is PitPlayer)
            {
                grudge = by;
                grudgeWait = Random.Range(0.7f, 1.4f);
            }
        }

        protected override void Fall(Vector3 push)
        {
            if (trip != Trip.None) EndTrip();
            carrying = null;
            state = State.Down;
            Guard(Shoulders.None);
            figure.stance = PitFigure.Stance.Stand;
            figure.slump = 0f;
            TakeThings();
            downFor = 0f;
            patience = Random.Range(4f, 6.5f);
            shoveClock = -1f;
            StopHelping();
            figure.muscleGoal = 0f;
            figure.muscleSpeed = 7f;
            figure.jump = figure.nod = 0f;
            figure.Topple(push);
            Show(MouthShape.Ooh);
            pit.Fell(this);
        }

        public override void PullUp(PitPerson by)
        {
            if (state != State.Down) return;
            figure.pulled = true;
            helpedClock = 0f;
            helper = by;
            Rise(1.7f);
        }

        void Rise(float speed)
        {
            state = State.Rising;
            turnYaw = wantYaw = figure.YawToGetUp();
            figure.crouch = 1f;
            figure.muscleGoal = 1f;
            figure.muscleSpeed = speed;
            figure.arms = PitFigure.Arms.Hang;
            balance = 1f;
        }

        // ---- every step

        public override void Step(float dt)
        {
            if (Asleep) return;
            if (!Present)
            {
                Travel(dt);
                figure.yaw = turnYaw;
                figure.Step(dt, position, velocity, PitFigure.Everywhere);
                return;
            }
            if (state == State.Down) LieThere(dt);
            else
            {
                if (state == State.Rising) GetUp(dt);
                else Think(dt);
                Move(dt);
            }
            figure.yaw = turnYaw;
            figure.gesture = Gesture();
            figure.Step(dt, position, velocity, Limits);
            if (roaming && spot == null && trip == Trip.None && pit.area.Contains(new Vector2(position.x, position.z))) roaming = false; // back on the floor
            if (still != null && !moshes && state == State.Up) GetDrowsy(dt);
        }

        public void Draw()
        {
            Feel(Time.deltaTime);
            if (Asleep) Dream(Time.deltaTime);
                        if (Asleep)
            {
                hop = JumpNow();
                still.Place(copy, position + Vector3.up * hop, turnYaw, Groove(0f, hop > 0f ? 0.3f : 1f), strolling ? 0f : Gesture(), strideNow);
            }
            else figure.Draw();
        }

        void LieThere(float dt)
        {
            downFor += dt;
            position = MoshPit.Flat(figure.Hips) + Vector3.up * pit.Floor;
            velocity = MoshPit.Flat(figure.Drift);
            // Nobody came. Up you get, slowly.
            if (downFor > patience && helper == null) Rise(0.8f);
        }

        void GetUp(float dt)
        {
            wish = Vector3.zero;
            helpedClock += dt;
            if (helper != null) figure.pulledTowards = helper.Hand;
            if (figure.muscles > 0.35f) figure.crouch = Mathf.MoveTowards(figure.crouch, 0f, dt * (figure.pulled ? 2.4f : 1.3f));
            if (figure.crouch > 0f) return;
            figure.pulled = false;
            helper = null;
            state = State.Up;
            rest = Random.Range(0.8f, 1.6f);
            hornsFor = 1.2f; // I'm fine!
            Show(MouthShape.Laugh);
        }

        void Move(float dt)
        {
            // Off balance you can hardly steer, so a good shove sends you all the way across.
            float grip = state == State.Rising ? 14f : Mathf.Lerp(3f, 11f, balance) * (calm > 0f ? 0.4f : 1f);
            velocity += Vector3.ClampMagnitude((wish - velocity) * 7f, grip) * dt;
            position += velocity * dt;
            balance = Mathf.MoveTowards(balance, 1f, dt * 0.4f);
            turnYaw = Mathf.MoveTowardsAngle(turnYaw, wantYaw, dt * (calm > 0f ? 60f : 420f));
        }

        void Think(float dt)
        {
            rest -= dt;
            calm -= dt;
            stumbled -= dt;
            hornsFor -= dt;
            boredom -= dt;
            wish = Vector3.zero;
            figure.arms = PitFigure.Arms.Hang;
            LeanOnSomething();
            Guard(shoveClock < 0f && calm <= 0f && helping == null && Expects() ? braceWith : Shoulders.None);
            TripOver(dt);
            if (IsDown) return;

            if (shoveClock >= 0f) KeepShoving(dt);
            else if (calm > 0f) figure.arms = stumbled > 0f || balance < 0.6f ? PitFigure.Arms.Flail : PitFigure.Arms.Guard;
            else if (helping != null) Help(dt);
            else if (trip == Trip.WalkToStage) HeadForTheStage(dt);
            else if (trip == Trip.WaitForLift) WaitForLift(dt);
            else if (carrying != null) HoldThemUp();
            else if (grudge != null) GetEven(dt);
            else if (Expects()) Brace();
            else if (pit.Moshing && moshes && pit.Move == CrowdMove.CirclePit) RunTheCircle(dt);
            else if (pit.Moshing && moshes && pit.Move == CrowdMove.Jump) JumpAround();
            else if (pit.Moshing && moshes) Mosh();
            else if (spot != null) HangOut();
            else Watch(dt);

            AvoidTheFallen();
            KeepTheBeat(dt);

            // Faces don't stay pulled for long.
            mouthFor -= dt;
            if (mouthFor < 0f) ShowFace();
        }

        // ---- in the pit

        void Mosh()
        {
            Vector3 fromMiddle = position - pit.middle;
            figure.arms = hornsFor > 0f ? PitFigure.Arms.Horns : PitFigure.Arms.Guard;

            if (rest > 0f)
            {
                // Catch your breath. Everybody has their own place in the ring, and the ring turns.
                Vector3 place = pit.PlaceInRing(ring) - position;
                wish = Vector3.ClampMagnitude(MoshPit.Flat(place) * 2.5f, 3f * pit.Pace) + ElbowRoom();
                Look(wish - fromMiddle * 0.6f);
                target = null;
                return;
            }

            if (target == null || target.IsDown || boredom <= 0f)
            {
                if (fromMiddle.magnitude > pit.radius * 1.15f)
                {
                    rest = 0.4f; // back into the pit first
                    return;
                }
                target = pit.SomebodyToMosh(this);
                boredom = Random.Range(1.5f, 2.5f);
                if (target == null)
                {
                    rest = 0.5f;
                    return;
                }
                (target as PitMosher)?.Expect(this, pit.BlockDrill ? 1f : 0.2f);
                Show(Random.value < 0.4f ? MouthShape.Scream : MouthShape.Ah);
            }

            Vector3 way = MoshPit.Flat(target.position - position);
            wish = way.normalized * (3.5f * pit.Pace * Mathf.Clamp(Mathf.Sqrt(80f / mass), 0.8f, 1.2f));
            Look(way);
            if (way.magnitude < radius + target.radius + 0.75f && Vector3.Angle(Facing, way) < 40f)
            {
                // Mostly shoulders. Hands are for making a point.
                if (Random.value < 0.75f) StartCheck(target);
                else if (way.magnitude < radius + target.radius + 0.45f) StartShove(target);
            }
        }

        // Everybody around the open middle, the same way round. Slower ones get overtaken, or helped along.
        void RunTheCircle(float dt)
        {
            Vector3 out_ = MoshPit.Flat(position - pit.middle);
            if (pit.InTheMiddle == this)
            {
                wish = Vector3.ClampMagnitude(-out_ * 2f, 2.5f);
                Look(pit.player.InPit ? pit.player.position - position : pit.stage - position);
                figure.arms = PitFigure.Arms.Horns;
                return;
            }
            float distance = Mathf.Max(out_.magnitude, 0.01f);
            Vector3 outwards = out_ / distance, around = new Vector3(-outwards.z, 0f, outwards.x);
            float lane = pit.radius * Mathf.Lerp(0.66f, 0.95f, Mathf.Repeat(quirk, 1f));
            float speed = 3.1f * pit.Pace * Mathf.Clamp(Mathf.Sqrt(80f / mass), 0.85f, 1.1f) * Mathf.Lerp(0.9f, 1.1f, Mathf.Repeat(quirk * 7f, 1f));
            if (distance > pit.radius + 0.5f) speed *= 0.6f; // get in there first

            float front = 360f, behind = 360f; // degrees to the next one either way
            foreach (PitPerson other in pit.active)
            {
                if (other == this || !other.Present || other.IsDown) continue;
                if (other.InPit && other != pit.InTheMiddle)
                {
                    float further = Mathf.Repeat(Vector3.SignedAngle(MoshPit.Flat(other.position - pit.middle), out_, Vector3.up), 360f);
                    front = Mathf.Min(front, further);
                    behind = Mathf.Min(behind, 360f - further);
                }
                Vector3 way = MoshPit.Flat(other.position - position);
                float ahead = Vector3.Dot(way, around), beside = Vector3.Dot(way, outwards);
                if (ahead < 0f || ahead > 1.1f || Mathf.Abs(beside) > radius + other.radius) continue;
                speed = Mathf.Min(speed, Mathf.Max(1.2f, other.velocity.magnitude * 0.95f));
                lane += beside > 0f ? -0.3f : 0.3f;
                if (!other.InPit || rest > 0f || ahead > 0.8f || Random.value > 0.5f * dt) continue;
                if (Random.value < 0.5f) StartCheck(other);
                else StartShove(other); // faster!
                return;
            }
            speed *= Mathf.Clamp(1f + (front - behind) * 0.006f, 0.75f, 1.25f); // spread out, or it's a queue
            wish = around * speed + outwards * Mathf.Clamp((lane - distance) * 2.5f, -2f, 2f);
            Look(wish);
            figure.arms = hornsFor > 0f ? PitFigure.Arms.Horns : PitFigure.Arms.Guard;
            if (hornsFor < -5f && Random.value < 0.15f * dt)
            {
                hornsFor = 1.5f;
                Show(MouthShape.Scream);
            }
        }

        void JumpAround()
        {
            Vector3 place = pit.PlaceInRing(ring, 0.6f) - position;
            wish = Vector3.ClampMagnitude(MoshPit.Flat(place) * 1.5f, 1.2f) + ElbowRoom();
            Look(pit.stage - position);
            figure.arms = Mathf.Repeat(pit.Beat / 16f + quirk, 1f) < 0.4f ? PitFigure.Arms.Horns : PitFigure.Arms.Hang;
        }

        // How far off the floor they are right now. The whole crowd can do this: it only moves them up and down.
        float JumpNow()
        {
            bool joinsIn = Jumps || pit.Move == CrowdMove.Jump && spot == null;
            if (!joinsIn || keen <= 0f || !pit.Playing || !pit.Moshing || state != State.Up) return 0f;
            const float airborne = 0.72f; // of the time between two landings
            float t = Mathf.Repeat(pit.Beat / pit.BeatsPerNod + noddingOff, 1f) / airborne;
            if (t >= 1f) return 0f;
            float air = airborne * pit.SecondsPerNod;
            return Mathf.Min(0.38f, 9.81f * air * air / 8f * 1.4f) * keen * 4f * t * (1f - t);
        }

        // ---- tripping

        // Hardly ever over nothing, except in a circle pit, and drinks don't help. Over somebody who's lying
        // there is much easier.
        void TripOver(float dt)
        {
            if (!moshes || !pit.Moshing || stumbled > 0f || helping != null || trip != Trip.None || velocity.magnitude < 2f) return;
            float chance = pit.Move == CrowdMove.CirclePit ? 0.007f : 0.002f; // a second
            if (SomebodyUnderfoot()) chance += 0.7f;
            if (Random.value >= chance * (1f + 3f * Drunk) * dt) return;
            stumbled = calm = 0.45f;
            shoveClock = -1f;
            Show(MouthShape.Ooh);
            pit.sounds.Play(PitSounds.Kind.Bump, position, 0.4f);
            Stumble(Random.Range(0.5f, 1.15f));
        }

        // ---- blocking

        // Somebody has picked them. Some see it coming.
        public void Expect(PitPerson who, float chance)
        {
            if (Random.value >= chance) return;
            expecting = who;
            braceWith = Random.value < 0.4f ? Shoulders.Both : Random.value < 0.5f ? Shoulders.Left : Shoulders.Right;
            expectUntil = Time.time + (who is PitPlayer ? 1f : 4f); // nobody stands there all night
        }

        bool Expects()
        {
            if (IsDown || spot != null || trip != Trip.None || carrying != null) return false;
            // They keep an eye on you, too.
            if (moshes && pit.Moshing && Time.time > nextGlance)
            {
                nextGlance = Time.time + Random.Range(1.5f, 2.5f);
                PitPerson you = pit.player;
                if (you.InPit && MoshPit.Flat(you.position - position).magnitude < 2f) Expect(you, pit.BlockDrill ? 0.5f : 0.15f);
            }
            if (expecting == null) return false;
            float distance = MoshPit.Flat(expecting.position - position).magnitude;
            bool stillComing = Time.time < expectUntil && !expecting.IsDown && expecting.Present && (expecting is PitPlayer ? distance < 2f : distance < 4f && ((PitMosher)expecting).target == this);
            if (!stillComing) expecting = null;
            return stillComing && distance < 1.7f;
        }

        void Brace()
        {
            Look(expecting.position - position);
            figure.arms = braceWith == Shoulders.Both ? PitFigure.Arms.Block : PitFigure.Arms.Brace;
            figure.shoulder = braceWith == Shoulders.Left ? -0.7f : braceWith == Shoulders.Right ? 0.7f : 0f;
        }

        void StartShove(PitPerson who)
        {
            target = who;
            shoulder = Shoulders.None;
            shoveClock = 0f;
            shoved = false;
        }

        // Drops whichever shoulder is on their side.
        void StartCheck(PitPerson who)
        {
            StartShove(who);
            float side = Vector3.SignedAngle(Facing, MoshPit.Flat(who.position - position), Vector3.up);
            shoulder = Mathf.Abs(side) < 8f ? Random.value < 0.5f ? Shoulders.Left : Shoulders.Right : side < 0f ? Shoulders.Left : Shoulders.Right;
        }

        void KeepChecking()
        {
            const float longest = 0.45f, follow = 0.18f; // seconds: to get there, and to come out of it
            Vector3 way = MoshPit.Flat(target.position - position);
            figure.arms = PitFigure.Arms.Check;
            figure.shoulder = shoulder == Shoulders.Left ? -1f : 1f;
            if (!shoved)
            {
                Look(way);
                wish = way.normalized * (3.9f * pit.Pace * Mathf.Clamp(Mathf.Sqrt(80f / mass), 0.8f, 1.2f));
                if (!target.IsDown && target.Present && way.magnitude < radius + target.radius + CheckReach)
                {
                    shoved = true;
                    shoveClock = longest - follow;
                    Check(target, shoulder);
                    if (shoveClock < 0f || IsDown) return; // they were ready for it
                }
            }
            if (shoveClock < longest) return;
            shoveClock = -1f;
            target = null;
            rest = Random.Range(0.3f, 1f) / pit.Pace;
        }

        void KeepShoving(float dt)
        {
            const float windUp = 0.13f, push = 0.40f;
            shoveClock += dt;
            if (shoulder != Shoulders.None)
            {
                KeepChecking();
                return;
            }
            Vector3 way = MoshPit.Flat(target.position - position);
            Look(way);
            wish = way.normalized * (shoved ? 0f : 1.8f);
            figure.arms = shoveClock < windUp ? PitFigure.Arms.WindUp : PitFigure.Arms.Push;
            if (!shoved && shoveClock > windUp + 0.05f)
            {
                shoved = true;
                if (!target.IsDown && way.magnitude < radius + target.radius + 0.6f) Shove(target);
            }
            if (shoveClock < push) return;
            shoveClock = -1f;
            target = null;
            rest = Random.Range(0.3f, 1f) / pit.Pace;
        }

        // ---- away from it all

        void HangOut()
        {
            if (Settled)
            {
                wish = Vector3.ClampMagnitude((home - position) * 2f, 0.3f);
                wantYaw = FacingAt(spot);
                figure.arms = Pastime;
                TakeThings();
                if (spot.move == CrowdMove.Chat && figure.gesture > 0.3f) Show(MouthShape.Talk);
                return;
            }
            WalkHome();
        }

        // Around the pit and past everybody who's in the way.
        void WalkHome() => WalkTo(home, 1.5f);

        void WalkTo(Vector3 place, float speed)
        {
            Vector3 way = MoshPit.Flat(place - position);
            float left = way.magnitude;
            Vector3 ahead = way / Mathf.Max(left, 0.01f), aside = new Vector3(ahead.z, 0f, -ahead.x);
            Vector3 toPit = MoshPit.Flat(pit.middle - position);
            float clear = pit.radius + 0.9f, miss = Vector3.Dot(toPit, aside), along = Vector3.Dot(toPit, ahead);
            wish = ahead * speed;
            if (pit.Moshing && along > 0f && along < left && along < clear + 1.5f && Mathf.Abs(miss) < clear)
                wish = (ahead * Mathf.Clamp01(toPit.magnitude - clear) + aside * (miss > 0f ? -1f : 1f)).normalized * speed;
            foreach (PitPerson other in pit.people)
            {
                if (other == this || !other.Present) continue;
                Vector3 between = MoshPit.Flat(other.position - position);
                float gap = between.magnitude - radius - other.radius;
                if (gap > 0.6f || Vector3.Dot(between, ahead) < 0f || between.magnitude > left + 0.1f) continue;
                wish += aside * ((Vector3.Dot(between, aside) > 0f ? -1.6f : 1.6f) * (0.6f - Mathf.Max(0f, gap)));
            }
            wish = Vector3.ClampMagnitude(wish, Mathf.Min(speed, left * 3f + 0.15f));
            Look(left > 0.4f ? wish : spot != null ? Quaternion.Euler(0f, FacingAt(spot), 0f) * Vector3.forward : way);
        }

        // ---- around the pit

        void Watch(float dt)
        {
            Vector3 way = home - position;
            if (roaming || !moshes && way.sqrMagnitude > 1f)
            {
                WalkHome();
                if (Leaving && way.magnitude < 0.5f) pit.Gone(this);
                return;
            }
            bool atHome = way.sqrMagnitude < 0.3f;
            wish = atHome && !moshes ? Vector3.zero : Vector3.ClampMagnitude(way * 1.5f, 1.4f); // no shuffling about over a few centimetres

            if (pit.Moshing && !moshes)
            {
                PitPerson close = pit.SomebodyFallingOut(this);
                if (close != null && rest <= 0f)
                {
                    StartShove(close);
                    return;
                }
                figure.arms = hornsFor > 0f ? PitFigure.Arms.Horns : close != null ? PitFigure.Arms.Guard : PitFigure.Arms.Hang;
            }
            else if (hornsFor > 0f) figure.arms = PitFigure.Arms.Horns;
            if (quiet > FallAsleepAfter - 0.8f) figure.arms = stance; // so nobody sees the switch

            if (atHome) LookAround();
            else Look(way);

            if (hornsFor < -6f && pit.Playing && Random.value < 0.3f * dt)
            {
                hornsFor = Random.Range(2f, 5f);
                Show(MouthShape.Scream);
            }
        }

        // The band, or the pit when there is one close by.
        void LookAround()
        {
            if (spot != null)
            {
                wantYaw = FacingAt(spot);
                return;
            }
            bool closeToPit = (position - pit.middle).sqrMagnitude < (pit.radius + 1.5f) * (pit.radius + 1.5f);
            Look((pit.Moshing && !moshes && closeToPit ? Vector3.Lerp(pit.middle, pit.stage, 0.35f) : pit.stage) - position);
        }

        // You shoved them, and nobody's even playing.
        void GetEven(float dt)
        {
            Vector3 way = MoshPit.Flat(grudge.position - position);
            Look(way);
            Show(MouthShape.Talk);
            grudgeWait -= dt;
            if (grudgeWait > 0f) return;
            wish = way.normalized * 2.5f;
            if (way.magnitude < radius + grudge.radius + 0.4f) StartShove(grudge);
            if (shoveClock < 0f && way.magnitude < 3f && grudgeWait > -4f && !grudge.IsDown) return;
            grudge = null;
        }

        // ---- helping

        public void GoHelp(PitPerson fallen)
        {
            Wake();
            helping = fallen;
            fallen.helper = this;
            pullClock = 0f;
        }

        void StopHelping()
        {
            if (helping != null && helping.helper == this) helping.helper = null;
            helping = null;
        }

        void Help(float dt)
        {
            if (!helping.IsDown || helping.helper != this || pullClock > 3f)
            {
                if (!helping.IsDown) hornsFor = 0.8f;
                StopHelping();
                return;
            }
            Vector3 way = MoshPit.Flat(helping.position - position);
            float close = radius + 0.55f;
            wish = way.normalized * Mathf.Clamp((way.magnitude - close) * 4f, -1f, 3f);
            Look(way);
            if (way.magnitude > close + 0.25f && pullClock <= 0f) return;

            pullClock += dt;
            figure.arms = PitFigure.Arms.Reach;
            // First down to their hand, then up with it.
            Vector3 up = position + way * 0.45f + Vector3.up * (height * 0.62f);
            figure.reachFor = Vector3.Lerp(helping.Hand, up, (pullClock - 0.5f) * 1.8f);
            figure.crouch = 0.35f * Mathf.Clamp01(pullClock * 3f) * Mathf.Clamp01(2.2f - pullClock * 2f);
            if (pullClock > 0.5f) helping.PullUp(this);
        }

        // ---- small things

        // Away from everybody who's close, so the pit doesn't turn into one big hug.
        Vector3 ElbowRoom()
        {
            Vector3 away = Vector3.zero;
            foreach (PitPerson other in pit.active)
            {
                if (other == this || !other.Present || !(other.InPit || other.IsDown)) continue;
                Vector3 way = MoshPit.Flat(position - other.position);
                float distance = way.magnitude;
                if (distance < 1.2f && distance > 0.01f) away += way / distance * (1.2f - distance);
            }
            return Vector3.ClampMagnitude(away * 1.2f, 1.2f);
        }

        // Walk around people on the floor, not over them.
        void AvoidTheFallen()
        {
            foreach (PitPerson other in pit.active)
            {
                if (!other.IsDown || other == helping || other == this) continue;
                Vector3 away = MoshPit.Flat(position - other.position);
                float gap = away.magnitude - radius - 0.4f;
                if (gap < 0.8f) wish += away.normalized * ((0.8f - gap) * 2.5f);
            }
        }

        void KeepTheBeat(float dt)
        {
            if (helping == null) figure.crouch = Mathf.Max(0f, figure.crouch - 3f * dt);
            if (!pit.Playing)
            {
                figure.nod = figure.jump = 0f;
                figure.motion = Groove(HeadLag, 1f);
                return;
            }
            float down = OnTheBeat;
            bool inThePit = moshes && pit.Moshing;
            figure.motion = inThePit || calm > 0f || Busy ? default : Groove(HeadLag, 1f);
            if (spot != null)
            {
                figure.nod = figure.jump = 0f;
                return;
            }
            figure.nod = inThePit ? down * (target != null ? 0.3f : 1f) * pit.Energy : 0f;
            // In the pit you jump: up between the beats, down on them.
            bool jumping = moshes && pit.Moshing && rest > 0f && calm <= 0f && !Busy;
            hop = JumpNow();
            if (calm > 0f || helping != null || trip != Trip.None || carrying != null) hop = 0f;
            bool pogo = hop > 0f || pit.Move == CrowdMove.Jump;
            figure.jump = pogo ? hop : jumping && pit.Move == CrowdMove.Mosh ? 0.13f * (1f - down) * pit.Energy : 0f;
            if (pogo) figure.nod = 0.3f * figure.nod;
            if (hop > 0f) figure.motion = Groove(HeadLag, 0.3f);
        }

        // Heads are down on the beat, like the band's.
        float OnTheBeat => 0.5f + 0.5f * Mathf.Cos((pit.Beat / pit.BeatsPerNod + noddingOff) * 2f * Mathf.PI);

        void Look(Vector3 way)
        {
            if (way.sqrMagnitude > 0.01f) wantYaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        }

        void Show(MouthShape shape)
        {
            if (mouth == null) return;
            mouthFor = 1.6f;
            Curl(0f);
            if (mouth.shape != shape) mouth.Show(shape);
        }
    }
}
