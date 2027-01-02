using System;

namespace Shredmancer.Playing
{
    // A chart somebody wrote by hand, as it's written to a file. It keeps the automatic chart it started from next
    // to it, so you can always see what was changed.
    // The lines of keys have one entry for each 16th, like the tab:  "Z . . Z | ZD - - ."
    //   letters = the keys to hold, lowest row first     . = a note that comes along with the key before it
    //   - = no note starts here
    [Serializable]
    public class SavedChart
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public string riff;
        public string level;     // one of PlayLevel
        public bool imported;    // the riff is from a tab file
        public string saved;     // when, in universal time
        public int tempo;
        public int stepsPerBeat, beatsPerMeasure, measures;
        public string automatic; // what KeyChart made of it
        public string yours;     // what you made of that
        public string[] changes; // the difference in words, for reading. The game doesn't use it.
        public int[] tuning;     // top line of the tab first
        public string[] tab;     // the riff these keys were written for, like in SongPart
    }
}
