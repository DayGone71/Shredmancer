using System;

namespace Shredmancer.Tab
{
    // The instruments a riff can be written for. A bass part is a riff on four strings. A drum part is a
    // riff where every "string" is one piece of the kit, and a note on it (always fret 0) is a hit.
    public static class Instruments
    {
        public const string Guitar = "Guitar";
        public const string Bass = "Bass";
        public const string Drums = "Drums";

        public static readonly string[] All = { Guitar, Bass, Drums };

        static readonly int[] BassStandard = { 43, 38, 33, 28 }; // G2 D2 A1 E1

        // The kit from top to bottom, as standard MIDI drum numbers.
        public const int Crash = 49, Ride = 51, OpenHat = 46, ClosedHat = 42, HighTom = 48, MidTom = 45, FloorTom = 41, Snare = 38, Kick = 36;
        static readonly int[] Kit = { Crash, Ride, OpenHat, ClosedHat, HighTom, MidTom, FloorTom, Snare, Kick };

        // What each string is tuned to, or which piece of the kit it is. Top line first.
        public static int[] TuningFor(string instrument) =>
            instrument == Bass ? BassStandard : instrument == Drums ? Kit : Riff.EStandard;

        // The short name in front of a line of the tab.
        public static string LineLabel(string instrument, int pitch)
        {
            if (instrument != Drums) return Riff.NoteName(pitch, false);
            switch (pitch)
            {
                case Crash: return "CR";
                case Ride: return "RD";
                case OpenHat: return "OH";
                case ClosedHat: return "HH";
                case HighTom: return "T1";
                case MidTom: return "T2";
                case FloorTom: return "FT";
                case Snare: return "SN";
                case Kick: return "BD";
                default: return "?";
            }
        }

        public static string DrumName(int pitch)
        {
            switch (pitch)
            {
                case Crash: return "Crash";
                case Ride: return "Ride";
                case OpenHat: return "Open hi-hat";
                case ClosedHat: return "Closed hi-hat";
                case HighTom: return "High tom";
                case MidTom: return "Mid tom";
                case FloorTom: return "Floor tom";
                case Snare: return "Snare";
                case Kick: return "Bass drum";
                default: return "Unknown drum";
            }
        }

        // take tells players of the same instrument apart, so two guitars on the same riff don't sound like one.
        public static ITabInstrument CreateSound(string instrument, int stringCount, int sampleRate, int take = 0)
        {
            if (instrument == Drums) return new DrumKitInstrument(sampleRate);
            if (instrument == Bass) return new BassInstrument(stringCount, sampleRate);
            return new PluckedStringInstrument(stringCount, sampleRate, take);
        }

        public static bool IsKnown(string instrument) => Array.IndexOf(All, instrument) >= 0;
    }
}
