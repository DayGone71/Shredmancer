using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Pit
{
    // Somebody in the crowd: what they want, and how they fall over and get up again.
    //   In the pit:     run at somebody, shove or slam into them, catch your breath, do it again.
    //   Around the pit: nod to the band, throw horns, and shove anyone who falls out back in.
    //   Either way:     somebody's down? Get them up. That's the rule.
    // Those around the pit are asleep until something happens near them: still there, still in the way,
    // but drawn by the StillCrowd and not thinking about anything.
    public class PitMosher : PitPerson
    {
        enum State { Up, Down, Rising }

        PitFigure figure;
        Mouth mouth;
        State state;
        float ring;           // 0..1, their place in the ring of moshers
        Vector3 home;         // where to stand when nothing's going on
        Vector3 wish;         // how fast they want to go, and where
        float wantYaw, turnYaw;

        float rest;           // seconds until the next charge
        float boredom;        // seconds left to reach whoever they're after
        PitPerson target;
        float shoveClock = -1f; // seconds into a shove, or -1
        bool shoved;
        PitPerson grudge;     // somebody shoved them with no music on
        float grudgeWait;
        PitPerson helping;
        float pullClock, helpedClock;
        float downFor, patience;
        float hornsFor, calm, noddingOff, mouthFor;

        bool moshes;          // in the pit, or one of those around it

        StillCrowd still;     // where their simple copy is, if they have one
        int copy;
        float quiet;          // seconds since anything happened to them
        PitFigure.Arms stance;
        const float FallAsleepAfter = 1.5f;

        public bool Moshes => moshes;
        public bool Asleep { get; private set; }
        float pushedUntil;
        public override bool Resting => Asleep && Time.time > pushedUntil;
        public override void Pushed() => pushedUntil = Time.time + 0.5f;
        public bool Watched { get; set; } // you're close enough to see the difference

        public override bool IsDown => state != State.Up;
        public override bool InPit => moshes && !IsDown;
        public override float Roughness => moshes ? 1f : 0.3f;
        public override Vector3 Facing => Quaternion.Euler(0f, turnYaw, 0f) * Vector3.forward;
        public override Vector3 Hand => figure.RightHand;
        public bool Busy => helping != null || shoveClock >= 0f;
        public override bool NeedsHand => state == State.Down;
        public Vector3 Middle => Asleep ? position + Vector3.up * (height * 0.5f) : figure.Hips;

        public void Join(MoshPit pit, WindmillBody body, bool moshes, Vector3 home, float ring, StillCrowd still)
        {
            this.ring = ring;
            this.pit = pit;
            this.moshes = moshes;
            this.home = home;
            position = home;
            height = 1.8f * body.transform.localScale.y;
            bounce = 0.35f + 1.5f * body.bellyDepth;
            mouth = body.GetComponentInChildren<Mouth>();
            turnYaw = wantYaw = Random.Range(-180f, 180f);
            if (!moshes)
            {
                Look(pit.stage - home);
                turnYaw = wantYaw;
                float pick = Random.value;
                stance = pick < 0.12f ? PitFigure.Arms.Horns : pick < 0.24f ? PitFigure.Arms.Guard : PitFigure.Arms.Hang;
            }
            body.transform.SetPositionAndRotation(home, Quaternion.Euler(0f, turnYaw, 0f));
            figure = new PitFigure(body);
            figure.standsStill = !moshes;
            if (!moshes) figure.Stand(stance, home, turnYaw, 0f);
            foreach (HairLocks hair in body.GetComponentsInChildren<HairLocks>()) hair.Restart(); // it remembers where it grew
            foreach (HairStrands hair in body.GetComponentsInChildren<HairStrands>()) hair.Restart();
            if (!moshes && still != null)
            {
                this.still = still;
                copy = still.Add(body.transform, figure.Neck);
            }
            figure.Merge();
            rest = Random.Range(0.2f, 2.5f);
            noddingOff = Random.Range(-0.06f, 0.06f); // nobody nods exactly like the next one
        }

        // ---- waking up and falling asleep

        public void Sleep()
        {
            if (still == null || Asleep) return;
            Asleep = true;
            velocity = Vector3.zero;
            gameObject.SetActive(false);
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
            figure.Stand(stance, position, turnYaw, HeadDown());
        }

        void Dream(float dt)
        {
            velocity = Vector3.zero;
            LookAround();
            turnYaw = Mathf.MoveTowardsAngle(turnYaw, wantYaw, dt * 25f);

            // Pushed out of their spot. If the new one is fine they stay there, if not they walk back.
            if ((position - home).sqrMagnitude < 0.1f) return;
            if ((position - pit.middle).magnitude > pit.radius + radius) home = position;
            else Wake();
        }

        // Nothing to do, nobody near, standing where they belong.
        void GetDrowsy(float dt)
        {
            bool busy = Busy || Watched || grudge != null || calm > 0f || balance < 0.95f || velocity.sqrMagnitude > 0.02f;
            quiet = busy || (position - home).sqrMagnitude > 0.3f ? 0f : quiet + dt;
            if (quiet > FallAsleepAfter) Sleep();
        }

        // ---- getting hit

        public override void Knock(Vector3 change, float violence, PitPerson by)
        {
            if (Asleep && violence < 1f && change.magnitude < 1.2f) return; // they hardly notice
            Wake();
            figure.Hit(change);
            base.Knock(change, moshes ? violence : violence * 0.45f, by); // they stand there to stop people, so they stand firm
            if (IsDown || violence < 1f) return;
            calm = 0.35f; // stagger before doing anything else
            shoveClock = -1f;
            if (!pit.Moshing && by is PitPlayer)
            {
                grudge = by;
                grudgeWait = Random.Range(0.7f, 1.4f);
            }
        }

        protected override void Fall(Vector3 push)
        {
            state = State.Down;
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
            if (state == State.Down) LieThere(dt);
            else
            {
                if (state == State.Rising) GetUp(dt);
                else Think(dt);
                Move(dt);
            }
            figure.yaw = turnYaw;
            figure.Step(dt, position, velocity, pit.area);
            if (still != null && state == State.Up) GetDrowsy(dt);
        }

        public void Draw()
        {
            if (Asleep) Dream(Time.deltaTime);
            if (Asleep) still.Place(copy, position, turnYaw, HeadDown());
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
            hornsFor -= dt;
            boredom -= dt;
            wish = Vector3.zero;
            figure.arms = PitFigure.Arms.Hang;

            if (shoveClock >= 0f) KeepShoving(dt);
            else if (calm > 0f) figure.arms = balance < 0.6f ? PitFigure.Arms.Flail : PitFigure.Arms.Guard;
            else if (helping != null) Help(dt);
            else if (grudge != null) GetEven(dt);
            else if (pit.Moshing && moshes) Mosh();
            else Watch(dt);

            AvoidTheFallen();
            KeepTheBeat(dt);

            // Faces don't stay pulled for long.
            mouthFor -= dt;
            if (mouthFor < 0f) Show(MouthShape.Rest);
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
                Show(Random.value < 0.4f ? MouthShape.Scream : MouthShape.Ah);
            }

            Vector3 way = MoshPit.Flat(target.position - position);
            wish = way.normalized * (3.5f * pit.Pace * Mathf.Clamp(Mathf.Sqrt(80f / mass), 0.8f, 1.2f));
            Look(way);
            if (way.magnitude < radius + target.radius + 0.45f && Vector3.Angle(Facing, way) < 40f)
            {
                if (Random.value < 0.35f) rest = Random.Range(0.4f, 1f); // no hands, just shoulder. They're already flying.
                else StartShove(target);
            }
        }

        void StartShove(PitPerson who)
        {
            target = who;
            shoveClock = 0f;
            shoved = false;
        }

        void KeepShoving(float dt)
        {
            const float windUp = 0.13f, push = 0.40f;
            shoveClock += dt;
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

        // ---- around the pit

        void Watch(float dt)
        {
            Vector3 way = home - position;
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
                return;
            }
            float down = OnTheBeat;
            figure.nod = down * (moshes && target != null ? 0.3f : 1f) * pit.Energy;
            // In the pit you jump: up between the beats, down on them.
            bool jumping = moshes && pit.Moshing && rest > 0f && calm <= 0f && helping == null;
            figure.jump = jumping ? 0.13f * (1f - down) * pit.Energy : 0f;
        }

        // Heads are down on the beat, like the band's.
        float OnTheBeat => 0.5f + 0.5f * Mathf.Cos((pit.Beat / pit.BeatsPerNod + noddingOff) * 2f * Mathf.PI);
        float HeadDown() => pit.Playing ? OnTheBeat * pit.Energy : 0f;

        void Look(Vector3 way)
        {
            if (way.sqrMagnitude > 0.01f) wantYaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        }

        void Show(MouthShape shape)
        {
            if (mouth == null) return;
            mouthFor = 1.6f;
            if (mouth.shape != shape) mouth.Show(shape);
        }
    }
}
