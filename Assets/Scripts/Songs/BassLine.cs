using System;
using Shredmancer.Tab;

namespace Shredmancer.Songs
{
    // Writes a simple bass part: the lowest note the guitar plays, an octave down.
    public static class BassLine
    {
        public const string NameEnding = " bass"; // "Black Gate bass" is the part for Black Gate

        public static Riff Follow(Riff guitar)
        {
            var starts = new long[guitar.StepCount];
            for (int step = 0; step < starts.Length; step++) starts[step] = guitar.StartOf(step);
            var bass = new Riff(Instruments.TuningFor(Instruments.Bass), guitar.measures, Riff.DefaultMaxFret, guitar.beatsPerMeasure, starts)
            {
                instrument = Instruments.Bass, genre = guitar.genre, tempo = guitar.tempo, ampOn = false, imported = guitar.imported
            };

            int followed = -1; // the guitar string whose note is being doubled
            for (int step = 0; step < guitar.StepCount; step++)
            {
                int lowest = -1;
                for (int s = 0; s < guitar.StringCount; s++)
                {
                    TabCell cell = guitar.Get(s, step);
                    if (cell.type == CellType.Fret && (lowest < 0 || guitar.GetPitch(s, cell.fret) < guitar.GetPitch(lowest, guitar.Get(lowest, step).fret)))
                        lowest = s;
                }

                if (lowest >= 0)
                {
                    PutNote(bass, step, guitar.GetPitch(lowest, guitar.Get(lowest, step).fret) - 12);
                    followed = lowest;
                }
                else if (followed >= 0 && guitar.Get(followed, step).type == CellType.Link) Hold(bass, step);
                else followed = -1;
            }
            return bass;
        }

        static void PutNote(Riff bass, int step, int pitch)
        {
            int lowString = bass.StringCount - 1;
            while (pitch < bass.tuning[lowString]) pitch += 12;
            // The thinnest string that goes low enough keeps the hand near the nut.
            int s = 0;
            while (pitch < bass.tuning[s]) s++;
            bass.SetFret(s, step, Math.Min(pitch - bass.tuning[s], bass.maxFret));
        }

        static void Hold(Riff bass, int step)
        {
            for (int s = 0; s < bass.StringCount; s++)
                if (bass.Get(s, step - 1).type != CellType.Rest) bass.SetLink(s, step);
        }
    }
}
