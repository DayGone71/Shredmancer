using System;

namespace Shredmancer.Windmill
{
    // Turns separate key presses into one smooth circling head. Every press pins the head to that
    // point of the circle; between presses it keeps rolling. Stop pressing and it runs down.
    public class HeadWhirl
    {
        double steps;       // where the head is: 4 steps to a circle
        double pinnedStep;  // the last step you hit...
        double pinnedAgo;   // ...and how many steps ago that was
        bool moving;

        public float Turn => (float)(steps / 4.0 - Math.Floor(steps / 4.0)); // 0 = W, 0.25 = D...
        public float Size { get; private set; }

        public void Stop() => moving = false;

        public void Pin(int step)
        {
            pinnedStep = step;
            pinnedAgo = 0;
            if (!moving) steps = step;
            moving = true;
        }

        public void Tick(float deltaTime, double stepSeconds, float momentum)
        {
            double advance = deltaTime / stepSeconds;
            pinnedAgo += advance;
            if (pinnedAgo > 2.5) moving = false;

            if (moving)
            {
                steps += advance;
                // Ease towards where the last press says the head should be, the short way round.
                double gap = pinnedStep + Math.Min(pinnedAgo, 1.25) - steps;
                gap -= 4.0 * Math.Round(gap / 4.0);
                steps += gap * (1.0 - Math.Exp(-deltaTime * 14.0));
            }

            float target = moving ? 0.35f + 0.65f * momentum : 0f;
            Size += (target - Size) * (1f - (float)Math.Exp(-deltaTime * 5.0));
        }
    }
}
