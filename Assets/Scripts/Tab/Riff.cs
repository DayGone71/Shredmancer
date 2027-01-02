using System.Collections.Generic;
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
        public int[] tuning;
        public int maxFret;              // how many frets this guitar has

        // The riff is divided into steps, and every step has its own length, like the beats in Guitar Pro. Everything that
        // starts on a step shares its rhythm, and links make a note longer than that. A new measure starts as 16ths.
        // The steps of a riff never change, because the sound reads it while it plays: another rhythm is a new riff
        // (see RhythmEdit). What's on a step can change at any time.
        // While you're writing, a measure can be longer or shorter than the time signature says. Only the tab editor gets
        // to see that (see SongPartStorage.LoadAsWritten). Everything else gets Fitted(), where every measure is full.
        public readonly int beatsPerMeasure; // 4/4
        public readonly int measures;
        public readonly TabCell[] cells;  // flat array: index = stringIndex * StepCount + step
        readonly long[] starts;           // in ticks, for every step, and the end of the riff
        readonly int[] firstSteps;        // of every measure, and the end
        readonly long[] bars;             // where every measure starts in ticks, and the end

        public const int MaxMeasures = 32; // how long a riff can get in the editor

        public int StringCount => tuning.Length;
        public int StepCount => starts.Length - 1;
        public long TicksPerMeasure => beatsPerMeasure * Ticks.PerBeat; // of a full one
        public long TickCount => starts[StepCount];

        // stepStarts: where every step starts, without the end. Every measure needs a step that starts with it.
        // barStarts: where every measure starts, and the end. Without it they're all full.
        public Riff(int[] openStringPitches, int measureCount, int fretCount = DefaultMaxFret, int beats = 4, IList<long> stepStarts = null, IList<long> barStarts = null)
        {
            maxFret = fretCount;
            tuning = (int[])openStringPitches.Clone();
            measures = measureCount;
            beatsPerMeasure = beats;
            bars = new long[measures + 1];
            for (int m = 0; m <= measures; m++) bars[m] = barStarts == null ? m * TicksPerMeasure : barStarts[m];
            long end = bars[measures];
            starts = new long[(stepStarts == null ? (int)(end / Ticks.Sixteenth) : stepStarts.Count) + 1];
            for (int i = 0; i < StepCount; i++) starts[i] = stepStarts == null ? i * Ticks.Sixteenth : stepStarts[i];
            starts[StepCount] = end;

            firstSteps = new int[measures + 1];
            int step = 0;
            for (int m = 0; m <= measures; m++)
            {
                while (step < StepCount && starts[step] < bars[m]) step++;
                firstSteps[m] = step;
                if (starts[step] != bars[m]) throw new System.ArgumentException("A measure has to start with a step.");
            }
            cells = new TabCell[StringCount * StepCount]; // every cell starts as a rest
        }

        // Nothing in it yet, but otherwise like this one.
        public Riff Empty(int measureCount, int beats, IList<long> stepStarts = null, IList<long> barStarts = null) => new Riff(tuning, measureCount, maxFret, beats, stepStarts, barStarts)
        {
            instrument = instrument, tempo = tempo, genre = genre, ampOn = ampOn, imported = imported
        };

        public Riff Copy() => WithMeasures(measures);

        // ---------- Time ----------

        public long StartOf(int step) => starts[step];
        public long LengthOf(int step) => starts[step + 1] - starts[step];
        public double BeatOf(int step) => Ticks.ToBeats(starts[step]);
        public double BeatsOf(int step) => Ticks.ToBeats(LengthOf(step));

        public int FirstStepOf(int measure) => firstSteps[measure];
        public int StepsIn(int measure) => firstSteps[measure + 1] - firstSteps[measure];
        public int MeasureOf(int step)
        {
            int m = (int)System.Math.Min(measures - 1, starts[step] / TicksPerMeasure); // right away the right one if they're all full
            while (step < firstSteps[m]) m--;
            while (m < measures - 1 && step >= firstSteps[m + 1]) m++;
            return m;
        }

        // From the start of its measure.
        public double BeatInMeasure(int step) => Ticks.ToBeats(starts[step] - bars[MeasureOf(step)]);

        // Where every measure starts, and the end.
        public long[] BarStarts => (long[])bars.Clone();

        // How much too long a measure is for the time signature. Less than 0 is too short, 0 is right.
        public long TooLong(int measure) => bars[measure + 1] - bars[measure] - TicksPerMeasure;

        // True if every measure adds up.
        public bool IsComplete
        {
            get
            {
                for (int m = 0; m < measures; m++)
                    if (TooLong(m) != 0) return false;
                return true;
            }
        }

        // For everything that plays riffs in time with something else: a measure that's too long is cut off at its end,
        // and one that's too short ends in silence.
        public Riff Fitted() => IsComplete ? this : WithMeter(beatsPerMeasure);

        // The step that is going on at this time.
        public int StepAt(long tick)
        {
            int low = 0, high = StepCount - 1;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (starts[middle] <= tick) low = middle;
                else high = middle - 1;
            }
            return low;
        }

        public int StepAtBeat(double beat) => StepAt((long)(beat * Ticks.PerBeat + 0.5));

        // True if every step is a 16th.
        public bool IsInSixteenths
        {
            get
            {
                for (int step = 0; step < StepCount; step++)
                    if (LengthOf(step) != Ticks.Sixteenth) return false;
                return true;
            }
        }

        // For whoever thinks in 16ths, like the drummers: every note on the nearest one, or left out if another has it.
        public Riff InSixteenths()
        {
            if (!IsComplete) return Fitted().InSixteenths();
            if (IsInSixteenths) return this;
            Riff even = Empty(measures, beatsPerMeasure);
            var taken = new long[even.StepCount]; // the distance of the note that's there, plus one
            for (int step = 0; step < StepCount; step++)
            {
                int near = System.Math.Min(even.StepCount - 1, (int)((starts[step] + Ticks.Sixteenth / 2) / Ticks.Sixteenth));
                long away = System.Math.Abs(starts[step] - even.starts[near]) + 1;
                for (int s = 0; s < StringCount; s++)
                {
                    if (Get(s, step).type != CellType.Fret || (taken[near] != 0 && taken[near] != away)) continue;
                    taken[near] = away;
                    even.cells[even.Index(s, near)] = Get(s, step);
                    long end = starts[step + GetDurationSteps(s, step)];
                    for (int i = near + 1; i < even.StepCount && even.starts[i] + Ticks.Sixteenth / 2 < end; i++) even.cells[even.Index(s, i)] = TabCell.Linked;
                }
            }
            return even;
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

        // The thinnest string that has a new note on this step, or -1.
        public int FirstNoteOn(int step)
        {
            for (int s = 0; s < StringCount; s++)
                if (Get(s, step).type == CellType.Fret) return s;
            return -1;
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

        // How long a note lasts, in ticks.
        public long GetDuration(int s, int step) => starts[step + GetDurationSteps(s, step)] - starts[step];

        // A copy of this riff with a different length. Extra measures start empty.
        // If longerVersion is given, the extra measures are filled from it. Measures that don't add up stay that way.
        public Riff WithMeasures(int count, Riff longerVersion = null)
        {
            var sources = new (Riff riff, int measure)[count];
            for (int m = 0; m < count; m++)
                sources[m] = m < measures ? (this, m) : longerVersion != null && m < longerVersion.measures ? (longerVersion, m) : (null, 0);
            return Join(sources, beatsPerMeasure, true);
        }

        // A copy of this riff in another time signature. Every measure is cut short or gets silence at the end.
        public Riff WithMeter(int beats)
        {
            var sources = new (Riff riff, int measure)[measures];
            for (int m = 0; m < measures; m++) sources[m] = (this, m);
            return Join(sources, beats);
        }

        // A riff made of these measures, one after the other. Without a riff, a measure is silent.
        // They're all made to fit the time signature, unless they have to stay as they were written.
        public Riff Join(IList<(Riff riff, int measure)> sources, int beats, bool asWritten = false)
        {
            var places = new List<long>();
            var from = new List<(Riff riff, int step)>();
            var newBars = new long[sources.Count + 1];
            for (int m = 0; m < sources.Count; m++)
            {
                (Riff source, int measure) = sources[m];
                long length = beats * Ticks.PerBeat;
                if (asWritten && source != null) length += source.TooLong(measure);
                newBars[m + 1] = newBars[m] + length;
                long at = 0;
                for (int step = source == null ? 0 : source.firstSteps[measure]; source != null && step < source.firstSteps[measure + 1]; step++)
                {
                    long start = source.starts[step] - source.bars[measure];
                    if (start >= length) break;
                    places.Add(newBars[m] + start);
                    from.Add((source, step));
                    at = start + source.LengthOf(step);
                }
                for (; at < length; at += Ticks.Sixteenth)
                {
                    places.Add(newBars[m] + at);
                    from.Add((null, 0));
                }
            }
            Riff joined = Empty(sources.Count, beats, places, newBars);
            for (int i = 0; i < from.Count; i++)
                for (int s = 0; from[i].riff != null && s < System.Math.Min(StringCount, from[i].riff.StringCount); s++)
                    joined.cells[joined.Index(s, i)] = from[i].riff.Get(s, from[i].step);
            return joined;
        }

        public int NoteCount()
        {
            int count = 0;
            foreach (TabCell cell in cells)
                if (cell.type == CellType.Fret) count++;
            return count;
        }

        // ---------- Editing ----------

        public void SetFret(int s, int step, int fret, bool palmMuted = false)
        {
            cells[Index(s, step)] = TabCell.Note(System.Math.Clamp(fret, 0, maxFret), palmMuted);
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

        // Plain-text tab, e.g.  E |---5--L--L--7--|   Long riffs continue on a new row. m = palm muted.
        // If there's more than 16ths in it, the lengths are above it.
        public string ToAsciiTab(int measuresPerRow = 2, int firstMeasure = 0, int lastMeasure = int.MaxValue)
        {
            if (beatsPerMeasure > 4) measuresPerRow = 1; // long measures need the room
            lastMeasure = System.Math.Min(lastMeasure, measures - 1);
            var sb = new StringBuilder();
            for (int m = firstMeasure; m <= lastMeasure; m += measuresPerRow)
            {
                if (m > firstMeasure) sb.AppendLine();
                AppendAsciiRow(sb, firstSteps[m], firstSteps[System.Math.Min(m + measuresPerRow, lastMeasure + 1)]);
            }
            return sb.ToString();
        }

        void AppendAsciiRow(StringBuilder sb, int start, int end)
        {
            var widths = new int[end - start];
            bool even = true;
            for (int step = start; step < end; step++) even &= LengthOf(step) == Ticks.Sixteenth;
            for (int step = start; step < end; step++)
            {
                int width = even ? 2 : NoteLength.Write(LengthOf(step)).Length;
                for (int s = 0; s < StringCount; s++) width = System.Math.Max(width, AsciiCell(s, step).Length);
                widths[step - start] = System.Math.Max(2, width);
            }
            if (!even)
            {
                sb.Append("   ");
                for (int step = start; step < end; step++)
                {
                    sb.Append(NoteLength.Write(LengthOf(step)).PadLeft(widths[step - start])).Append(' ');
                    if (IsLastInMeasure(step)) sb.Append(' ');
                }
                sb.AppendLine();
            }
            for (int s = 0; s < StringCount; s++)
            {
                sb.Append(Instruments.LineLabel(instrument, tuning[s]).PadRight(2)).Append('|');
                for (int step = start; step < end; step++)
                {
                    sb.Append(AsciiCell(s, step).PadLeft(widths[step - start], '-')).Append('-');
                    if (IsLastInMeasure(step)) sb.Append('|');
                }
                sb.AppendLine();
            }
        }

        bool IsLastInMeasure(int step) => step + 1 == firstSteps[MeasureOf(step) + 1];

        string AsciiCell(int s, int step)
        {
            TabCell c = Get(s, step);
            return c.type == CellType.Fret ? (instrument == Instruments.Drums ? "x" : c.fret + (c.palmMuted ? "m" : "")) : c.type == CellType.Link ? "L" : "-";
        }

        public static string NoteName(int midiPitch, bool withOctave = true)
        {
            string name = NoteNames[((midiPitch % 12) + 12) % 12];
            return withOctave ? name + (midiPitch / 12 - 1) : name;
        }

        public int Index(int s, int step) => s * StepCount + step;
    }
}
