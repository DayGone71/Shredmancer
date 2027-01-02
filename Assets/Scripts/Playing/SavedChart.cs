using System;

namespace Shredmancer.Playing
{
    // A chart somebody wrote by hand, as it's written to a file. It keeps the automatic chart it started from next
    // to it, so you can always see what was changed.
    // The lines of keys have one entry for each step, like the tab:  "Z . . Z | ZD - - ."
    //   letters = the keys to hold, lowest row first     . = a note that comes along with the key before it
    //   - = no note starts here
    [Serializable]
    public class SavedChart
    {
        public const int CurrentVersion = 2;
        public const int PlainVersion = 1; // for a riff in 16ths without palm mutes: nothing new in it

        const int MostFrets = 36;

        public int version = PlainVersion;
        public string riff;
        public string level;     // one of PlayLevel
        public bool imported;    // the riff is from a tab file
        public string saved;     // when, in universal time
        public int tempo;
        public int stepsPerBeat, beatsPerMeasure, measures;
        public string rhythm = ""; // the length of every step like in SongPart, or empty for 16ths
        public string automatic; // what KeyChart made of it
        public string yours;     // what you made of that
        public string[] changes; // the difference in words, for reading. The game doesn't use it.
        public int[] tuning;     // top line of the tab first
        public string[] tab;     // the riff these keys were written for, like in SongPart

        // The riff the keys were written for. Throws a FormatException if it's damaged.
        public Shredmancer.Tab.Riff ToRiff() => new Shredmancer.Tab.SongPart
        {
            version = Shredmancer.Tab.SongPart.CurrentVersion, name = riff, tempo = tempo, stepsPerBeat = stepsPerBeat, beatsPerMeasure = beatsPerMeasure,
            measures = measures, rhythm = rhythm, frets = MostFrets, tuning = tuning, strings = tab
        }.ToRiff();
    }
}
