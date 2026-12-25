using Shredmancer.Room;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Pit
{
    // You, in the crowd. Goes next to RoomPlayer, which still does the walking and looking.
    //   Left click   shove
    //   Right mouse  hold to block. Get it up just before they hit you and they're the one who falls over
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

        RoomPlayer player;
        CharacterController body;
        Transform neck;     // between the body and the eyes, so a knock can tilt your view without fighting the mouse
        Vector3 eyeHeight;
        float walkSpeed;
        Vector3 walk, push; // your own feet, and what others do to you
        Vector3 lastPlace;

        float shoveClock = ShoveTime, reachClock = 9f;
        bool landed = true, hadMouse;
        bool down;
        float downFor, rise = 1f, safeFor; // rise: 0 = on the floor, 1 = standing
        Vector2 sway, swaySpeed;           // how far a knock tilts your head: x = to the right, y = forwards (degrees)
        Vector3 fallTowards = Vector3.back;
        bool toldHow, toldCircle;
        float hop, hopSpeed;               // metres off the floor
        float guard;                       // 0..1, arms up

        public override bool IsDown => down || rise < 0.9f;
        public override bool NeedsHand => down;
        public override bool Present => aloft == Aloft.No && isActiveAndEnabled && player.enabled && transform.position.y < pit.Floor + 0.4f;
        public bool OnStage => aloft != Aloft.Surfing && aloft != Aloft.Lifting && player.enabled && transform.position.y >= pit.Floor + 0.4f;
        public void Say(string line) => player.hud.Say(line);
        public bool Typing => player.hud.Panel.IsOpen;
        public override bool InPit => !IsDown && safeFor <= 0f && MoshPit.Flat(position - pit.middle).magnitude < pit.radius;
        public override Vector3 Facing => transform.forward;
        public override Vector3 Hand => down ? transform.position + Vector3.up * 0.5f + transform.forward * 0.35f : rightArm.GetChild(0).position;

        void Awake()
        {
            player = GetComponent<RoomPlayer>();
            body = GetComponent<CharacterController>();
            walkSpeed = player.walkSpeed;
            radius = 0.3f;

            neck = new GameObject("Neck").transform;
            neck.SetParent(transform, false);
            neck.localPosition = eyeHeight = player.eyes.localPosition;
            player.eyes.SetParent(neck, false);
            player.eyes.localPosition = Vector3.zero;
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

            Keys();
            LeaveTheFloor(frame);
            ExplainOnce();
            shoveClock += frame;
            reachClock += frame;
            if (!landed && shoveClock >= ShoveLands)
            {
                landed = true;
                ShoveWhoeverIsThere();
            }

            // The head swings on a spring, and wobbles a few times after a hit.
            swaySpeed += (sway * -150f - swaySpeed * 8f) * frame;
            sway += swaySpeed * frame;
            Hop(frame);
            guard = Mathf.MoveTowards(guard, Guarding ? 1f : 0f, frame * 9f);
            if (down) WaitForAHand(frame);
            else rise = Mathf.MoveTowards(rise, 1f, frame / RiseTime);
        }

        public override void Step(float dt)
        {
            push = (velocity - walk) * Mathf.Exp(-(down ? 6f : 3.2f) * dt);
            velocity = walk + push;
            position += push * dt; // the walking part has already happened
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
        }

        void Keys()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool hasMouse = Cursor.lockState == CursorLockMode.Locked && !player.hud.Panel.IsOpen;
            bool running = kb != null && kb.leftShiftKey.isPressed;
            // Read by RoomPlayer next frame.
            player.walkSpeed = walkSpeed * (IsDown ? 0f : (Guarding ? 0.45f : running ? runSpeed : 1f) * Mathf.Lerp(0.5f, 1f, balance));

            // The click that grabs the mouse isn't a shove, so you need to have had it already.
            if (mouse != null && hasMouse && hadMouse && !IsDown && shoveClock >= ShoveTime && mouse.leftButton.wasPressedThisFrame)
            {
                shoveClock = 0f;
                landed = false;
            }
            hadMouse = hasMouse;
            Guard(mouse != null && hasMouse && !IsDown && landed && mouse.rightButton.isPressed);

            if (kb != null && hasMouse && Present && !IsDown && hop <= 0f && kb.spaceKey.wasPressedThisFrame && !NextToStage) hopSpeed = 2.9f;

            bool inCircle = pit.Moshing && pit.Move == CrowdMove.CirclePit && Present && !IsDown
                            && MoshPit.Flat(position - pit.middle).magnitude < pit.radius + 1f;
            if (inCircle && running && !player.UsingSomething) player.LockEyes(pit.CircleMiddle);
            else player.FreeEyes();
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
            player.hud.Say("Left click to shove, right mouse to block. Hold Shift to run. If somebody's down, get them up.");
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
            base.Knock(change, safeFor > 0f ? 0f : violence, by);
        }

        protected override void Fall(Vector3 push)
        {
            down = true;
            downFor = 0f;
            rise = 0f;
            LetGoOfTheCrowd();
            fallTowards = push.sqrMagnitude > 0.01f ? transform.InverseTransformDirection(push).normalized : Vector3.back;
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
        }

        void MoveArms()
        {
            // Hands up when there's a pit around you, out of the way when there isn't.
            float near = pit.Moshing && Present ? Mathf.Clamp01(pit.radius + 1.2f - MoshPit.Flat(position - pit.middle).magnitude) : 0f;
            if (IsDown) near = 0f;
            float out_ = shoveClock < ShoveLands ? shoveClock / ShoveLands : Mathf.Clamp01(1f - (shoveClock - ShoveLands - 0.08f) / (ShoveTime - ShoveLands - 0.08f));
            float reaching = Mathf.Sin(Mathf.Clamp01(reachClock / 0.8f) * Mathf.PI);

            Vector3 rest = Vector3.Lerp(new Vector3(0.24f, -0.75f, 0.25f), new Vector3(0.25f, -0.33f, 0.46f), near);
            rest = Vector3.Lerp(rest, new Vector3(0.10f, -0.13f, 0.42f), guard);
            if (aloft != Aloft.No) rest = ArmsAloft(rest);
            Vector3 hand = Vector3.Lerp(rest, new Vector3(0.13f, -0.17f, 0.74f), out_);
            PlaceArm(leftArm, new Vector3(-hand.x, hand.y, hand.z), -1f);
            PlaceArm(rightArm, Vector3.Lerp(hand, new Vector3(0.10f, -0.22f, 0.8f), reaching), 1f);
        }

        // The arm object sits at the hand and points away from the elbow.
        static void PlaceArm(Transform arm, Vector3 hand, float side)
        {
            var elbow = new Vector3(side * 0.34f, -0.55f, hand.z - 0.30f);
            arm.localPosition = hand;
            arm.localRotation = Quaternion.FromToRotation(Vector3.up, hand - elbow);
        }
    }
}
