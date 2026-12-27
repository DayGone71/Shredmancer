using System;

namespace Shredmancer.Pit
{
    [Flags]
    public enum Shoulders { None = 0, Left = 1, Right = 2, Both = 3 }

    // Turns two mouse buttons into what your shoulders do.
    //   A quick click on one:          a check with that shoulder
    //   Both at (about) the same time: a two-handed shove
    //   Held down:                     blocking, with one shoulder or both. It starts as soon as it can't be a
    //                                  click anymore. Until then nothing moves
    // You can keep one side up and check with the other.
    public class ShoulderKeys
    {
        const float Click = 0.17f;    // seconds: let go before this and it was a click, hold on and it's a block
        const float Together = 0.09f; // two clicks closer together than this are one shove

        readonly float[] since = { -1f, -1f }; // when each button went down, or -1
        readonly bool[] spent = new bool[2];   // it has already been part of something
        Shoulders lastCheck;
        float lastCheckAt = -9f;

        // The ones you're blocking with, since the last Read.
        public Shoulders Held { get; private set; }

        // Call this every frame. Returns the hit that starts now: Left or Right for a check, Both for a shove.
        public Shoulders Read(bool left, bool right, float time)
        {
            Shoulders hit = Button(0, left, time) | Button(1, right, time);
            Held = (IsHeld(0, time) ? Shoulders.Left : 0) | (IsHeld(1, time) ? Shoulders.Right : 0);
            if (hit == Shoulders.None) return hit;
            // The other one was a moment ago. Then it was meant to be one shove.
            if (lastCheck != Shoulders.None && lastCheck != hit && time - lastCheckAt < Together) hit = Shoulders.Both;
            lastCheck = hit == Shoulders.Both ? Shoulders.None : hit;
            lastCheckAt = time;
            return hit;
        }

        bool IsHeld(int side, float time) => since[side] >= 0f && !spent[side] && time - since[side] >= Click;

        Shoulders Button(int side, bool down, float time)
        {
            if (down)
            {
                if (since[side] < 0f) since[side] = time;
                return Shoulders.None;
            }
            bool click = since[side] >= 0f && !spent[side] && time - since[side] < Click;
            since[side] = -1f;
            spent[side] = false;
            if (!click) return Shoulders.None;

            int other = 1 - side;
            if (since[other] < 0f || spent[other] || time - since[other] >= Click) return side == 0 ? Shoulders.Left : Shoulders.Right;
            spent[other] = true; // both were down for a moment, so letting go of the second one isn't another hit
            return Shoulders.Both;
        }

        // Buttons that are down now don't count until they've been up.
        public void Forget()
        {
            Held = Shoulders.None;
            for (int side = 0; side < 2; side++)
            {
                since[side] = 0f;
                spent[side] = true;
            }
        }
    }
}
