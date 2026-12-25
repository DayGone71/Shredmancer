using System;

namespace Shredmancer.Music
{
    // The building blocks of a drum part. An idea is one choice from each list.
    public enum DrumFeel { Crawl, Half, Straight, Skank, Stomp, Blast, Hammer, Ritual }
    public enum KickStyle { Sparse, Accents, Mirror, Gallop, Rolling, Beats, Eighths }
    public enum CymbalStyle { None, HatEighths, HatQuarters, RideEighths, RideQuarters, OpenHatQuarters, CrashQuarters, WithRiff }
    public enum CrashStyle { None, Start, EveryOther, EveryMeasure, Accents }
    public enum DrumEnding { Plain, SnareRun, TomRun, KickRun, WithRiff }

    public struct DrumIdea
    {
        public DrumFeel feel;
        public KickStyle kicks;
        public CymbalStyle cymbals;
        public CrashStyle crashes;
        public DrumEnding ending;

        const float Accent = 0.6f, Heaviest = 0.85f;

        // Plays this idea to a riff, without the ending. Most ideas don't suit most riffs; sorting that out
        // is the critic's job. With feet given, the bass drum plays exactly what it plays there.
        public DrumPart WriteGroove(RiffReading riff, int measures, DrumPart feet = null)
        {
            var part = new DrumPart(riff.stepsPerBeat, riff.stepsPerMeasure, measures);
            for (int step = 0; step < part.Steps; step++)
            {
                WriteBackbeat(part, riff, step);
                WriteCymbals(part, riff, step);
            }
            for (int step = 0; step < part.Steps; step++)
            {
                if (feet == null) WriteKicks(part, riff, step);
                else if (feet.Has(step % feet.Steps, DrumPart.Kick)) part.Add(step, DrumPart.Kick);
            }
            WriteCrashes(part, riff);
            return part;
        }

        // The groove with this idea's ending on it.
        public DrumPart Finish(DrumPart groove, RiffReading riff)
        {
            DrumPart part = groove.Copy();
            WriteEnding(part, riff);
            return part;
        }

        void WriteBackbeat(DrumPart part, RiffReading riff, int step)
        {
            int perBeat = part.stepsPerBeat, measure = step / part.stepsPerMeasure, inside = step % part.stepsPerMeasure;
            int beat = inside / perBeat, beats = part.stepsPerMeasure / perBeat, inBeat = inside % perBeat;
            switch (feel)
            {
                case DrumFeel.Crawl: // once every two measures, or late in a measure that has no partner
                    if (inBeat == 0 && beat == beats / 2 && (measure % 2 == 1 || part.Measures == 1)) part.Add(step, DrumPart.Snare);
                    break;
                case DrumFeel.Half: // on 3 in 4/4; long measures get a second one
                    if (inBeat == 0 && (beat == (beats > 4 ? 2 : beats / 2) || (beats > 5 && beat == 5))) part.Add(step, DrumPart.Snare);
                    break;
                case DrumFeel.Straight: // on 2 and 4
                    if (inBeat == 0 && beat % 2 == 1) part.Add(step, DrumPart.Snare);
                    break;
                case DrumFeel.Skank: // between all the beats
                    if (inBeat == perBeat / 2) part.Add(step, DrumPart.Snare);
                    break;
                case DrumFeel.Stomp:
                    if (inBeat == 0) part.Add(step, DrumPart.Snare);
                    break;
                case DrumFeel.Blast: // between the feet
                    if (inside % 2 == 1) part.Add(step, DrumPart.Snare);
                    break;
                case DrumFeel.Hammer: // together with the feet
                    if (inside % 2 == 0) part.Add(step, DrumPart.Snare);
                    break;
                case DrumFeel.Ritual: // no snare: the toms speak the riff's accents
                    float weight = riff.WeightAt(step);
                    if (weight >= Heaviest || (inside == 0 && weight > 0f)) part.Add(step, DrumPart.FloorTom);
                    else if (weight >= Accent) part.Add(step, beat < beats / 2 ? DrumPart.FloorTom : DrumPart.MidTom);
                    break;
            }
        }

        void WriteCymbals(DrumPart part, RiffReading riff, int step)
        {
            bool eighth = step % (part.stepsPerBeat / 2) == 0, quarter = step % part.stepsPerBeat == 0;
            switch (cymbals)
            {
                case CymbalStyle.HatEighths: if (eighth) part.Add(step, DrumPart.ClosedHat); break;
                case CymbalStyle.HatQuarters: if (quarter) part.Add(step, DrumPart.ClosedHat); break;
                case CymbalStyle.RideEighths: if (eighth) part.Add(step, DrumPart.Ride); break;
                case CymbalStyle.RideQuarters: if (quarter) part.Add(step, DrumPart.Ride); break;
                case CymbalStyle.OpenHatQuarters: if (quarter) part.Add(step, DrumPart.OpenHat); break;
                case CymbalStyle.CrashQuarters: if (quarter) part.Add(step, DrumPart.Crash); break;
                case CymbalStyle.WithRiff: if (riff.WeightAt(step) >= Accent) part.Add(step, DrumPart.Ride); break;
            }
        }

        void WriteKicks(DrumPart part, RiffReading riff, int step)
        {
            int perBeat = part.stepsPerBeat, inside = step % part.stepsPerMeasure;
            float weight = riff.WeightAt(step);
            bool kick = false;
            switch (kicks)
            {
                case KickStyle.Sparse: kick = weight >= Heaviest || inside == 0; break;
                case KickStyle.Accents: kick = weight >= Accent || inside == 0; break;
                case KickStyle.Mirror: kick = weight > 0f; break;
                case KickStyle.Gallop: // the accents, and the two 16ths that lead into each beat the guitar hits
                    kick = weight >= Accent || inside % perBeat == 0 || (weight > 0f && inside % perBeat >= perBeat / 2);
                    break;
                case KickStyle.Rolling: kick = true; break;
                case KickStyle.Beats: kick = inside % perBeat == 0; break;
                case KickStyle.Eighths: kick = inside % (perBeat / 2) == 0; break;
            }
            // The snare has the backbeat to itself, unless the feet just keep running.
            if (kick && (kicks == KickStyle.Rolling || kicks == KickStyle.Eighths || !part.Has(step, DrumPart.Snare))) part.Add(step, DrumPart.Kick);
        }

        void WriteCrashes(DrumPart part, RiffReading riff)
        {
            for (int step = 0; step < part.Steps; step++)
            {
                bool crash = step == 0 && crashes != CrashStyle.None;
                if (crashes == CrashStyle.EveryMeasure) crash = step % part.stepsPerMeasure == 0;
                if (crashes == CrashStyle.EveryOther) crash = step % (2 * part.stepsPerMeasure) == 0;
                if (crashes == CrashStyle.Accents) crash |= riff.WeightAt(step) >= 0.95f;
                if (!crash) continue;
                part.Remove(step, DrumPart.Cymbals);
                part.Add(step, DrumPart.Crash);
            }
        }

        void WriteEnding(DrumPart part, RiffReading riff)
        {
            if (ending == DrumEnding.Plain) return;
            int perBeat = part.stepsPerBeat, length = ending == DrumEnding.TomRun ? 2 * perBeat : perBeat, first = part.Steps - length;

            // If the guitar is busy here, the fill plays its rhythm. Otherwise it fills in the 16ths itself.
            int picks = 0;
            for (int step = first; step < part.Steps; step++) if (riff.WeightAt(step) > 0f) picks++;
            bool follow = picks * 2 >= length;

            for (int step = first; step < part.Steps; step++)
            {
                int inside = step - first;
                bool hit = riff.WeightAt(step) > 0f || !follow;
                switch (ending)
                {
                    case DrumEnding.SnareRun:
                    case DrumEnding.TomRun:
                        part.Remove(step, DrumPart.Hands | 1 << DrumPart.Kick);
                        if (inside % perBeat == 0) part.Add(step, DrumPart.Kick);
                        if (!hit) break;
                        int down = inside * 4 / length; // from the snare down to the floor tom
                        part.Add(step, ending == DrumEnding.SnareRun ? DrumPart.Snare : down == 0 ? DrumPart.Snare : DrumPart.HighTom + down - 1);
                        break;
                    case DrumEnding.KickRun:
                        part.Add(step, DrumPart.Kick);
                        break;
                    case DrumEnding.WithRiff: // the whole kit lands on the guitar's last hits and nothing else
                        part.Remove(step, DrumPart.Hands | 1 << DrumPart.Kick);
                        if (riff.WeightAt(step) <= 0f) break;
                        part.Add(step, DrumPart.Snare);
                        part.Add(step, DrumPart.Kick);
                        if (riff.WeightAt(step) >= Accent) part.Add(step, DrumPart.Crash);
                        break;
                }
            }
        }
    }
}
