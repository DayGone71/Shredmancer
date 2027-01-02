using System;
using System.Collections.Generic;
using Shredmancer.Tab;
using Shredmancer.Windmill;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Playing
{
    // Your two hands on the guitar: reads the keys, has them judged, and makes the sound. It draws nothing, so the
    // practice screen (GuitarGame) and the stage (LivePerformance) both play exactly the same.
    //   Up to Hard, Up and Down strum. Right held is a pinch harmonic, Left a natural one. The keypad's 0 is
    //            the palm mute.
    //   Expert   Every row has its own natural, strum and pinch key at the end (see FretKeys), Right Ctrl is
    //            the other stroke for alternate picking. Home and End are both the palm mute.
    // A harmonic sounds when you let go of both its keys together.
    public class GuitarHands
    {
        const double DeadSeconds = 0.05, RingOn = 0.15;

        readonly List<InputAction> keys = new List<InputAction>();
        readonly HarmonicRelease harmonics = new HarmonicRelease();
        readonly bool[] naturalHeld = new bool[FretKeys.Rows], pinchHeld = new bool[FretKeys.Rows];
        readonly Metronome metronome;
        readonly StrumPlayer guitar;

        PlayPiece piece;
        PlayLevel level;
        double startDspTime;
        int palms; // how many palm mute keys are down
        bool paused;

        // For whoever shows it. Rows and columns are the ones of FretKeys, other keys have the names of KeyboardPicture.
        public event Action<int, int, bool> FretMoved;
        public event Action<string, bool> OtherMoved;
        public event Action<Hit, int, string> Judged; // like StrumJudge.Judged, right after the sound
        public event Action<string> HarmonicDone;

        public StrumJudge Judge { get; private set; } // null when you're not playing
        public bool Playing => Judge != null;
        public int Harmonics { get; private set; }    // how many you've pulled off

        public GuitarHands(Metronome metronome, StrumPlayer guitar)
        {
            this.metronome = metronome;
            this.guitar = guitar;
            harmonics.Done += HarmonicReleased;
            ListenToKeys();
        }

        public void Enable()
        {
            foreach (InputAction key in keys) key.Enable();
        }

        public void Disable()
        {
            foreach (InputAction key in keys) key.Disable();
        }

        public void Dispose()
        {
            foreach (InputAction key in keys) key.Dispose();
        }

        // The keys mean something else on another level, so it forgets the ones that are down.
        public void SetLevel(PlayLevel wanted)
        {
            level = wanted;
            palms = 0;
            Array.Clear(naturalHeld, 0, naturalHeld.Length);
            Array.Clear(pinchHeld, 0, pinchHeld.Length);
        }

        // ---------- A round ----------

        // Call it before the count-in, and StartsAt when that has begun.
        // grace: see StrumJudge.
        public void Begin(PlayPiece newPiece, AmpSettings amp, float grace = 1f)
        {
            piece = newPiece;
            Judge = new StrumJudge(piece.strums, piece.times, level, grace);
            Judge.Judged += StrumJudged;
            paused = false;
            HoldWhatIsDown(double.NegativeInfinity);
            harmonics.Cancel();
            Harmonics = 0;
            guitar.Load(piece.tuning.Length, amp);
        }

        // The first beat, on Unity's audio clock.
        public void StartsAt(double dspTime) => startDspTime = dspTime;

        // Every frame. now is the metronome's.
        public void Advance(double now)
        {
            if (!Playing || paused) return;
            Judge.Advance(now);
            harmonics.Advance(now);
        }

        // Everything stands still, the audio clock too. Keys don't count until it goes on.
        public bool Paused
        {
            get => paused;
            set
            {
                if (paused == value) return;
                paused = value;
                if (!paused && Playing) HoldWhatIsDown(metronome.Now);
            }
        }

        public void Stop()
        {
            guitar.Stop();
            Judge = null;
            harmonics.Cancel();
        }

        // Fingers that are already on a key count.
        void HoldWhatIsDown(double time)
        {
            for (int row = 0; row < FretKeys.RowsFor(level); row++)
                for (int column = 0; column < FretKeys.ColumnsFor(level, row); column++)
                {
                    bool down = keys[KeyIndex(row, column)].IsPressed();
                    if (down || !double.IsInfinity(time)) Judge.SetFret(row, column, down, time);
                }
        }

        // The key that sounds on a row: the rightmost one that's down, or -1.
        public int Fretted(int row)
        {
            for (int column = FretKeys.ColumnsFor(level, row) - 1; column >= 0; column--)
                if (keys[KeyIndex(row, column)].IsPressed()) return column;
            return -1;
        }

        // The frets are the first keys in the list, row by row.
        static int KeyIndex(int row, int column)
        {
            for (int below = 0; below < row; below++) column += FretKeys.Names[below].Length;
            return column;
        }

        // ---------- The keys ----------

        // Input actions carry the exact moment of each press, not just which frame it was in.
        void ListenToKeys()
        {
            for (int row = 0; row < FretKeys.Rows; row++)
                for (int column = 0; column < FretKeys.Names[row].Length; column++)
                {
                    int r = row, c = column;
                    Listen(char.ToLowerInvariant(FretKeys.Names[row][column]).ToString(), (down, time) => Fret(r, c, down, time));
                }

            for (int row = 0; row < FretKeys.Rows; row++)
            {
                int r = row;
                Listen(FretKeys.NaturalPaths[row], (down, time) => { if (Is(PlayLevel.Expert)) HoldHarmonic(Harmonic.Natural, r, "natural" + r, down, time); });
                Listen(FretKeys.PinchPaths[row], (down, time) => { if (Is(PlayLevel.Expert)) HoldHarmonic(Harmonic.Pinch, r, "pinch" + r, down, time); });
                Listen(FretKeys.StrumPaths[row], (down, time) => { if (Is(PlayLevel.Expert)) Pick(r, false, "strum" + r, down, time); });
            }
            Listen("rightCtrl", (down, time) => { if (Is(PlayLevel.Expert)) Pick(StrumJudge.AnyRow, true, "alternate", down, time); });

            Listen("upArrow", (down, time) => { if (!Is(PlayLevel.Expert)) Pick(StrumJudge.AnyRow, false, "up", down, time); });
            Listen("downArrow", (down, time) => { if (!Is(PlayLevel.Expert)) Pick(StrumJudge.AnyRow, false, "down", down, time); });
            Listen("leftArrow", (down, time) => { if (!Is(PlayLevel.Expert)) HoldHarmonic(Harmonic.Natural, 0, "natural", down, time); });
            Listen("rightArrow", (down, time) => { if (!Is(PlayLevel.Expert)) HoldHarmonic(Harmonic.Pinch, 0, "pinch", down, time); });

            Listen("numpad0", (down, time) => { if (!Is(PlayLevel.Expert)) Palm("keypad0", down); });
            Listen("home", (down, time) => { if (Is(PlayLevel.Expert)) Palm("home", down); });
            Listen("end", (down, time) => { if (Is(PlayLevel.Expert)) Palm("end", down); });
        }

        bool Is(PlayLevel wanted) => level == wanted;

        void Listen(string key, Action<bool, double> changed)
        {
            var action = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/" + key);
            action.performed += press => changed(true, press.time);
            action.canceled += release => changed(false, release.time);
            keys.Add(action);
        }

        void Fret(int row, int column, bool down, double time)
        {
            if (column >= FretKeys.ColumnsFor(level, row)) return; // not used on this level
            FretMoved?.Invoke(row, column, down);
            if (Playing && !paused) Judge.SetFret(row, column, down, metronome.TimeOf(time));
        }

        void Palm(string key, bool down)
        {
            palms = Mathf.Max(0, palms + (down ? 1 : -1));
            OtherMoved?.Invoke(key, down);
        }

        void HoldHarmonic(Harmonic kind, int row, string key, bool down, double time)
        {
            (kind == Harmonic.Pinch ? pinchHeld : naturalHeld)[row] = down;
            OtherMoved?.Invoke(key, down);
            if (!down && Playing && !paused) harmonics.HarmonicReleased(kind, row, metronome.TimeOf(time));
        }

        void Pick(int row, bool isUp, string key, bool down, double time)
        {
            OtherMoved?.Invoke(key, down);
            if (!Playing || paused) return;
            double now = metronome.TimeOf(time);
            if (down)
            {
                harmonics.Cancel(); // picking again ends the one before
                Judge.Pick(row, isUp, now);
            }
            else harmonics.PickReleased(Is(PlayLevel.Expert) ? row : 0, now);
        }

        // ---------- What a strum does ----------

        void StrumJudged(Hit hit, int index, string reason)
        {
            if (hit == Hit.WrongKey)
            {
                Strum closest = piece.strums[index >= 0 ? index : Mathf.Min(Judge.Next, piece.strums.Count - 1)];
                guitar.Play(0.0, DeadSeconds, closest.strings, closest.pitches, Touch.Dead);
                // The fast notes that come along are dead too, so you still hear the rhythm.
                if (index >= 0)
                    foreach (Moment extra in closest.extras) Sound(extra, Touch.Dead, 0.0);
            }
            else if (hit != Hit.Missed) Sound(index); // silence is how you hear a miss
            Judged?.Invoke(hit, index, reason);
        }

        void Sound(int index)
        {
            Strum strum = piece.strums[index];
            guitar.AmpOn = piece.MeasureOf(strum.step).amp;
            int row = Is(PlayLevel.Expert) ? strum.LowestRow : 0;
            Harmonic harmonic = pinchHeld[row] ? Harmonic.Pinch : naturalHeld[row] ? Harmonic.Natural : Harmonic.None;
            if (harmonic != Harmonic.None) harmonics.Begin(harmonic, row, index);
            Touch touch = palms > 0 ? Touch.Palm : Touch.Open;
            // A little early still sounds right on the beat. Late sounds right away.
            Sound(strum, harmonic != Harmonic.None ? Touch.Choked : touch, strum.extras.Length == 0 ? RingOnAfter(strum, index) : 0.0);
            for (int i = 0; i < strum.extras.Length; i++) // the fast notes this level leaves out
                Sound(strum.extras[i], touch, i == strum.extras.Length - 1 ? RingOnAfter(strum.extras[i], index) : 0.0);
        }

        // If the next strum is written right after it, a note rings until you play that one. It can't take forever.
        double RingOnAfter(Moment moment, int index) =>
            index + 1 < piece.strums.Count && piece.times[index + 1] <= piece.TimeOf(moment.step) + piece.LengthOf(moment) + 0.0001 ? RingOn : 0.0;

        void Sound(Moment moment, Touch touch, double ringOn) =>
            guitar.Play(startDspTime + piece.TimeOf(moment.step), piece.LengthOf(moment), moment.strings, moment.pitches,
                touch == Touch.Open && moment.palmMuted ? Touch.Palm : touch, ringOn); // written palm mutes come by themselves

        void HarmonicReleased(Harmonic kind, int index, double time, bool worked)
        {
            if (!Playing) return;
            HarmonicDone?.Invoke(!worked ? "let go of both keys together" : kind == Harmonic.Pinch ? "PINCH HARMONIC" : "NATURAL HARMONIC");
            if (!worked) return;
            Harmonics++;

            Strum strum = piece.strums[index];
            var pitches = new int[strum.pitches.Length];
            for (int i = 0; i < pitches.Length; i++) pitches[i] = HarmonicPitch(kind, strum.strings[i], strum.pitches[i]);
            double left = piece.times[index] + piece.LengthOf(strum) - time;
            guitar.Play(0.0, Math.Max(0.5, left), strum.strings, pitches, Touch.Harmonic); // the next strum stops it
        }

        // Where a natural harmonic lives on a real string. Anywhere else it's an octave up, so it still sounds good.
        int HarmonicPitch(Harmonic kind, int s, int pitch)
        {
            if (kind == Harmonic.Pinch) return pitch + 24;
            int open = piece.tuning[s];
            switch (pitch - open)
            {
                case 12: return open + 12;
                case 7: return open + 19;
                case 5: return open + 24;
                default: return pitch + 12;
            }
        }
    }
}
