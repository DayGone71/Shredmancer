using System.Text;

namespace Shredmancer.Tab
{
    // The riff is pure data (no Unity code). The tab grid, sheet music, the rhythm
    // highway and MIDI playback are all just different ways of reading it.
    [System.Serializable]
    public class Riff
    {
        public const int DefaultMaxFret = 24;

        // Open-string MIDI pitches, top line of the tab first (Guitar Pro order: string 1 = high e).
        public static readonly int[] EStandard = { 64, 59, 55, 50, 45, 40 }; // E4 B3 G3 D3 A2 E2

        static readonly string[] NoteNames = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };

        // Time signatures to choose from: 7 means 7/4.
        public static readonly int[] Meters = { 2, 3, 4, 5, 6, 7 };

        public const int MinTempo = 40;
        public const int MaxTempo = 300;

        public string instrument = Instruments.Guitar;
        public int tempo = 120;          // beats per minute
        public string genre = Genres.None;
        public bool ampOn = true;        // false = clean guitar
        public bool imported;            // from a tab file, so it's only saved on the player's own computer (see SaveFolder)
        public int stepsPerBeat = 4;     // 16th-note grid
        public int beatsPerMeasure = 4;  // 4/4
        public int measures;
        public int[] tuning;
        public int maxFret;              // how many frets this guitar has
        public TabCell[] cells;          // flat array: index = stringIndex * StepCount + step

        public int StringCount => tuning.Length;
        public int StepsPerMeasure => stepsPerBeat * beatsPerMeasure;
        public int StepCount => StepsPerMeasure * measures;

        public Riff(int[] openStringPitches, int measureCount, int fretCount = DefaultMaxFret)
        {
            maxFret = fretCount;
            tuning = (int[])openStringPitches.Clone();
            measures = measureCount;
            cells = new TabCell[StringCount * StepCount]; // every cell starts as a rest
        }

        // ---------- Reading ----------

        public bool InRange(int s, int step) => s >= 0 && s < StringCount && step >= 0 && step < StepCount;

        public TabCell Get(int s, int step) => cells[Index(s, step)];

        public int GetPitch(int s, int fret) => tuning[s] + fret;

        // A link at this step is valid if, walking left along the string through
        // other links, we reach a fretted note before reaching a rest.
        public bool IsLinkValid(int s, int step)
        {
            for (int i = step - 1; i >= 0; i--)
            {
                CellType t = Get(s, i).type;
                if (t == CellType.Fret) return true;
                if (t == CellType.Rest) return false;
            }
            return false;
        }

        // How many steps a fretted note lasts: itself plus the links right after it.
        public int GetDurationSteps(int s, int step)
        {
            if (Get(s, step).type != CellType.Fret) return 0;
            int length = 1;
            for (int i = step + 1; i < StepCount && Get(s, i).type == CellType.Link; i++) length++;
            return length;
        }

        // True if every string is a rest on this step.
        public bool IsRestColumn(int step)
        {
            for (int s = 0; s < StringCount; s++)
                if (Get(s, step).type != CellType.Rest) return false;
            return true;
        }

        public bool HasNotes()
        {
            foreach (TabCell cell in cells)
                if (cell.type == CellType.Fret) return true;
            return false;
        }

        // The closest fretted note before this step on this string, or -1 if there isn't one.
        public int FindNoteBefore(int s, int step)
        {
            for (int i = step - 1; i >= 0; i--)
                if (Get(s, i).type == CellType.Fret) return i;
            return -1;
        }

        // A copy of this riff with a different length. Extra measures start empty.
        // If longerVersion is given, the extra measures are filled from it.
        public Riff WithMeasures(int count, Riff longerVersion = null)
        {
            var copy = new Riff(tuning, count, maxFret)
            {
                instrument = instrument,
                tempo = tempo,
                genre = genre,
                ampOn = ampOn,
                imported = imported,
                stepsPerBeat = stepsPerBeat,
                beatsPerMeasure = beatsPerMeasure
            };
            copy.cells = new TabCell[copy.StringCount * copy.StepCount];
            for (int s = 0; s < StringCount; s++)
                for (int step = 0; step < copy.StepCount; step++)
                {
                    Riff source = step < StepCount ? this : longerVersion;
                    if (source != null && source.InRange(s, step)) copy.cells[copy.Index(s, step)] = source.Get(s, step);
                }
            return copy;
        }

        // A copy of this riff in another time signature. Every measure is cut short or gets silence at the end.
        public Riff WithMeter(int beats)
        {
            var copy = WithMeasures(measures);
            copy.beatsPerMeasure = beats;
            copy.cells = new TabCell[copy.StringCount * copy.StepCount];
            int kept = System.Math.Min(StepsPerMeasure, copy.StepsPerMeasure);
            for (int s = 0; s < StringCount; s++)
                for (int measure = 0; measure < measures; measure++)
                    for (int step = 0; step < kept; step++)
                        copy.cells[copy.Index(s, measure * copy.StepsPerMeasure + step)] = Get(s, measure * StepsPerMeasure + step);
            return copy;
        }

        public int NoteCount()
        {
            int count = 0;
            foreach (TabCell cell in cells)
                if (cell.type == CellType.Fret) count++;
            return count;
        }

        // ---------- Editing ----------

        public void SetFret(int s, int step, int fret)
        {
            cells[Index(s, step)] = TabCell.Note(System.Math.Clamp(fret, 0, maxFret));
        }

        // Holds the last note on this string up to and including this step, filling any gap with links.
        // Returns false and changes nothing if there is no earlier note on this string.
        public bool SetLink(int s, int step)
        {
            int note = FindNoteBefore(s, step);
            if (note < 0) return false;
            for (int i = note + 1; i <= step; i++) cells[Index(s, i)] = TabCell.Linked;
            return true;
        }

        public void SetRest(int s, int step) => cells[Index(s, step)] = TabCell.Rest;

        public void SetRestColumn(int step)
        {
            for (int s = 0; s < StringCount; s++) SetRest(s, step);
        }

        // ---------- Debug / helpers ----------

        // Plain-text tab, e.g.  E |---5--L--L--7--|   Long riffs continue on a new row.
        public string ToAsciiTab(int measuresPerRow = 2)
        {
            if (beatsPerMeasure > 4) measuresPerRow = 1; // long measures need the room
            var sb = new StringBuilder();
            int stepsPerRow = measuresPerRow * StepsPerMeasure;
            for (int start = 0; start < StepCount; start += stepsPerRow)
            {
                if (start > 0) sb.AppendLine();
                AppendAsciiRow(sb, start, System.Math.Min(start + stepsPerRow, StepCount));
            }
            return sb.ToString();
        }

        void AppendAsciiRow(StringBuilder sb, int start, int end)
        {
            for (int s = 0; s < StringCount; s++)
            {
                sb.Append(Instruments.LineLabel(instrument, tuning[s]).PadRight(2)).Append('|');
                for (int step = start; step < end; step++)
                {
                    TabCell c = Get(s, step);
                    string t = c.type == CellType.Fret ? (instrument == Instruments.Drums ? "x" : c.fret.ToString())
                             : c.type == CellType.Link ? "L"
                             : "-";
                    sb.Append(t.PadLeft(2, '-')).Append('-');
                    if ((step + 1) % StepsPerMeasure == 0) sb.Append('|');
                }
                sb.AppendLine();
            }
        }

        public static string NoteName(int midiPitch, bool withOctave = true)
        {
            string name = NoteNames[((midiPitch % 12) + 12) % 12];
            return withOctave ? name + (midiPitch / 12 - 1) : name;
        }

        int Index(int s, int step) => s * StepCount + step;
    }
}
