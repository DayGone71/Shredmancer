using System;
using Shredmancer.Tab;

namespace Shredmancer.Music
{
    // A drum part in a form that's quick to write and judge: for every step, one bit per piece of the kit.
    public class DrumPart
    {
        // In the same order as the lines of a drum tab.
        public const int Crash = 0, Ride = 1, OpenHat = 2, ClosedHat = 3, HighTom = 4, MidTom = 5, FloorTom = 6, Snare = 7, Kick = 8;
        public const int StepsPerBeat = 4;
        const int Pieces = 9;
        public const int Cymbals = 1 << Crash | 1 << Ride | 1 << OpenHat | 1 << ClosedHat;
        public const int Toms = 1 << HighTom | 1 << MidTom | 1 << FloorTom;
        public const int Hands = Cymbals | Toms | 1 << Snare; // everything that isn't played with the feet

        public readonly int stepsPerBeat, stepsPerMeasure;
        public readonly int[] hits;

        public DrumPart(int stepsPerBeat, int stepsPerMeasure, int measures)
        {
            this.stepsPerBeat = stepsPerBeat;
            this.stepsPerMeasure = stepsPerMeasure;
            hits = new int[stepsPerMeasure * measures];
        }

        public DrumPart Copy()
        {
            var copy = new DrumPart(stepsPerBeat, stepsPerMeasure, Measures);
            hits.CopyTo(copy.hits, 0);
            return copy;
        }

        public bool SameAs(DrumPart other)
        {
            if (Steps != other.Steps) return false;
            for (int step = 0; step < Steps; step++) if (hits[step] != other.hits[step]) return false;
            return true;
        }

        public int Steps => hits.Length;
        public int Measures => hits.Length / stepsPerMeasure;

        public bool Has(int step, int piece) => (hits[step] & 1 << piece) != 0;
        public bool HasAny(int step, int pieces) => (hits[step] & pieces) != 0;
        public void Add(int step, int piece) => hits[step] |= 1 << piece;
        public void Remove(int step, int pieces) => hits[step] &= ~pieces;

        public static int Count(int bits)
        {
            int count = 0;
            for (; bits != 0; bits &= bits - 1) count++;
            return count;
        }

        // 0 = the same part, 1 = not one hit in common. Cymbals count less, because a groove is its kick and snare.
        public float DifferenceFrom(DrumPart other)
        {
            int length = Math.Max(Steps, other.Steps);
            float same = 0f, all = 0f;
            for (int step = 0; step < length; step++)
            {
                int a = hits[step % Steps], b = other.hits[step % other.Steps];
                same += Count(a & b & ~Cymbals) + 0.3f * Count(a & b & Cymbals);
                all += Count((a | b) & ~Cymbals) + 0.3f * Count((a | b) & Cymbals);
            }
            return all == 0f ? 0f : 1f - same / all;
        }

        public static DrumPart FromRiff(Riff riff)
        {
            riff = riff.InSixteenths(); // the critic and the drummers think in those
            var part = new DrumPart(StepsPerBeat, riff.beatsPerMeasure * StepsPerBeat, riff.measures);
            int[] kit = Instruments.TuningFor(Instruments.Drums);
            for (int s = 0; s < riff.StringCount; s++)
            {
                int piece = Array.IndexOf(kit, riff.tuning[s]);
                if (piece < 0) continue;
                for (int step = 0; step < part.Steps; step++)
                    if (riff.Get(s, step).type == CellType.Fret) part.Add(step, piece);
            }
            return part;
        }

        public Riff ToRiff(int tempo, string genre)
        {
            var riff = new Riff(Instruments.TuningFor(Instruments.Drums), Measures, Riff.DefaultMaxFret, stepsPerMeasure / stepsPerBeat)
            {
                instrument = Instruments.Drums, tempo = tempo, genre = genre, ampOn = false
            };
            for (int step = 0; step < Steps; step++)
                for (int piece = 0; piece < Pieces; piece++)
                    if (Has(step, piece)) riff.SetFret(piece, step, 0);
            return riff;
        }
    }
}
