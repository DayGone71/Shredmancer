using System;
using Shredmancer.Tab;

namespace Shredmancer.Music
{
    // What a musician hears in a riff: where the picks land, how heavy each one is, where notes ring and
    // where it goes quiet. Bandmates and the critic listen through this, and so can the crowd and the lights.
    public class RiffReading
    {
        // At or below this pitch (C3) a note sounds like a chug. An octave higher it hardly does.
        const int LowPitch = 48;
        const int LongNote = 4; // in steps, which are 16ths here, whatever the riff is written in

        public readonly string genre;
        public readonly bool ampOn;
        public readonly int stepsPerBeat, stepsPerMeasure, steps;
        public readonly double secondsPerStep;

        public readonly float[] weight;  // 0 = nothing is picked here, 1 = the heaviest pick in the riff
        public readonly bool[] sounding; // something is picked or still ringing

        public readonly double seconds;
        public readonly float picksPerSecond;
        public readonly float quiet;     // the share of the riff that is silent, 0 to 1
        public readonly int picks;

        // True if the guitar hardly ever stops picking 16ths.
        public bool IsRunning => picks >= steps * 0.85f;

        public int Measures => steps / stepsPerMeasure;

        // tempo: how fast it's played here, which can differ from how it was written.
        public RiffReading(Riff riff, int tempo)
        {
            riff = riff.InSixteenths();
            genre = riff.genre;
            ampOn = riff.ampOn;
            stepsPerBeat = DrumPart.StepsPerBeat;
            stepsPerMeasure = riff.beatsPerMeasure * stepsPerBeat;
            steps = riff.StepCount;
            secondsPerStep = 60.0 / tempo / stepsPerBeat;
            seconds = steps * secondsPerStep;

            weight = new float[steps];
            sounding = new bool[steps];
            float changeStandsOut = 1f - ChangeRate(riff); // a new note is news in a chug, but not in an arpeggio
            int previousPitch = -1, silentSteps = 0;
            for (int step = 0; step < steps; step++)
            {
                int strings = 0, lowest = LowestPick(riff, step), longest = 0;
                for (int s = 0; s < riff.StringCount; s++)
                {
                    CellType type = riff.Get(s, step).type;
                    if (type == CellType.Fret)
                    {
                        strings++;
                        longest = Math.Max(longest, riff.GetDurationSteps(s, step));
                    }
                    if (type == CellType.Fret || (type == CellType.Link && riff.IsLinkValid(s, step))) sounding[step] = true;
                }
                if (!sounding[step]) silentSteps++;
                if (strings == 0) continue;

                picks++;
                float heavy = 1f;
                heavy += 0.6f * Math.Min(strings - 1, 2);                    // a chord hits harder than one string
                heavy += 0.35f * (Math.Min(longest, LongNote) - 1);           // you lean on a note you hold
                if (lowest != previousPitch) heavy += 0.7f * changeStandsOut;
                if (step == 0 || !sounding[step - 1]) heavy += 0.4f;         // and to a sound after silence
                if (step % stepsPerBeat == 0) heavy += 0.3f;
                heavy *= 1f - 0.6f * Math.Max(0f, Math.Min(1f, (lowest - LowPitch) / 12f));
                weight[step] = heavy;
                previousPitch = lowest;
            }

            float heaviest = 0f;
            foreach (float w in weight) heaviest = Math.Max(heaviest, w);
            if (heaviest > 0f)
                for (int step = 0; step < steps; step++) weight[step] /= heaviest;

            quiet = silentSteps / (float)steps;
            picksPerSecond = (float)(picks / seconds);
        }

        // The pitch of the lowest note picked on this step, or -1.
        static int LowestPick(Riff riff, int step)
        {
            int lowest = -1;
            for (int s = 0; s < riff.StringCount; s++)
            {
                if (riff.Get(s, step).type != CellType.Fret) continue;
                int pitch = riff.GetPitch(s, riff.Get(s, step).fret);
                if (lowest < 0 || pitch < lowest) lowest = pitch;
            }
            return lowest;
        }

        // How often a pick is a different note from the one before, 0 to 1.
        static float ChangeRate(Riff riff)
        {
            int all = 0, changes = 0, previous = -1;
            for (int step = 0; step < riff.StepCount; step++)
            {
                int pitch = LowestPick(riff, step);
                if (pitch < 0) continue;
                all++;
                if (pitch != previous) changes++;
                previous = pitch;
            }
            return all == 0 ? 0f : changes / (float)all;
        }

        // Drum parts can be longer than the riff. The riff starts over underneath them.
        public float WeightAt(int step) => weight[step % steps];
        public bool SoundsAt(int step) => sounding[step % steps];
    }
}
