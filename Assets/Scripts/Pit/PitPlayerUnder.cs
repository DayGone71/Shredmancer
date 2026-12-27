using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Pit
{
    // The part of PitPlayer that's underneath: somebody gets passed on to you, and now they're your problem.
    //   A and D      keep the weight over your hands. Too far one way and you both go down
    //   W            push them on, the way you're looking
    //   Space or S   let go and step back. Nobody will thank you for it
    public partial class PitPlayer
    {
        public CrowdSurf Over { get; private set; }
        CrowdSurf hadThem; // passed on already
        float holding;
        bool toldUnder;

        // Arms up in time? They keep an eye on whoever has their guard up, and go around.
        public void TakeOver(CrowdSurf them)
        {
            if (Over != null || them == hadThem || !Present || aloft != Aloft.No || IsDown || hop > 0f || Guarding || Typing || surf != null) return;
            Over = them;
            them.goal = null;
            holding = 0f;
            lean = Random.value < 0.5f ? -0.15f : 0.15f;
            leanSpeed = 0f;
            nextJostle = 0.8f;
            swaySpeed.y += 30f;
            if (!toldUnder) Say("Heads up! A and D to balance them, W to pass them on. Space to let go, if you dare.");
            toldUnder = true;
        }

        void HoldThemUp(float frame, Keyboard kb)
        {
            holding += frame;
            float shift = 0f;
            bool pushes = false, drops = false;
            if (kb != null)
            {
                shift = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
                pushes = kb.wKey.isPressed || kb.upArrowKey.isPressed;
                drops = holding > 0.3f && (kb.spaceKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame);
            }

            // The same pencil on its tip, seen from below.
            Tip(frame, shift, 1f + holding / 12f, Over.Hands < 4 ? 1.4f : 1f);
            Over.steered = pushes;
            if (pushes) Over.heading = Vector3.RotateTowards(Over.heading, Facing, 4f * frame, 0f).normalized;
            Over.pace = pushes ? 1f : 0.28f;
            Over.sideways = Mathf.Clamp(lean, -1f, 1f) * Vector3.Dot(transform.right, Vector3.Cross(Vector3.up, Over.heading));
            var them = (PitMosher)Over.rider;
            them.Tipped = lean * -40f * Vector3.Dot(transform.forward, Over.along);
            player.Carry(BalanceLine());

            if (Mathf.Abs(lean) >= 1f)
            {
                Vector3 off = transform.right * (Mathf.Sign(lean) * 2f);
                Say("Too far. Down you both go.");
                LetThemGo();
                them.Drop(off);
                Fall(off * 0.8f);
            }
            else if (drops)
            {
                Say("You let go and step back. People saw that.");
                LetThemGo();
                them.Drop(Facing * 0.5f);
                push -= Facing * 2.6f;
                velocity = walk + push;
                pit.GetAngry(position);
            }
            else if (!Over.Riding || them.IsDown) LetThemGo();
            else if (Over.DistanceTo(position) > 1.05f)
            {
                Say("Passed on. Nice and easy.");
                LetThemGo();
            }
        }

        void LetThemGo()
        {
            if (Over == null) return;
            hadThem = Over;
            Over.steered = false;
            Over.pace = 1.05f;
            Over.sideways = 0f;
            Over = null;
            lean = leanSpeed = 0f;
            player.PutDown();
        }
    }
}
