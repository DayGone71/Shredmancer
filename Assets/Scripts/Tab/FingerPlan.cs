using System;
using System.Collections.Generic;

namespace Shredmancer.Tab
{
    // Reads a riff and works out how a guitarist would play it: where the fretting hand sits on
    // every step, which finger holds which string, and which strings the pick hits.
    // Pure data, like the riff itself.
    public class FingerPlan
    {
        public const int Fingers = 4; // index, middle, ring, little finger

        public struct Finger
        {
            public bool down;
            public int fret;
            public int stringIndex; // the string the fingertip is on
        }

        public class Step
        {
            public int position;        // the fret the index finger is over
            public Finger[] fingers = new Finger[Fingers];
            public bool barre;          // the index finger lies flat across several strings
            public bool picked;
            public int lowestString;    // the thickest and thinnest strings picked (index 0 is high e)
            public int highestString;
        }

        public readonly Step[] steps;

        public FingerPlan(Riff riff)
        {
            steps = new Step[riff.StepCount];
            var held = new List<Finger>[riff.StepCount];
            for (int step = 0; step < steps.Length; step++) held[step] = HeldNotes(riff, step);

            int[] positions = ChoosePositions(held, Math.Max(1, riff.maxFret - Fingers + 1));
            for (int step = 0; step < steps.Length; step++)
            {
                var plan = steps[step] = new Step { position = positions[step] };
                PlaceFingers(plan, held[step]);
                for (int s = 0; s < riff.StringCount; s++)
                {
                    if (riff.Get(s, step).type != CellType.Fret) continue;
                    if (!plan.picked) plan.highestString = s;
                    plan.lowestString = s;
                    plan.picked = true;
                }
            }
        }

        // Every string that is held down on this step. Open strings need no finger.
        static List<Finger> HeldNotes(Riff riff, int step)
        {
            var notes = new List<Finger>();
            for (int s = riff.StringCount - 1; s >= 0; s--)
            {
                int start = step;
                while (start > 0 && riff.Get(s, start).type == CellType.Link) start--;
                TabCell cell = riff.Get(s, start);
                if (cell.type == CellType.Fret && cell.fret > 0) notes.Add(new Finger { down = true, fret = cell.fret, stringIndex = s });
            }
            notes.Sort((a, b) => a.fret != b.fret ? a.fret - b.fret : b.stringIndex - a.stringIndex);
            return notes;
        }

        // Finds the laziest way through the whole riff: reach every note, and slide the hand as little as possible.
        static int[] ChoosePositions(List<Finger>[] held, int highest)
        {
            int count = held.Length;
            var cost = new float[count, highest + 1];
            var cameFrom = new int[count, highest + 1];
            for (int step = 0; step < count; step++)
            for (int here = 1; here <= highest; here++)
            {
                float best = 0f;
                if (step > 0)
                {
                    best = float.MaxValue;
                    for (int before = 1; before <= highest; before++)
                    {
                        float slide = before == here ? 0f : 0.3f + 0.5f * Math.Abs(before - here);
                        if (cost[step - 1, before] + slide >= best) continue;
                        best = cost[step - 1, before] + slide;
                        cameFrom[step, here] = before;
                    }
                }
                cost[step, here] = best + ReachCost(held[step], here);
            }

            var positions = new int[count];
            int position = 1;
            for (int here = 2; here <= highest; here++)
                if (cost[count - 1, here] < cost[count - 1, position]) position = here;
            for (int step = count - 1; step >= 0; step--)
            {
                positions[step] = position;
                position = cameFrom[step, position];
            }
            return positions;
        }

        static float ReachCost(List<Finger> notes, int position)
        {
            float cost = 0f;
            foreach (Finger note in notes)
            {
                int stretch = Math.Max(position - note.fret, note.fret - (position + Fingers - 1));
                if (stretch > 0) cost += 6f * stretch;
            }
            // The index finger likes to have the lowest note.
            if (notes.Count > 0 && notes[0].fret > position) cost += 0.15f * (notes[0].fret - position);
            return cost;
        }

        static void PlaceFingers(Step plan, List<Finger> notes)
        {
            if (TryPlace(plan, notes, 0, 0)) return;

            // Not enough fingers, so the index finger covers everything on the lowest fret.
            plan.fingers = new Finger[Fingers];
            plan.barre = true;
            int covered = 0;
            while (covered < notes.Count && notes[covered].fret == notes[0].fret) covered++;
            plan.fingers[0] = notes[0]; // sorted, so this is the thickest string
            TryPlace(plan, notes, covered, 1);
        }

        // One finger per note, in order. Returns false if the fingers run out.
        static bool TryPlace(Step plan, List<Finger> notes, int firstNote, int firstFinger)
        {
            int next = firstFinger;
            for (int i = firstNote; i < notes.Count; i++)
            {
                int finger = Math.Max(next, Math.Min(notes[i].fret - plan.position, Fingers - 1));
                if (finger >= Fingers) return false;
                plan.fingers[finger] = notes[i];
                next = finger + 1;
            }
            return true;
        }
    }
}
