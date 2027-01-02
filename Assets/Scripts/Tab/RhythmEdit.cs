using System;
using System.Collections.Generic;

namespace Shredmancer.Tab
{
    // Fits notes into a riff. A new note goes where there was nothing, so the measure stays full: what it doesn't need of
    // that becomes rests, and the other notes of a tuplet are there as rests right away.
    // Changing something that's already there leaves everything around it alone, even if the measure doesn't add up then.
    public static class RhythmEdit
    {
        public class Result
        {
            public Riff riff;        // a new one. The step you changed still has the same number in it.
            public string note = ""; // something the player should know, like that a note was shortened
        }

        // Puts a new note on a string. An empty step takes on the length you picked; a step that already has notes keeps
        // its own, because notes on the same beat share their rhythm. It never pushes out the note after it.
        public static Result AddNote(Riff riff, int s, int step, int fret, bool palmMuted, NoteLength wanted)
        {
            if (riff.Get(s, step).type == CellType.Fret) // only another fret
            {
                riff.SetFret(s, step, fret, riff.Get(s, step).palmMuted);
                return new Result { riff = riff };
            }
            int other = riff.FirstNoteOn(step);
            if (other >= 0) // joins a chord, for as long as that rings
            {
                LetGo(riff, s, step + 1);
                int length = 0;
                for (int i = 0; i < riff.StringCount; i++) length = Math.Max(length, riff.GetDurationSteps(i, step));
                riff.SetFret(s, step, fret, palmMuted || riff.Get(other, step).palmMuted);
                for (int i = step + 1; i < step + length && riff.Get(s, i).type != CellType.Fret; i++) riff.SetLink(s, i);
                return new Result { riff = riff };
            }

            // What was held here ends where the new note starts.
            riff.SetFret(s, step, fret, palmMuted);
            LetGo(riff, s, step + 1);
            if (wanted.Length == riff.LengthOf(step)) return new Result { riff = riff };
            // The player is still working on this measure, so there's nothing to keep full.
            if (riff.TooLong(riff.MeasureOf(step)) != 0) return new Result { riff = SetLength(riff, step, wanted) };
            FindGroup(riff, step, out int first, out int end);
            long room = RoomFor(riff, step) - riff.StartOf(step);
            if (end - first > 1)
            {
                // A tuplet stays what it is, as long as there are notes in it.
                bool alone = step == first;
                for (int i = first; i < end; i++) alone &= i == step || riff.FirstNoteOn(i) < 0;
                if (SameKind(riff, first, end, wanted) ? wanted.Length > room : !alone) return new Result { riff = riff };
            }
            else if (!wanted.IsTuplet && wanted.Length > room)
            {
                if (!NoteLength.LongestIn(room, out NoteLength shorter)) return new Result { riff = riff };
                return new Result { riff = Lay(riff, step, shorter).riff, note = $"Only a {shorter} fits here." };
            }
            Result result = Lay(riff, step, wanted);
            if (result.riff != null && result.riff.NoteCount() < riff.NoteCount()) return new Result { riff = SetLength(riff, step, wanted) }; // never in the place of other notes
            if (result.riff != null) return result;
            result.riff = riff; // the note is there, with the length the step had
            return result;
        }

        // Changes the length of what's on this step, and nothing else. The notes after it keep their own lengths, so the
        // measure can end up too long or too short, and that's for the player to sort out. Only empty steps right behind
        // it make room, and no more than it takes to keep the measure from getting too long.
        public static Riff SetLength(Riff riff, int step, NoteLength wanted)
        {
            int measure = riff.MeasureOf(step), end = riff.FirstStepOf(measure + 1);
            long grows = wanted.Length - riff.LengthOf(step), tooMuch = Math.Min(grows, riff.TooLong(measure) + grows);
            var steps = new List<(int from, long length)>();
            for (int i = riff.FirstStepOf(measure); i < end; i++)
            {
                long length = riff.LengthOf(i);
                if (i == step) length = wanted.Length;
                else if (i > step && tooMuch > 0)
                {
                    long rest = length - tooMuch;
                    if (riff.FirstNoteOn(i) >= 0) tooMuch = 0;
                    else if (rest <= 0)
                    {
                        tooMuch -= length;
                        continue;
                    }
                    else
                    {
                        NoteLength.TryFrom(length, out NoteLength was);
                        if (NoteLength.TryFrom(rest, out NoteLength shorter) && shorter.IsTuplet == was.IsTuplet) length = rest;
                        tooMuch = 0;
                    }
                }
                steps.Add((i, length));
            }
            return WithSteps(riff, measure, steps);
        }

        // A new step behind this one. A note that was held there goes on through it.
        public static Riff AddStep(Riff riff, int step, NoteLength length)
        {
            int measure = riff.MeasureOf(step);
            List<(int from, long length)> steps = StepsOf(riff, measure);
            steps.Insert(step - riff.FirstStepOf(measure) + 1, (-1, length.Length));
            Riff changed = WithSteps(riff, measure, steps);
            for (int s = 0; s < changed.StringCount && step + 2 < changed.StepCount; s++)
                if (changed.Get(s, step + 2).type == CellType.Link && riff.IsLinkValid(s, step + 1)) changed.cells[changed.Index(s, step + 1)] = TabCell.Linked;
            return changed;
        }

        // Takes this step out, with the notes on it. Null if it's the only one in its measure.
        public static Riff RemoveStep(Riff riff, int step)
        {
            int measure = riff.MeasureOf(step);
            if (riff.StepsIn(measure) == 1) return null;
            Riff copy = riff.Copy();
            for (int s = 0; s < riff.StringCount; s++)
                if (riff.Get(s, step).type == CellType.Fret) LetGo(copy, s, step + 1); // or it would hold the note before it
            List<(int from, long length)> steps = StepsOf(riff, measure);
            steps.RemoveAt(step - riff.FirstStepOf(measure));
            return WithSteps(copy, measure, steps);
        }

        // ---------- ----------

        static List<(int from, long length)> StepsOf(Riff riff, int measure)
        {
            var steps = new List<(int from, long length)>();
            for (int i = riff.FirstStepOf(measure); i < riff.FirstStepOf(measure + 1); i++) steps.Add((i, riff.LengthOf(i)));
            return steps;
        }

        // The same riff with these steps in one of its measures: which step each one was, or -1 for a new one.
        static Riff WithSteps(Riff riff, int measure, List<(int from, long length)> steps)
        {
            var all = new List<(int from, long length)>();
            var bars = new long[riff.measures + 1];
            for (int m = 0; m < riff.measures; m++)
            {
                List<(int from, long length)> these = m == measure ? steps : StepsOf(riff, m);
                all.AddRange(these);
                bars[m + 1] = bars[m];
                foreach ((int _, long length) in these) bars[m + 1] += length;
            }
            var starts = new List<long>();
            long at = 0;
            foreach ((int _, long length) in all)
            {
                starts.Add(at);
                at += length;
            }
            Riff changed = riff.Empty(riff.measures, riff.beatsPerMeasure, starts, bars);
            for (int i = 0; i < all.Count; i++)
                for (int s = 0; s < riff.StringCount && all[i].from >= 0; s++) changed.cells[changed.Index(s, i)] = riff.Get(s, all[i].from);
            return changed;
        }

        // Ends whatever is held on this string from here on.
        static void LetGo(Riff riff, int s, int from)
        {
            for (int i = from; i < riff.StepCount && riff.Get(s, i).type == CellType.Link; i++) riff.SetRest(s, i);
        }

        // The tuplet around a step: from the last place before it that isn't in between, to the next one.
        // For anything else that's just the step itself. A tuplet that isn't complete yet ends with its last short note.
        public static void FindGroup(Riff riff, int step, out int first, out int end)
        {
            int measure = riff.MeasureOf(step), last = riff.FirstStepOf(measure + 1);
            first = end = riff.FirstStepOf(measure);
            while (end <= step)
            {
                first = end++;
                while (end < last && !Ticks.IsPlain(riff.StartOf(end) - riff.StartOf(first))) end++;
                if (Ticks.IsPlain(riff.StartOf(end) - riff.StartOf(first))) continue;
                end = first + 1;
                while (end < last && !Ticks.IsPlain(riff.LengthOf(end))) end++;
            }
        }

        // Up to the next note, or the end of the tuplet or measure, in ticks.
        static long RoomFor(Riff riff, int step)
        {
            FindGroup(riff, step, out int first, out int end);
            int last = step > first ? end : riff.FirstStepOf(riff.MeasureOf(step) + 1);
            for (int i = step + 1; i < last; i++)
                if (riff.FirstNoteOn(i) >= 0)
                {
                    if (step > first) return riff.StartOf(i);
                    FindGroup(riff, i, out int there, out _);
                    return riff.StartOf(there > step ? there : i);
                }
            return riff.StartOf(last);
        }

        static Result Lay(Riff riff, int step, NoteLength wanted)
        {
            int measure = riff.MeasureOf(step);
            long start = riff.StartOf(step), until = start + wanted.Length, measureEnd = riff.StartOf(riff.FirstStepOf(measure + 1));
            FindGroup(riff, step, out int first, out int end);
            long groupEnd = riff.StartOf(end);
            bool inTuplet = end - first > 1;
            var places = new List<long>(); // what comes after the step, up to where the riff goes on like before

            bool stays = inTuplet && SameKind(riff, first, end, wanted);
            if (inTuplet && step > first && !stays) return No("This is in the middle of a tuplet. Change it on the first note of the group.");
            long resume;
            if (stays)
            {
                if (until > groupEnd) return No($"A {wanted} doesn't fit in what's left of this group.");
                resume = until;
                int next = riff.StepAt(until);
                if (until < groupEnd && riff.StartOf(next) != until) // fill up to where the next step starts
                {
                    resume = riff.StartOf(next + 1);
                    for (long at = until; at < resume;)
                    {
                        places.Add(at);
                        long unit = wanted.Unit, toGrid = unit - (at - start) % unit;
                        at = Math.Min(resume, at + toGrid);
                    }
                }
            }
            else if (wanted.IsTuplet)
            {
                long wholeGroup = wanted.Group;
                while (start + wholeGroup < until) wholeGroup += wanted.Group; // a dot can make it longer than the group
                resume = start + wholeGroup;
                if (resume > measureEnd) return No($"That group takes {Ticks.ToBeats(wholeGroup):0.##} beats, and this measure only has {Ticks.ToBeats(measureEnd - start):0.##} left.");
                long unit = wanted.Unit;
                for (long at = until; at < resume; at += unit - (at - start) % unit) places.Add(at);
                resume = FillUpTo(riff, resume, inTuplet ? groupEnd : 0, places);
            }
            else
            {
                if (until > measureEnd) return No($"A {wanted} is too long for what's left of this measure. Hold it into the next one with L.");
                resume = FillUpTo(riff, until, inTuplet ? groupEnd : 0, places);
            }

            // Everything from the step up to resume is new. The rest is what it was.
            int after = resume >= riff.TickCount ? riff.StepCount : riff.StepAt(resume);
            var starts = new List<long>();
            for (int i = 0; i <= step; i++) starts.Add(riff.StartOf(i));
            starts.AddRange(places);
            int shift = starts.Count - after;
            for (int i = after; i < riff.StepCount; i++) starts.Add(riff.StartOf(i));
            Riff changed = riff.Empty(riff.measures, riff.beatsPerMeasure, starts, riff.BarStarts);
            for (int s = 0; s < riff.StringCount; s++)
            {
                for (int i = 0; i <= step; i++) changed.cells[changed.Index(s, i)] = riff.Get(s, i);
                // Strings that were still holding a note from before go on doing that.
                for (int i = step + 1; i < after + shift; i++)
                {
                    TabCell there = riff.Get(s, riff.StepAt(changed.StartOf(i)));
                    changed.cells[changed.Index(s, i)] = there.type == CellType.Link ? there : TabCell.Rest;
                }
                for (int i = after; i < riff.StepCount; i++) changed.cells[changed.Index(s, i + shift)] = riff.Get(s, i);
                // A link that lost its note would be a mistake in the tab.
                for (int i = step + 1; i < changed.StepCount && changed.Get(s, i).type == CellType.Link; i++)
                    if (!changed.IsLinkValid(s, i)) changed.SetRest(s, i);
            }
            return new Result { riff = changed };
        }

        static Result No(string why) => new Result { note = why };

        // Whether this tuplet is the kind you picked, like a triplet, so a note in it can change without breaking it up.
        static bool SameKind(Riff riff, int first, int end, NoteLength wanted)
        {
            for (int i = first; i < end && wanted.IsTuplet; i++)
                if (NoteLength.TryFrom(riff.LengthOf(i), out NoteLength there) && there.IsTuplet)
                    return there.count * wanted.inTimeOf == wanted.count * there.inTimeOf;
            return false;
        }

        // Adds rests from here to the next step that can stay as it is, and says where that is. Not halfway through a tuplet.
        static long FillUpTo(Riff riff, long from, long atLeast, List<long> places)
        {
            long until = Math.Max(from, atLeast);
            if (until < riff.TickCount)
            {
                FindGroup(riff, riff.StepAt(until), out int first, out int end);
                if (riff.StartOf(first) != until) until = riff.StartOf(end);
            }
            AddRests(from, until, riff.StartOf(riff.FirstStepOf(riff.MeasureOf(riff.StepAt(from)))), places);
            return until;
        }

        // 16ths, and shorter ones up to the first and after the last of them.
        static void AddRests(long from, long until, long measureStart, List<long> places)
        {
            while (from < until)
            {
                places.Add(from);
                long length = Ticks.Sixteenth;
                while (length > Ticks.Smallest && ((from - measureStart) % length != 0 || from + length > until)) length /= 2;
                from = Math.Min(until, from + length);
            }
        }
    }
}
