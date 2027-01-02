using System;
using System.Collections.Generic;
using System.Text;
using Shredmancer.Tab;

namespace Shredmancer.Playing
{
    // The keys of a riff, one text for each 16th, so they're easy to change, compare and save. No Unity in here.
    //   "ZD" = hold Z and D and strum     Covered = comes along with the key before it     NoNote = nothing starts here
    //   "z" or "a", only on Easy = an empty box on that row: hold nothing, just strum. On the other levels the first key
    //   of a row is the open string, so there it's always an empty box.
    // A key covers every note up to the next key.
    public static class ChartKeys
    {
        public const string Covered = ".", NoNote = "-";

        // ---------- From a chart, and back into one ----------

        public static string[] Of(KeyChart chart)
        {
            var keys = new string[chart.riff.StepCount];
            for (int i = 0; i < keys.Length; i++) keys[i] = NoNote;
            foreach (Moment moment in chart.leftOut) keys[moment.step] = Covered;
            foreach (Strum strum in chart.strums) keys[strum.step] = strum.presses.Length == 0 ? Covered : Write(strum.presses, chart.level);
            return keys;
        }

        // Changes an automatic chart so it has these keys.
        public static void Apply(string[] keys, KeyChart chart)
        {
            string[] before = Of(chart);
            var moments = new SortedDictionary<int, Moment>();
            foreach (Moment moment in chart.leftOut) moments[moment.step] = moment;
            foreach (Strum strum in chart.strums) moments[strum.step] = strum;
            chart.strums.Clear();
            chart.leftOut.Clear();

            int hand = 0; // stays where it was until a key needs it somewhere else
            foreach (Moment moment in moments.Values)
            {
                if (moment is Strum known && known.hand > 0) hand = known.hand;
                string wanted = keys[moment.step];
                if (wanted == before[moment.step] && moment is Strum same)
                {
                    chart.strums.Add(same);
                    continue;
                }
                if (IsKey(wanted) && chart.level != PlayLevel.Easy && hand == 0) hand = 1;
                Press[] presses = IsKey(wanted) ? PressesFor(wanted, moment, chart.riff, chart.level, ref hand) : null;
                if (presses == null) chart.leftOut.Add(new Moment { step = moment.step, lengthSteps = moment.lengthSteps, strings = moment.strings, pitches = moment.pitches });
                else chart.strums.Add(new Strum { step = moment.step, lengthSteps = moment.lengthSteps, strings = moment.strings, pitches = moment.pitches, hand = hand, presses = presses });
            }
        }

        public static bool IsKey(string text) => text != Covered && text != NoNote;

        static string Write(Press[] presses, PlayLevel level)
        {
            var text = new StringBuilder();
            foreach (Press press in presses) 
            {
                char key = FretKeys.Names[press.row][press.column];
                text.Append(press.open && press.column == 0 && !FretKeys.FirstKeyIsOpen(level) ? char.ToLowerInvariant(key) : key);
            }
            return text.ToString();
        }

        // The keys play the notes from low to high.
        static Press[] PressesFor(string text, Moment moment, Riff riff, PlayLevel level, ref int hand)
        {
            var presses = new Press[text.Length];
            for (int i = 0; i < text.Length; i++)
            {
                Find(text[i], level, out int row, out int column);
                int note = Math.Min(i, moment.strings.Length - 1);
                presses[i] = new Press { row = row, column = column, fret = moment.pitches[note] - riff.tuning[moment.strings[note]], open = IsOpen(text[i], level) };
            }
            if (level == PlayLevel.Easy) return presses;
            foreach (Press press in presses)
            {
                if (press.column == 0 || press.fret == 0) continue;
                hand = Math.Max(1, press.fret - press.column + 1);
                break;
            }
            return presses;
        }

        // False if this level doesn't have the key.
        public static bool Find(char name, PlayLevel level, out int row, out int column)
        {
            column = -1;
            bool empty = char.IsLower(name);
            if (empty) name = char.ToUpperInvariant(name);
            for (row = 0; row < FretKeys.RowsFor(level); row++)
            {
                column = FretKeys.Names[row].IndexOf(name);
                if (column >= 0) return empty ? column == 0 && !FretKeys.FirstKeyIsOpen(level) : column < FretKeys.ColumnsFor(level, row);
            }
            return false;
        }

        // Whether this is an empty box.
        public static bool IsOpen(char name, PlayLevel level) =>
            char.IsLower(name) || FretKeys.FirstKeyIsOpen(level) && Find(name, level, out _, out int column) && column == 0;

        // For reading, like "open + D".
        public static string InWords(string keys, PlayLevel level) =>
            string.Join(" + ", Array.ConvertAll(keys.ToCharArray(), key => IsOpen(key, level) ? "open" : key.ToString()));

        // ---------- Changing them ----------

        // On Easy: an empty box instead of the key, on the same row. Once more puts it on the other row.
        public static string ToggleOpen(string keys)
        {
            if (!IsKey(keys)) return "z";
            Find(keys[0], PlayLevel.Easy, out int row, out _);
            if (char.IsLower(keys[0])) row = 1 - row;
            return char.ToLowerInvariant(FretKeys.Names[row][0]).ToString();
        }

        // Presses or lets go of one key of a strum. There's one key to a row, and only one in all on Easy.
        // A strum without any keys left is covered.
        public static string Toggle(string keys, char name, PlayLevel level)
        {
            Find(name, level, out int row, out _);
            if (!IsKey(keys)) return name.ToString();
            bool wasDown = keys.IndexOf(name) >= 0;
            if (level == PlayLevel.Easy) return wasDown ? keys : name.ToString();

            var text = new StringBuilder();
            for (int r = 0; r < FretKeys.Rows; r++)
            {
                if (r == row)
                {
                    if (!wasDown) text.Append(name);
                    continue;
                }
                foreach (char key in keys)
                    if (FretKeys.Names[r].IndexOf(key) >= 0) text.Append(key);
            }
            return text.Length == 0 ? Covered : text.ToString();
        }

        // The first step after this one that isn't covered by it, or the end.
        public static int EndOf(string[] keys, int step)
        {
            int end = step + 1;
            while (end < keys.Length && !IsKey(keys[end])) end++;
            return end;
        }

        // The key that a covered note comes along with, or -1 if there's none before it.
        public static int CoveredBy(string[] keys, int step)
        {
            while (step >= 0 && !IsKey(keys[step])) step--;
            return step;
        }

        // ---------- As one line of text ----------

        public static string ToLine(string[] keys, int stepsPerMeasure)
        {
            var line = new StringBuilder();
            for (int i = 0; i < keys.Length; i++)
            {
                if (i > 0) line.Append(i % stepsPerMeasure == 0 ? " | " : " ");
                line.Append(keys[i]);
            }
            return line.ToString();
        }

        public static string[] FromLine(string line) => (line ?? "").Split(new[] { ' ', '|' }, StringSplitOptions.RemoveEmptyEntries);

        // The differences in words, like "measure 2, beat 3.5 (E2 B2): Z -> S".
        public static string[] Describe(string[] automatic, string[] yours, Riff riff)
        {
            var changes = new List<string>();
            for (int i = 0; i < yours.Length; i++)
            {
                if (automatic[i] == yours[i]) continue;
                string was = Name(automatic[i]), now = Name(yours[i]);
                string what = !IsKey(yours[i]) ? $"{was} taken away, comes along with the key before it"
                            : !IsKey(automatic[i]) ? $"{now} added, was left out" : $"{was} -> {now}";
                changes.Add($"{PlaceName(riff, i)} ({NotesAt(riff, i)}): {what}");
            }
            return changes.ToArray();
        }

        static string Name(string keys) => keys.Length == 1 && char.IsLower(keys[0]) ? $"open on {keys.ToUpperInvariant()}'s row" : keys;

        public static string PlaceName(Riff riff, int step)
        {
            int inside = step % riff.StepsPerMeasure;
            string beat = (1.0 + (double)inside / riff.stepsPerBeat).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            return $"measure {step / riff.StepsPerMeasure + 1}, beat {beat}";
        }

        // Lowest first.
        public static string NotesAt(Riff riff, int step)
        {
            var names = new List<string>();
            for (int s = riff.StringCount - 1; s >= 0; s--)
                if (riff.Get(s, step).type == CellType.Fret) names.Add(Riff.NoteName(riff.GetPitch(s, riff.Get(s, step).fret)));
            return string.Join(" ", names);
        }
    }
}
