using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Pit
{
    // The part of PitPlayer that leaves the floor: climbing on stage, diving off it, and crowdsurfing.
    public partial class PitPlayer
    {
        enum Aloft { No, Climbing, Diving, Lifting, Surfing, SettingDown }

        const float ClimbTime = 0.8f, EdgeForDive = 1.5f; // metres from the front of the stage
        const float LyingEyes = 0.26f;                    // above the hands that carry you

        Aloft aloft;
        float aloftClock;
        float above;             // metres your eyes are higher than when you stand here
        Vector3 climbFrom, climbTo, diveSpeed;
        CrowdSurf surf;
        bool wantsDown, toldClimb, toldDive, toldSurf;
        float bestRide;

        // Balance. 0 = flat on your back, 1 = over the edge on the right.
        [Header("Crowdsurfing")]
        public float tipping = 2.0f;     // how fast you tip further once you're tipping
        public float shifting = 4.2f;    // how much A and D do about it
        public float jostling = 0.75f;   // how hard the hands under you push
        float lean, leanSpeed, nextJostle;

        bool NextToStage => Present && !IsDown && hop <= 0f && transform.position.z < pit.deck.yMax + 0.95f && transform.position.z > pit.deck.yMax
                            && transform.position.x > pit.deck.xMin && transform.position.x < pit.deck.xMax && Facing.z < -0.5f;

        bool OnTheEdge => OnStage && aloft == Aloft.No && pit.deck.Contains(new Vector2(transform.position.x, transform.position.z))
                          && transform.position.z > pit.deck.yMax - EdgeForDive && Facing.z > 0.4f;

        // They pick you up where you stand. False if you're not on the floor.
        public bool AskForLift()
        {
            if (!Present || IsDown) return false;
            Say("They're coming. Space if you change your mind.");
            StopWaiting();
            surf = pit.StartSurf(this, position);
            Begin(Aloft.Lifting);
            return true;
        }

        void Begin(Aloft what)
        {
            aloft = what;
            aloftClock = 0f;
            if (what == Aloft.No) player.PutDown();
            else player.Carry("");
        }

        void LeaveTheFloor(float frame)
        {
            Keyboard kb = Keyboard.current;
            bool canPress = kb != null && Cursor.lockState == CursorLockMode.Locked && !Typing;
            bool space = canPress && kb.spaceKey.wasPressedThisFrame;
            aloftClock += frame;
            switch (aloft)
            {
                case Aloft.No when Over != null: HoldThemUp(frame, canPress ? kb : null); break;
                case Aloft.No: OnYourFeet(space); break;
                case Aloft.Climbing: Climb(); break;
                case Aloft.Diving: Dive(frame); break;
                case Aloft.Lifting: WaitForLift(space); break;
                case Aloft.Surfing: Surf(frame, canPress ? kb : null, space); break;
                case Aloft.SettingDown: ComeDown(frame); break;
            }
        }

        void OnYourFeet(bool space)
        {
            above = Mathf.MoveTowards(above, 0f, Time.deltaTime * 6f); // after falling through
            if (NextToStage)
            {
                if (!toldClimb) Say("Space to climb up.");
                toldClimb = true;
                if (space) StartClimbing();
                return;
            }
            if (!OnTheEdge)
            {
                StopWaiting();
                return;
            }

            // They've seen you looking, and hands go up.
            if (!toldDive) Say("Hands go up down there. Space to dive.");
            toldDive = true;
            Vector3 landing = transform.position + MoshPit.Flat(Facing).normalized * 2.4f;
            landing.z = Mathf.Max(landing.z, pit.deck.yMax + 1.3f);
            if (surf == null) surf = pit.StartSurf(this, landing);
            surf.position = MoshPit.Flat(landing) + Vector3.up * pit.Floor;
            surf.along = MoshPit.Flat(Facing).normalized;
            if (!space) return;
            // The controller would bump into the edge, so it sits this one out.
            body.enabled = false;
            diveSpeed = MoshPit.Flat(landing - transform.position) / 0.62f + Vector3.up * 2.3f;
            Begin(Aloft.Diving);
        }

        void StopWaiting()
        {
            if (surf != null) pit.EndSurf(surf);
            surf = null;
        }

        void StartClimbing()
        {
            body.enabled = false;
            climbFrom = transform.position;
            climbTo = new Vector3(pit.WayUp(climbFrom.x), pit.Floor + pit.deckHeight + 0.03f, pit.deck.yMax - 0.45f);
            Begin(Aloft.Climbing);
        }

        void Climb()
        {
            float t = Mathf.Clamp01(aloftClock / ClimbTime);
            Vector3 flat = Vector3.Lerp(MoshPit.Flat(climbFrom), MoshPit.Flat(climbTo), Mathf.SmoothStep(0f, 1f, t * 1.6f - 0.6f));
            transform.position = flat + Vector3.up * Mathf.Lerp(climbFrom.y, climbTo.y, Mathf.SmoothStep(0f, 1f, t * 1.4f));
            above = -0.28f * Mathf.Sin(Mathf.PI * t); // it's a push-up, really
            if (t < 1f) return;
            above = 0f;
            body.enabled = true;
            Begin(Aloft.No);
        }

        void Dive(float frame)
        {
            transform.position += diveSpeed * frame;
            diveSpeed += Vector3.down * (9.81f * frame);
            if (diveSpeed.y > 0f) return;
            float eyes = transform.position.y + eyeHeight.y;
            bool there = eyes < surf.height + LyingEyes;
            if (there && surf.Hands >= 2 && MoshPit.Flat(transform.position - surf.position).magnitude < 1.4f)
            {
                // From here on your feet stay on the floor as far as the controller knows, and only your eyes are up there.
                above = eyes - pit.Floor - eyeHeight.y;
                Land();
                surf.position = transform.position;
                surf.heading = MoshPit.Flat(diveSpeed).normalized;
                surf.Board(surf.height, diveSpeed * 0.5f);
                StartSurfing();
                return;
            }
            if (transform.position.y > pit.Floor + 0.02f) return;
            Vector3 speed = MoshPit.Flat(diveSpeed);
            Land();
            StopWaiting();
            Begin(Aloft.No);
            Say("They stepped aside. It happens to the best.");
            position = transform.position;
            Fall(speed);
        }

        void Land()
        {
            transform.position = MoshPit.Flat(transform.position) + Vector3.up * (pit.Floor + 0.02f);
            body.enabled = true;
        }

        void WaitForLift(bool space)
        {
            surf.position = MoshPit.Flat(transform.position) + Vector3.up * pit.Floor;
            surf.along = Facing;
            bool enough = aloftClock > 0.8f && surf.Hands >= 4 || aloftClock > 4f && surf.Hands >= 2;
            if (enough)
            {
                surf.heading = -Facing;
                surf.Board(pit.Floor + eyeHeight.y - LyingEyes, Vector3.zero);
                StartSurfing();
            }
            else if (space || aloftClock > 8f)
            {
                StopWaiting();
                Begin(Aloft.No);
            }
        }

        void StartSurfing()
        {
            Begin(Aloft.Surfing);
            wantsDown = false;
            lean = Random.value < 0.5f ? -0.12f : 0.12f;
            leanSpeed = 0f;
            nextJostle = 1f;
            if (!toldSurf) Say("Keep your weight over their hands: A and D. W and S say where to. Space to get down.");
            toldSurf = true;
        }

        void Surf(float frame, Keyboard kb, bool space)
        {
            float shift = 0f, there = 0f;
            if (kb != null)
            {
                shift = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
                there = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
            }

            // It gets harder the longer you're up.
            Tip(frame, shift, 1f + surf.time / 30f, surf.Hands < 4 ? 1.5f : 1f);

            // Your weight takes you sideways, as you see it.
            Vector3 look = MoshPit.Flat(transform.forward).normalized;
            surf.steered = there != 0f; // or else the crowd decides
            if (there != 0f) surf.heading = Vector3.RotateTowards(surf.heading, look * there, 1.6f * frame, 0f).normalized;
            surf.sideways = Mathf.Clamp(lean, -1f, 1f) * Vector3.Dot(transform.right, Vector3.Cross(Vector3.up, surf.heading));
            surf.along = Vector3.RotateTowards(surf.along, surf.heading, 0.6f * frame, 0f);

            // The controller walks along underneath, so walls and the bar still stop you.
            body.Move(MoshPit.Flat(surf.position - transform.position) + Vector3.down * 0.005f);
            surf.position = MoshPit.Flat(transform.position) + Vector3.up * pit.Floor;
            float goal = surf.height + LyingEyes - pit.Floor - eyeHeight.y + 0.03f * Mathf.Sin(surf.time * 5.3f);
            above = Mathf.Lerp(above, goal, 1f - Mathf.Exp(-7f * frame));
            player.Carry(BalanceLine());

            if (space) wantsDown = true;
            if (Mathf.Abs(lean) >= 1f || surf.Slipped)
            {
                string why = surf.Slipped ? "You run out of hands" : "Over the edge";
                Vector3 off = transform.right * (Mathf.Sign(lean) * 1.5f) + surf.velocity;
                Report(why);
                Begin(Aloft.No);
                Fall(off);
            }
            else if (wantsDown)
            {
                Report("They put you back on your feet");
                StopWaiting();
                Begin(Aloft.SettingDown);
            }
        }

        // A pencil on its tip, with hands pushing at it.
        void Tip(float frame, float shift, float tired, float shaky)
        {
            nextJostle -= frame;
            if (nextJostle <= 0f)
            {
                nextJostle = Random.Range(0.7f, 1.5f) / tired;
                leanSpeed += Random.Range(-1f, 1f) * jostling * tired * shaky;
            }
            leanSpeed += (lean * tipping + shift * shifting - leanSpeed * 1.3f) * frame;
            lean += leanSpeed * frame;
        }

        void Report(string what)
        {
            float seconds = surf.time;
            string best = seconds <= bestRide ? $" Best tonight: {bestRide:0}." : bestRide > 0f ? " That's your best tonight." : "";
            bestRide = Mathf.Max(bestRide, seconds);
            Say($"{what} after {seconds:0} seconds.{best}");
        }

        void ComeDown(float frame)
        {
            lean = Mathf.MoveTowards(lean, 0f, frame * 2f);
            above = Mathf.MoveTowards(above, 0f, frame * 0.8f);
            if (above <= 0f && aloftClock > 0.4f) Begin(Aloft.No);
        }

        // The crowd loses you, or you were waiting for them.
        void LetGoOfTheCrowd()
        {
            StopWaiting();
            LetThemGo();
            if (!body.enabled) Land();
            lean = leanSpeed = 0f;
            if (aloft != Aloft.No) Begin(Aloft.No);
        }

        // A little level: the O is you, and it shouldn't get to the ends.
        string BalanceLine()
        {
            const int side = 9;
            int at = Mathf.Clamp(Mathf.RoundToInt(lean * side), -side, side);
            var line = new System.Text.StringBuilder("A  [");
            for (int i = -side; i <= side; i++) line.Append(i == at ? "<b>O</b>" : i == 0 ? "|" : "-");
            line.Append("]  D");
            string colour = Mathf.Abs(lean) > 0.65f ? "#FF5533" : Mathf.Abs(lean) > 0.35f ? "#FFC04D" : "#FFFFFF";
            return $"<mspace=0.6em><color={colour}>{line}</color></mspace>";
        }

        // Tipping over looks the same whichever way you look.
        void RollWithTheView() => neck.localRotation *= Quaternion.Euler(-6f, 0f, -34f * lean);

        // Up in the air on both sides, or on the edge of the stage.
        Vector3 ArmsAloft(Vector3 rest)
        {
            if (Over != null) return new Vector3(0.24f, 0.30f + 0.02f * Mathf.Sin(Time.time * 7f), 0.42f);
            if (aloft == Aloft.Climbing) return new Vector3(0.26f, -0.45f, 0.5f);
            return new Vector3(0.36f, -0.05f + 0.05f * Mathf.Sin(Time.time * 4f), 0.55f);
        }
    }
}
