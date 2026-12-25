using System;

namespace Shredmancer.Playing
{
    public enum Harmonic { None, Natural, Pinch }

    // The trick behind both harmonics: hold the harmonic key, strum, then let go of both at the same time.
    public class HarmonicRelease
    {
        const double Together = 0.06; // seconds between the two keys coming up

        Harmonic kind;
        int row, strum;
        double firstRelease;
        bool pickUp, harmonicUp;

        // Gets the kind, the strum it was on, when it happened, and whether it worked.
        public event Action<Harmonic, int, double, bool> Done;

        public bool IsWaiting => kind != Harmonic.None;

        // A strum landed with a harmonic key held. row is the one those keys are on.
        public void Begin(Harmonic harmonic, int onRow, int strumIndex)
        {
            kind = harmonic;
            row = onRow;
            strum = strumIndex;
            pickUp = harmonicUp = false;
        }

        public void PickReleased(int fromRow, double time)
        {
            if (kind == Harmonic.None || fromRow != row || pickUp) return;
            pickUp = true;
            Released(time);
        }

        public void HarmonicReleased(Harmonic harmonic, int fromRow, double time)
        {
            if (kind != harmonic || kind == Harmonic.None || fromRow != row || harmonicUp) return;
            harmonicUp = true;
            Released(time);
        }

        // Call every frame, so letting go of only one of them ends it.
        public void Advance(double time)
        {
            if (kind != Harmonic.None && (pickUp || harmonicUp) && time - firstRelease > Together) Finish(time, false);
        }

        public void Cancel() => kind = Harmonic.None;

        void Released(double time)
        {
            if (pickUp && harmonicUp) Finish(time, time - firstRelease <= Together);
            else firstRelease = time;
        }

        void Finish(double time, bool worked)
        {
            Harmonic was = kind;
            kind = Harmonic.None;
            Done?.Invoke(was, strum, time, worked);
        }
    }
}
