using System;
using System.Collections.Generic;

namespace Shredmancer.Tab
{
    // Fits notes into a riff: gives a step another length, and sorts out everything around it. Measures always stay full,
    // so what a shorter note leaves open becomes rests, and a longer one takes the place of what comes after it.
    // A tuplet is always a whole group, so its other notes are there as rests right away.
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
            if (result.riff != null) return result;
            result.riff = riff; // the note is there, with the length the step had
            return result;
        }

        // Changes the length of what's on this step. riff is null in the result if that's impossible; note says why.
        public static Result SetLength(Riff riff, int step, NoteLength wanted)
        {
            Riff copy = riff.Copy();
            for (int s = 0; s < riff.StringCount; s++)
                if (riff.Get(s, step).type == CellType.Fret) LetGo(copy, s, step + 1); // its new length is all there is
            return Lay(copy, step, wanted);
        }

        // ---------- ----------

        // Ends whatever is held on this string from here on.
        static void LetGo(Riff riff, int s, int from)
        {
            for (int i = from; i < riff.StepCount && riff.Get(s, i).type == CellType.Link; i++) riff.SetRest(s, i);
        }

        // The tuplet around a step: from the last place before it that isn't in between, to the next one.
        // For anything else that's just the step itself.
        public static void FindGroup(Riff riff, int step, out int first, out int end)
        {
            first = step;
            while (!Ticks.IsPlain(riff.StartOf(first))) first--;
            end = step + 1;
            while (!Ticks.IsPlain(riff.StartOf(end))) end++;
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
            int lost = 0, after = resume >= riff.TickCount ? riff.StepCount : riff.StepAt(resume);
            for (int i = step + 1; i < after; i++)
                for (int s = 0; s < riff.StringCount; s++)
                    if (riff.Get(s, i).type == CellType.Fret) lost++;

            var starts = new List<long>();
            for (int i = 0; i <= step; i++) starts.Add(riff.StartOf(i));
            starts.AddRange(places);
            int shift = starts.Count - after;
            for (int i = after; i < riff.StepCount; i++) starts.Add(riff.StartOf(i));
            Riff changed = riff.Empty(riff.measures, riff.beatsPerMeasure, starts);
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
            return new Result { riff = changed, note = lost == 0 ? "" : $"It took the place of {lost} note{(lost == 1 ? "" : "s")}. F3 takes that back." };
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
            AddRests(from, until, places);
            return until;
        }

        // 16ths, and shorter ones up to the first and after the last of them.
        static void AddRests(long from, long until, List<long> places)
        {
            while (from < until)
            {
                places.Add(from);
                long length = Ticks.Sixteenth;
                while (length > Ticks.Smallest && (from % length != 0 || from + length > until)) length /= 2;
                from = Math.Min(until, from + length);
            }
        }
    }
}
