using Shredmancer.Room;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Pit
{
    // You, in the crowd. Goes next to RoomPlayer, which still does the walking and looking.
    //   Left click   check with your left shoulder. Right click: with the right. A run-up makes it count
    //   Both         click them together for a two-handed shove
    //   Hold         block with that shoulder, or with both. The other one can still check. Get it up just
    //                before they hit you and they're the one who falls over
    //   Left Shift   hold to run (at something you can use, it's still the look lock).
    //                In a circle pit it also keeps your eyes on the middle: W around, A in, D out
    //   Space        jump. In front of the stage: climb on it. On the edge of it: dive.
    //                On top of the crowd: A and D shift your weight, W and S say where to, Space gets you down
    [RequireComponent(typeof(RoomPlayer), typeof(CharacterController))]
    public partial class PitPlayer : PitPerson
    {
        public Transform leftArm, rightArm; // each a stretched capsule with a fist in it
        public float runSpeed = 1.9f;       // times walking speed

        const float ShoveTime = 0.45f, ShoveLands = 0.10f, Reach = 1.45f;
        const float RiseTime = 0.7f, GiveUpWaiting = 4.5f;
        const float CheckUp = 0.06f;        // seconds until the shoulder is up
        const float CheckLands = 0.02f;     // from then until the lunge is over it hits whoever you run into. Later, and a running one would go through people
        const float CheckAfter = 0.17f;     // seconds to come out of it
        const float Lunge = 1.9f;           // metres per second it adds to how hard you hit
        const float CheckFrom = 0.45f;      // metres between the two of you where your shoulder gets them
        const float TiredBelow = 0.35f;     // of your stamina. Above that you don't notice

        RoomPlayer player;
        CharacterController body;
        Transform leftShoulder, rightShoulder; // only their tops, and only in a check
        Transform neck;     // between the body and the eyes, so a knock can tilt your view without fighting the mouse
        Vector3 eyeHeight;
        Adrenaline rush;
        float walkSpeed;

        // How far a check carries you, on top of where you were going.
        [Header("Shoulder checks (metres)")]
        public float lungeStanding = 0.8f;
        public float lungeWalking = 1.4f;
        public float lungeRunning = 2.5f;
        Vector3 lungeWay;
        float lungeFar, lungeTime = 0.25f, lungeClock = 9f;
        CheckSign sign;

        Vector3 walk, push; // your own feet, and what others do to you
        Vector3 lastPlace;

        float shoveClock = ShoveTime, reachClock = 9f;
        bool landed = true;
        readonly ShoulderKeys buttons = new ShoulderKeys();
        Shoulders hitting = Shoulders.Both; // what the last hit was: one shoulder, or both hands
        float stumbled;
        bool tripping;
        bool down;
        float downFor, rise = 1f, safeFor; // rise: 0 = on the floor, 1 = standing
        Vector2 sway, swaySpeed;           // how far a knock tilts your head: x = to the right, y = forwards (degrees)
        Vector3 fallTowards = Vector3.back;
        bool toldHow, toldCircle;
        float hop, hopSpeed;               // metres off the floor
        float guardLeft, guardRight;       // 0..1, arms up

        public override bool IsDown => down || rise < 0.9f;
        public override bool NeedsHand => down;
        public override bool Present => aloft == Aloft.No && isActiveAndEnabled && player.enabled && transform.position.y < pit.Floor + 0.4f;
        public bool OnStage => aloft != Aloft.Surfing && aloft != Aloft.Lifting && player.enabled && transform.position.y >= pit.Floor + 0.4f;
        public void Say(string line) => player.hud.Say(line);
        public Transform Eyes => player.eyes;
        public bool Typing => player.hud.Panel.IsOpen;
        public override bool InPit => !IsDown && safeFor <= 0f && MoshPit.Flat(position - pit.middle).magnitude < pit.radius;
        public override Vector3 Facing => transform.forward;

        float Breath => Mathf.Clamp01(PitBody.Stamina / TiredBelow);
        protected override float Power => Mathf.Lerp(0.7f, 1.3f, PitBody.Strength) * Mathf.Lerp(0.6f, 1f, Breath);
        protected override float Footing => Mathf.Lerp(0.75f, 1.25f, PitBody.Strength) * Mathf.Lerp(0.8f, 1f, PitBody.Legs) * Mathf.Lerp(1f, 0.75f, PitBody.Drunk);
        public override Vector3 Hand => down ? transform.position + Vector3.up * 0.5f + transform.forward * 0.35f : rightArm.GetChild(0).position;

        void Awake()
        {
            player = GetComponent<RoomPlayer>();
            body = GetComponent<CharacterController>();
            walkSpeed = player.walkSpeed;
            player.runsByItself = false; // in a crowd there's more to it, see Pace
            radius = 0.3f;

            neck = new GameObject("Neck").transform;
            neck.SetParent(transform, false);
            neck.localPosition = eyeHeight = player.eyes.localPosition;
            player.eyes.SetParent(neck, false);
            player.eyes.localPosition = Vector3.zero;
            leftShoulder = MakeShoulder("Left shoulder", leftArm);
            rightShoulder = MakeShoulder("Right shoulder", rightArm);
            rush = player.eyes.gameObject.AddComponent<Adrenaline>();
            sign = CheckSign.Create(transform);
        }

        // The round top of a shoulder in a black shirt. Made of what the arm has: the fist is a ball, the wristband is black.
        static Transform MakeShoulder(string name, Transform arm)
        {
            var shoulder = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            shoulder.GetComponent<MeshFilter>().sharedMesh = arm.GetChild(0).GetComponent<MeshFilter>().sharedMesh;
            var picture = shoulder.GetComponent<MeshRenderer>();
            picture.sharedMaterial = arm.GetChild(arm.childCount - 1).GetComponent<MeshRenderer>().sharedMaterial;
            picture.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shoulder.transform.SetParent(arm.parent, false);
            shoulder.transform.localScale = new Vector3(0.30f, 0.20f, 0.26f);
            shoulder.SetActive(false);
            return shoulder.transform;
        }

        void Start() => lastPlace = transform.position;

        // ---- each frame, called by MoshPit

        public void BeforeSteps(float frame)
        {
            // RoomPlayer has just moved you. That was walking.
            walk = Vector3.ClampMagnitude(MoshPit.Flat(transform.position - lastPlace) / frame, 6f);
            position = MoshPit.Flat(transform.position) + Vector3.up * pit.Floor;
            velocity = walk + push;
            safeFor -= frame;

            Keys(frame);
            OwnFeet(frame);
            LeaveTheFloor(frame);
            ExplainOnce();
            shoveClock += frame;
            reachClock += frame;
            if (!landed) FindOutWhoGetsIt();

            // The head swings on a spring, and wobbles a few times after a hit.
            swaySpeed += (sway * -150f - swaySpeed * 8f) * frame;
            sway += swaySpeed * frame;
            Hop(frame);
            guardLeft = Mathf.MoveTowards(guardLeft, (Braced & Shoulders.Left) != 0 ? 1f : 0f, frame * 9f);
            guardRight = Mathf.MoveTowards(guardRight, (Braced & Shoulders.Right) != 0 ? 1f : 0f, frame * 9f);
            if (down) WaitForAHand(frame);
            else rise = Mathf.MoveTowards(rise, 1f, frame / RiseTime);
        }

        public override void Step(float dt)
        {
            push = (velocity - walk) * Mathf.Exp(-(down ? 6f : 3.2f) * dt);
            velocity = walk + push;
            position += push * dt + LungeStep(dt); // the walking part has already happened
            balance = Mathf.MoveTowards(balance, 1f, dt * 0.45f);
        }

        public void AfterSteps()
        {
            push = velocity - walk;
            if (Present)
            {
                // The tiny bit down keeps the controller on the floor.
                Vector3 move = MoshPit.Flat(position - transform.position) + Vector3.down * 0.005f;
                body.Move(Vector3.ClampMagnitude(move, 0.5f));
            }
            else push = Vector3.zero;
            lastPlace = transform.position;
            MoveHead();
            MoveArms();
            rush.Goal = player.UsingSomething ? 0f : Rush();
            float into = Mathf.Clamp01(lungeClock / lungeTime);
            rush.Wider = 7f * lungeFar / lungeRunning * Mathf.Sin(into * Mathf.PI);
        }

        // Being near a lot of people gets to you, and more so when the music plays. The ones at the bar don't count.
        float Rush()
        {
            float near = 0f;
            foreach (PitMosher person in pit.Crowd)
                if (person.OnTheFloor) near += Mathf.Clamp01((5.5f - MoshPit.Flat(person.position - transform.position).magnitude) / 4f);
            return Mathf.Clamp01(near / 9f) * Mathf.Lerp(0.4f, 1f, pit.Energy);
        }

        void Keys(float frame)
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool hasMouse = Cursor.lockState == CursorLockMode.Locked && !player.hud.Panel.IsOpen;
            bool running = kb != null && kb.leftShiftKey.isPressed;
            // Read by RoomPlayer next frame.
            player.walkSpeed = walkSpeed * (IsDown ? 0f : Pace(running) * Mathf.Lerp(0.5f, 1f, balance) * Mathf.Lerp(0.6f, 1f, PitBody.Legs));
            if (running && Present && !IsDown && walk.magnitude > walkSpeed * 1.2f) PitBody.Tire(0.4f * frame);

            // The click that grabs the mouse isn't a hit, so what's down before you have it doesn't count.
            bool ready = mouse != null && hasMouse && !IsDown;
            if (!ready) buttons.Forget();
            Hit(ready ? buttons.Read(mouse.leftButton.isPressed, mouse.rightButton.isPressed, Time.time) : Shoulders.None);
            Guard(!ready ? Shoulders.None : landed ? buttons.Held : buttons.Held & ~hitting);

            if (kb != null && hasMouse && Present && !IsDown && hop <= 0f && Over == null && kb.spaceKey.wasPressedThisFrame && !NextToStage) hopSpeed = 2.9f;

            bool inCircle = pit.Moshing && pit.Move == CrowdMove.CirclePit && Present && !IsDown
                            && MoshPit.Flat(position - pit.middle).magnitude < pit.radius + 1f;
            if (inCircle && running && !player.UsingSomething) player.LockEyes(pit.CircleMiddle);
            else player.FreeEyes();
        }

        float Pace(bool running)
        {
            if (Braced == Shoulders.Both) return 0.45f;
            float pace = running ? Mathf.Lerp(1.15f, runSpeed, Breath) : 1f;
            return Guarding ? Mathf.Min(pace, 0.8f) : pace; // with one shoulder up you can still get somewhere
        }

        // Starts a check or a shove. The arms do the rest.
        void Hit(Shoulders with)
        {
            if (with == Shoulders.None) return;
            // The second click came right after the first one: make it a shove after all.
            bool both = with == Shoulders.Both && !landed && hitting != Shoulders.Both && shoveClock < ShoveLands;
            if (!both && shoveClock < (hitting == Shoulders.Both ? ShoveTime : lungeTime + CheckAfter)) return;
            hitting = with;
            if (!both) shoveClock = 0f;
            lungeClock = lungeTime;
            landed = false;
            PitBody.Tire(both ? 0.4f : with == Shoulders.Both ? 1f : 0.6f);
            if (with == Shoulders.Both || !Present) return;
            velocity += Facing * (Lunge * Mathf.Lerp(0.6f, 1f, Breath)); // you throw yourself into it
            float side = with == Shoulders.Left ? -1f : 1f;
            StartLunge(side);
            swaySpeed += new Vector2(side * 75f, 45f);
        }

        // Your whole body goes: forwards, a bit to the side of that shoulder, and along with your feet. The faster
        // you were going, the further.
        void StartLunge(float side)
        {
            float pace = walk.magnitude / walkSpeed; // 1 = walking, runSpeed = running
            lungeFar = pace < 1f ? Mathf.Lerp(lungeStanding, lungeWalking, pace) : Mathf.Lerp(lungeWalking, lungeRunning, (pace - 1f) / (runSpeed - 1f));
            lungeFar *= Mathf.Lerp(0.6f, 1f, Breath);
            lungeTime = Mathf.Lerp(0.22f, 0.34f, lungeFar / lungeRunning);
            Vector3 feet = Vector3.ClampMagnitude(walk / walkSpeed, 1f);
            lungeWay = (Facing + transform.right * (side * 0.35f) + feet * 0.6f).normalized;
            lungeClock = 0f;
            sign.Begin(side, lungeFar / lungeRunning, lungeTime);
        }

        // Quick at first, then it runs out. It's over when you hit somebody.
        Vector3 LungeStep(float dt)
        {
            if (lungeClock >= lungeTime || IsDown) return Vector3.zero;
            float from = lungeClock / lungeTime;
            lungeClock += dt;
            float to = Mathf.Min(1f, lungeClock / lungeTime);
            return lungeWay * (lungeFar * (Gone(to) - Gone(from)));

            static float Gone(float share) => share * (1.6f - 0.6f * share);
        }

        void FindOutWhoGetsIt()
        {
            if (hitting == Shoulders.Both)
            {
                if (shoveClock < ShoveLands) return;
                landed = true;
                ShoveWhoeverIsThere();
                return;
            }
            if (shoveClock < CheckLands) return;
            PitPerson hit = Present && !IsDown ? InFrontOf(hitting) : null;
            landed = hit != null || shoveClock > lungeTime + 0.03f;
            if (hit == null) return;
            lungeClock = lungeTime;
            sign.Hit();
            Check(hit, hitting);
            swaySpeed += new Vector2(hitting == Shoulders.Left ? 40f : -40f, -70f); // the jolt
        }

        // The closest one that shoulder can reach.
        PitPerson InFrontOf(Shoulders with)
        {
            PitPerson closest = null;
            float best = float.PositiveInfinity;
            foreach (PitPerson other in pit.people)
            {
                if (other == this || other.IsDown || !other.Present) continue;
                Vector3 way = MoshPit.Flat(other.position - position);
                float gap = way.magnitude - radius - other.radius;
                if (gap > CheckFrom || gap >= best) continue;
                float angle = Vector3.SignedAngle(Facing, way, Vector3.up);
                if (with == Shoulders.Left) angle = -angle;
                if (angle < -25f || angle > 80f) continue;
                closest = other;
                best = gap;
            }
            return closest;
        }

        // ---- your own feet

        // Everybody trips, mostly at a run in a circle pit, and more so when you're nearly out. Walking drunk is in RoomPlayer.
        void OwnFeet(float frame)
        {
            stumbled -= frame;
            if (!Present || IsDown || hop > 0f) return;
            float drunk = 3f * PitBody.Stumbling;
            if (stumbled > 0f || walk.magnitude < walkSpeed * 1.2f) return;
            bool circle = pit.Moshing && pit.Move == CrowdMove.CirclePit && InPit;
            float chance = circle ? 0.02f : 0f; // a second, sober and on good legs
            chance += (circle ? 0.10f : 0.05f) * drunk + (circle ? 0.05f : 0.02f) * (1f - PitBody.Legs);
            if (SomebodyUnderfoot()) chance += 0.8f;
            if (Random.value < chance * frame) Trip();
        }

        // Usually you catch yourself, unless you were off balance already.
        public void Trip(bool forSure = false)
        {
            if (!Present || IsDown) return;
            stumbled = 1.5f;
            swaySpeed.y += 90f;
            pit.sounds.Play(PitSounds.Kind.Bump, position, 0.6f);
            tripping = true;
            Stumble(forSure ? 2f : Random.Range(0.45f, 1.1f) / Footing);
            tripping = false;
        }

        void Hop(float frame)
        {
            if (hop <= 0f && hopSpeed <= 0f) return;
            hop += hopSpeed * frame;
            hopSpeed -= 9.81f * frame;
            if (hop > 0f) return;
            hop = hopSpeed = 0f;
            swaySpeed.y += 25f; // knees
        }

        void ExplainOnce()
        {
            if (!toldCircle && pit.Moshing && pit.Move == CrowdMove.CirclePit && Present && MoshPit.Flat(position - pit.middle).magnitude < pit.radius + 1f)
            {
                toldCircle = true;
                Say("Hold Shift to run the circle. W takes you around, A in, D out.");
            }
            if (toldHow || !pit.Playing || pit.Move != CrowdMove.Mosh || !Present || MoshPit.Flat(position - pit.middle).magnitude > pit.radius + 1.5f) return;
            toldHow = true;
            player.hud.Say("Left click, left shoulder. Right click, right shoulder. Both to shove, hold to block. Shift to run. If somebody's down, get them up.");
        }

        void ShoveWhoeverIsThere()
        {
            if (!Present) return;
            // Everyone within arm's reach and in front of you, so you can clear two at once.
            foreach (PitPerson other in pit.people)
            {
                if (other == this || other.IsDown) continue;
                Vector3 way = MoshPit.Flat(other.position - position);
                if (way.magnitude > Reach + other.radius - 0.3f || Vector3.Angle(Facing, way) > 38f) continue;
                Shove(other);
                swaySpeed.y += 45f;
            }
        }

        public void ReachOut() => reachClock = 0f;

        // ---- getting hit

        public override void Knock(Vector3 change, float violence, PitPerson by)
        {
            if (safeFor > 0f && violence >= 1f) change *= 0.5f;
            Vector3 local = Quaternion.Inverse(transform.rotation) * change;
            swaySpeed += new Vector2(local.x, local.z) * 55f;
            if (!IsDown)
            {
                Shoulders up = by != null && Blocks(by) ? Braced : Shoulders.None;
                PitBody.Knocked(local, (up & Shoulders.Left) != 0, (up & Shoulders.Right) != 0);
            }
            base.Knock(change, safeFor > 0f ? 0f : violence, by);
        }

        protected override void Fall(Vector3 push)
        {
            down = true;
            downFor = 0f;
            rise = 0f;
            LetGoOfTheCrowd();
            fallTowards = push.sqrMagnitude > 0.01f ? transform.InverseTransformDirection(push).normalized : Vector3.back;
            PitBody.HitTheFloor(Mathf.Clamp01(push.magnitude / 5f), tripping);
            pit.Fell(this);
        }

        public override void PullUp(PitPerson by)
        {
            if (!down) return;
            GetUp();
            player.hud.Say("A hand comes down and gets you up. That's the rule.");
        }

        void WaitForAHand(float frame)
        {
            downFor += frame;
            if (downFor > GiveUpWaiting) GetUp();
        }

        void GetUp()
        {
            down = false;
            helper = null;
            balance = 1f;
            safeFor = 2f; // time to find your feet
            stumbled = 2f;
        }

        // ---- what you see

        void MoveHead()
        {
            // Falling is quick with a bounce at the end, getting up is smooth.
            float fallen = down ? Mathf.Min(1f, downFor * downFor * 9f) : 1f - Mathf.SmoothStep(0f, 1f, rise);
            if (down && downFor > 0.33f) fallen -= 0.10f * Mathf.Exp(-(downFor - 0.33f) * 7f) * Mathf.Abs(Mathf.Sin((downFor - 0.33f) * 11f));

            neck.localPosition = eyeHeight + Vector3.up * (hop + above) + Vector3.down * (1.33f * fallen) + fallTowards * (0.25f * fallen)
                                 + new Vector3(sway.x, 0f, sway.y) * 0.004f;
            Vector2 tilt = Vector2.ClampMagnitude(sway, 25f) + new Vector2(fallTowards.x, fallTowards.z * 0.6f) * (62f * fallen);
            neck.localRotation = Quaternion.Euler(tilt.y, 0f, -tilt.x);
            if (aloft == Aloft.Surfing) RollWithTheView();
            if (Over != null) neck.localRotation *= Quaternion.Euler(-24f, 0f, -12f * lean); // chin up
        }

        void MoveArms()
        {
            // Hands up when there's a pit around you, out of the way when there isn't.
            float near = pit.Moshing && Present ? Mathf.Clamp01(pit.radius + 1.2f - MoshPit.Flat(position - pit.middle).magnitude) : 0f;
            if (IsDown) near = 0f;
            bool hands = hitting == Shoulders.Both;
            float barge = hands ? 0f : Mathf.Clamp01(shoveClock / CheckUp) * Mathf.Clamp01((lungeTime + CheckAfter - shoveClock) / 0.16f);
            float out_ = !hands ? 0f : shoveClock < ShoveLands ? shoveClock / ShoveLands : Mathf.Clamp01(1f - (shoveClock - ShoveLands - 0.08f) / (ShoveTime - ShoveLands - 0.08f));
            float reaching = Mathf.Sin(Mathf.Clamp01(reachClock / 0.8f) * Mathf.PI);

            Vector3 rest = Vector3.Lerp(new Vector3(0.24f, -0.75f, 0.25f), new Vector3(0.25f, -0.33f, 0.46f), near);
            if (aloft != Aloft.No || Over != null) rest = ArmsAloft(rest);
            float left = hitting == Shoulders.Left ? barge : 0f, right = hitting == Shoulders.Right ? barge : 0f;
            Arm(leftArm, -1f, guardLeft, left, 0f);
            Arm(rightArm, 1f, guardRight, right, reaching);
            PlaceShoulder(leftShoulder, -1f, left);
            PlaceShoulder(rightShoulder, 1f, right);

            void Arm(Transform arm, float side, float up, float check, float reach)
            {
                // One arm up covers its own side. With both up they cross in front of you, so it can't be mistaken for a shove.
                float together = Mathf.Min(guardLeft, guardRight);
                Vector3 hand = Vector3.Lerp(rest, new Vector3(Mathf.Lerp(0.17f, -0.13f, together), Mathf.Lerp(-0.13f, -0.03f, together), 0.42f + 0.05f * side * together), up);
                hand = Vector3.Lerp(hand, new Vector3(0.13f, -0.17f, 0.74f), out_);
                hand = Vector3.Lerp(hand, new Vector3(0.10f, -0.22f, 0.8f), reach);
                Vector3 elbow = Vector3.Lerp(new Vector3(0.34f, -0.55f, hand.z - 0.30f), new Vector3(0.25f, -0.37f, hand.z - 0.08f), together * (1f - out_));
                hand = Vector3.Lerp(hand, new Vector3(0.24f, -0.80f, 0.15f), check); // tucked in, out of sight
                PlaceArm(arm, new Vector3(side * hand.x, hand.y, hand.z), new Vector3(side * elbow.x, elbow.y, elbow.z));
            }
        }

        // Comes up in the bottom corner of what you see, and only just.
        static void PlaceShoulder(Transform shoulder, float side, float check)
        {
            shoulder.gameObject.SetActive(check > 0f);
            shoulder.localPosition = Vector3.Lerp(new Vector3(side * 0.30f, -0.42f, 0.20f), new Vector3(side * 0.27f, -0.235f, 0.31f), check);
            shoulder.localRotation = Quaternion.Euler(0f, side * -20f, side * 14f);
        }

        // The arm object sits at the hand and points away from the elbow.
        static void PlaceArm(Transform arm, Vector3 hand, Vector3 elbow)
        {
            arm.localPosition = hand;
            arm.localRotation = Quaternion.FromToRotation(Vector3.up, hand - elbow);
        }
    }
}
