using System;
using System.Collections.Generic;
using Shredmancer.Tab;

namespace Shredmancer.Playing
{
    // One key to hold.
    public struct Press
    {
        public int row, column, fret;
    }

    // Everything that sounds at the same moment.
    public class Moment
    {
        public int step;             // from the start of the riff or the song
        public int lengthSteps;      // of the longest note in it
        public int[] strings, pitches;

        public Moment At(int newStep)
        {
            var copy = (Moment)MemberwiseClone();
            copy.step = newStep;
            return copy;
        }
    }

    // A moment you have to play yourself.
    public class Strum : Moment
    {
        public int hand;        // the fret under your first finger, or 0 on Easy
        public bool handMoved;  // since the strum before it
        public Press[] presses; // lowest row first
        public Moment[] extras; // what comes along by itself before the next strum. PlayPiece fills this in.

        public int LowestRow => presses[0].row;
    }

    // Turns a riff into keys to press. No Unity in here.
    //   - Every string has its own row, but when a lower string already needs that row, the note goes one row up.
    //     That makes a power chord two keys, on two rows, and it keeps its shape wherever you play it.
    //   - Notes on the same row and fret are one key, like one finger flat across the strings.
    //   - Your hand sits at a fret, and moves when the riff goes somewhere the keys don't reach.
    //   - On Easy and Normal, fast notes are thinned out. The ones left out still sound if you play the one before.
    //   - Easy is always one key. Z X C A S D go from low to high, and a note keeps its key for the whole riff.
    public class KeyChart
    {
        const double MoveCost = 3.0;     // moving your hand...
        const double StretchCost = 0.3;  // ...against each key beyond the fifth, for every note there
        const double SameKeyCost = 1.0;  // on Easy: two different notes in a row on the same key...
        const double OddKeyCost = 0.05;  // ...against each key away from where a note would sit by its height
        const int EasyRange = 9;         // on Easy: a riff with fewer half steps than this doesn't use the highest keys
        const double FirstFingerCost = 0.01;
        const double UnreachableCost = 100.0;
        const int EasyColumns = 5, NutFrets = 4;
        const double EasyGap = 0.29, NormalGap = 0.17; // seconds between strums at the riff's own tempo

        public readonly Riff riff;
        public readonly PlayLevel level;
        public readonly List<Strum> strums = new List<Strum>();
        public readonly List<Moment> leftOut = new List<Moment>();

        struct Note
        {
            public int row, fret;
        }

        public KeyChart(Riff riff, PlayLevel level)
        {
            this.riff = riff;
            this.level = level;
            var moments = new List<Moment>();
            for (int step = 0; step < riff.StepCount; step++)
            {
                Moment moment = Read(step);
                if (moment != null) moments.Add(moment);
            }
            if (moments.Count == 0) return;
            bool[] kept = Thin(moments);
            for (int i = 0; i < moments.Count; i++)
            {
                Moment moment = moments[i];
                if (kept[i]) strums.Add(new Strum { step = moment.step, lengthSteps = moment.lengthSteps, strings = moment.strings, pitches = moment.pitches });
                else leftOut.Add(moment);
            }

            if (level == PlayLevel.Easy) ChooseEasyKeys();
            else ChooseKeys(strums.ConvertAll(NotesOf));
        }

        Moment Read(int step)
        {
            var strings = new List<int>();
            var pitches = new List<int>();
            int length = 1;
            for (int s = riff.StringCount - 1; s >= 0; s--) // the riff has the thinnest string first
            {
                TabCell cell = riff.Get(s, step);
                if (cell.type != CellType.Fret) continue;
                strings.Add(s);
                pitches.Add(riff.GetPitch(s, cell.fret));
                length = Math.Max(length, riff.GetDurationSteps(s, step));
            }
            return strings.Count == 0 ? null : new Moment { step = step, lengthSteps = length, strings = strings.ToArray(), pitches = pitches.ToArray() };
        }

        // Keeps strums that are far enough apart. The ones on the strongest beats go first.
        bool[] Thin(List<Moment> moments)
        {
            var kept = new bool[moments.Count];
            double gap = level == PlayLevel.Easy ? EasyGap : level == PlayLevel.Normal ? NormalGap : 0.0;
            double stepSeconds = 60.0 / riff.tempo / riff.stepsPerBeat;
            int apart = 1;
            while (apart < riff.stepsPerBeat * 2 && apart * stepSeconds < gap) apart *= 2;

            for (int strength = riff.stepsPerBeat * 4; strength >= 1; strength /= 2)
                for (int i = 0; i < moments.Count; i++)
                {
                    if (kept[i] || moments[i].step % riff.StepsPerMeasure % strength != 0) continue;
                    bool free = true;
                    for (int j = 0; j < moments.Count && free; j++)
                    {
                        if (!kept[j]) continue;
                        int distance = Math.Abs(moments[i].step - moments[j].step);
                        free = Math.Min(distance, riff.StepCount - distance) >= apart; // the riff goes round
                    }
                    kept[i] = free;
                }
            return kept;
        }

        // Which row each note is on, lowest first.
        List<Note> NotesOf(Strum strum)
        {
            var notes = new List<Note>();
            int rowBelow = -1;
            for (int i = 0; i < strum.strings.Length; i++)
            {
                int s = strum.strings[i], fret = strum.pitches[i] - riff.tuning[s];
                int row = FretKeys.HomeRow(level, riff.StringCount - 1 - s);
                if (row == rowBelow && notes[notes.Count - 1].fret == fret) continue; // the same finger
                row = Math.Max(row, rowBelow + 1);
                if (row >= FretKeys.RowsFor(level)) continue; // no rows left: it comes along with the chord
                notes.Add(new Note { row = row, fret = fret });
                rowBelow = row;
            }
            return notes;
        }

        // ---------- From Normal up: real frets ----------

        void ChooseKeys(List<List<Note>> notes)
        {
            int places = Math.Max(1, riff.maxFret);
            int[] hands = Cheapest(notes.Count, places, (i, place) => Effort(notes[i], place + 1));
            for (int i = 0; i < strums.Count; i++)
            {
                strums[i].hand = hands[i] + 1;
                var presses = new List<Press>();
                foreach (Note note in notes[i])
                {
                    int column = FretKeys.ColumnFor(level, note.row, note.fret, strums[i].hand);
                    if (column >= 0) presses.Add(new Press { row = note.row, column = column, fret = note.fret }); // too far apart: it comes along
                }
                strums[i].presses = presses.ToArray();
            }
        }

        double Effort(List<Note> notes, int hand)
        {
            double effort = 0.0;
            int lowest = 0;
            foreach (Note note in notes)
            {
                int column = FretKeys.ColumnFor(level, note.row, note.fret, hand);
                if (note.fret > 0 && (lowest == 0 || note.fret < lowest)) lowest = note.fret;
                effort += column < 0 ? UnreachableCost : Math.Max(0, column - EasyColumns) * StretchCost;
            }
            // When nothing else decides it, stay at the nut for low notes, and put the first finger on the lowest fret higher up.
            if (lowest == 0) return effort;
            int natural = lowest <= NutFrets ? 1 : lowest;
            return effort + Math.Abs(natural - hand) * FirstFingerCost;
        }

        // ---------- Easy: the shape of the tune ----------

        // Shares the riff's pitches out over the six keys, from low to high. It keeps two notes that follow each
        // other on different keys, so you can feel the tune move, and big jumps far apart.
        void ChooseEasyKeys()
        {
            var pitches = new List<int>();
            foreach (Strum strum in strums)
                if (!pitches.Contains(strum.pitches[0])) pitches.Add(strum.pitches[0]);
            pitches.Sort();
            int count = pitches.Count, columns = FretKeys.ColumnsFor(level, 0), keys = columns * FretKeys.RowsFor(level);

            var follows = new int[count, count]; // how often one comes right after the other. The lower one is first.
            for (int i = 0; i < strums.Count; i++)
            {
                int a = pitches.IndexOf(strums[i].pitches[0]), b = pitches.IndexOf(strums[(i + 1) % strums.Count].pitches[0]);
                if (a != b) follows[Math.Min(a, b), Math.Max(a, b)]++;
            }

            // cheapest[k, n]: the lowest n pitches on the lowest k keys. from says how many of them are on the keys before.
            var cheapest = new double[keys + 1, count + 1];
            var from = new int[keys + 1, count + 1];
            for (int n = 1; n <= count; n++) cheapest[0, n] = double.PositiveInfinity;
            double keysPerHalfStep = (keys - 1.0) / Math.Max(EasyRange, pitches[count - 1] - pitches[0]);
            for (int k = 1; k <= keys; k++)
                for (int n = 0; n <= count; n++)
                {
                    cheapest[k, n] = cheapest[k - 1, n]; // nothing on this key
                    from[k, n] = n;
                    double cost = 0.0;
                    for (int low = n - 1; low >= 0; low--)
                    {
                        cost += Math.Abs((pitches[low] - pitches[0]) * keysPerHalfStep - (k - 1)) * OddKeyCost;
                        for (int other = low + 1; other < n; other++) cost += follows[low, other] * SameKeyCost;
                        if (cheapest[k - 1, low] + cost >= cheapest[k, n]) continue;
                        cheapest[k, n] = cheapest[k - 1, low] + cost;
                        from[k, n] = low;
                    }
                }

            var keyOf = new Dictionary<int, int>();
            for (int k = keys, n = count; k > 0; n = from[k, n], k--)
                for (int i = from[k, n]; i < n; i++) keyOf[pitches[i]] = k - 1;
            foreach (Strum strum in strums)
            {
                int key = keyOf[strum.pitches[0]];
                strum.presses = new[] { new Press { row = key / columns, column = key % columns, fret = strum.pitches[0] - riff.tuning[strum.strings[0]] } };
            }
        }

        // ---------- ----------

        // Picks a place for every strum, so that all of them together cost the least. Changing places costs
        // MoveCost.
        static int[] Cheapest(int count, int places, Func<int, int, double> cost)
        {
            var here = new double[count, places];
            for (int i = 0; i < count; i++)
                for (int p = 0; p < places; p++) here[i, p] = cost(i, p);

            var best = new int[count];
            double bestTotal = double.MaxValue;
            var from = new int[count, places];
            // The riff repeats, so going back to where it started counts too. Try every place to start.
            for (int first = 0; first < places; first++)
            {
                var total = new double[places];
                for (int p = 0; p < places; p++) total[p] = p == first ? here[0, p] : double.MaxValue;
                for (int i = 1; i < count; i++)
                {
                    int cheapest = 0;
                    for (int p = 1; p < places; p++)
                        if (total[p] < total[cheapest]) cheapest = p;
                    var next = new double[places];
                    for (int p = 0; p < places; p++)
                    {
                        bool moves = total[cheapest] + MoveCost < total[p];
                        from[i, p] = moves ? cheapest : p;
                        next[p] = (moves ? total[cheapest] + MoveCost : total[p]) + here[i, p];
                    }
                    total = next;
                }
                for (int last = 0; last < places; last++)
                {
                    double whole = total[last] + (last == first ? 0.0 : MoveCost);
                    if (whole >= bestTotal) continue;
                    bestTotal = whole;
                    for (int i = count - 1, p = last; i >= 0; i--)
                    {
                        best[i] = p;
                        p = from[i, p];
                    }
                }
            }
            return best;
        }
    }
}
