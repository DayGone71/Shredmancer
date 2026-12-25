using System;

namespace Shredmancer.Music
{
    // What the critic thinks of a drum part. Every mark is 0 to 1.
    public struct Verdict
    {
        public bool playable; // two hands and two feet could do it
        public float overall; // all the marks below, weighed by what the genre cares about
        public float support; // do the drums hit where the guitar hits?
        public float pulse;   // does it feel as fast as this genre should?
        public float drive;   // is the bass drum as busy as it should be?
        public float energy;  // is it as wild or as calm as the riff?
        public float steady;  // can you nod along?
        public float colour;  // tight or washy cymbals
        public float room;    // does it leave the riff's silences alone?
        public float story;   // does it go somewhere, without changing all the time?

        // Plain facts, for telling the player why.
        public float snaresPerSecond, kicksPerSecond; // toms count for half when there's no snare
        public int accents, accentsHit;

        // How much is going on, whether or not it's good.
        public float Busyness => kicksPerSecond + 1.5f * snaresPerSecond;
    }

    // Judges drum parts against a riff and its genre. It doesn't write anything and doesn't know who did,
    // so it can judge the player's own drums too. Bandmates use it to throw out their bad ideas.
    public static class GenreCritic
    {
        const float FastestHands = 15f, FastestCymbalHand = 7.5f, FastestFeet = 14.5f; // hits per second
        const float SlowestBlast = 4.5f; // snares per second. Below this a blast only sounds tired.
        const float AccentWeight = 0.6f; // picks at least this heavy are the ones you'd notice being missed

        public static Verdict Judge(RiffReading riff, DrumPart drums)
        {
            GenreTaste taste = GenreTaste.For(riff.genre, riff.ampOn);
            float seconds = (float)(drums.Steps * riff.secondsPerStep);
            var verdict = new Verdict { playable = IsPlayable(drums, riff.secondsPerStep) };

            int kicks = 0, kicksWithRiff = 0, snares = 0, toms = 0, cymbals = 0;
            float washy = 0f, supported = 0f, allWeight = 0f;
            int quiet = 0, trampled = 0;
            for (int step = 0; step < drums.Steps; step++)
            {
                bool kick = drums.Has(step, DrumPart.Kick), snare = drums.Has(step, DrumPart.Snare);
                bool tom = drums.HasAny(step, DrumPart.Toms), crash = drums.Has(step, DrumPart.Crash);
                float weight = riff.WeightAt(step);

                float hit = kick || snare || tom ? 1f : crash ? 0.5f : 0f;
                supported += weight * weight * hit; // squared, so accents count most
                allWeight += weight * weight;
                if (weight >= AccentWeight)
                {
                    verdict.accents++;
                    if (hit >= 1f) verdict.accentsHit++;
                }

                if (kick)
                {
                    kicks++;
                    if (weight > 0f) kicksWithRiff++;
                }
                if (snare) snares++;
                if (tom) toms++;
                if (drums.HasAny(step, DrumPart.Cymbals))
                {
                    cymbals++;
                    washy += crash ? 1f : drums.Has(step, DrumPart.OpenHat) ? 0.85f : drums.Has(step, DrumPart.Ride) ? 0.6f : 0f;
                }
                if (!riff.SoundsAt(step))
                {
                    quiet++;
                    if (kick && !snare && !tom) trampled++; // answering a silence is fine, stamping through it isn't
                }
            }

            verdict.snaresPerSecond = (snares > 0 ? snares : toms * 0.5f) / seconds; // toms carry the pulse if there's no snare
            verdict.kicksPerSecond = kicks / seconds;

            float covered = allWeight == 0f ? 1f : supported / allWeight;
            float together = kicks == 0 ? 0.5f : kicksWithRiff / (float)kicks;
            verdict.support = 0.65f * covered + 0.35f * together;
            verdict.pulse = InRange(verdict.snaresPerSecond, taste.slowPulse, taste.fastPulse);
            // Anywhere in the range is right, and close to home is a bit better.
            verdict.pulse *= 1f - 0.12f * (float)Math.Abs(Math.Log(Math.Max(0.05f, verdict.snaresPerSecond) / taste.HomePulse, 2.0));
            bool blast = snares >= drums.Steps * 0.4f;
            if (blast && verdict.snaresPerSecond < SlowestBlast) verdict.pulse *= 0.3f;
            verdict.pulse = Math.Max(0f, verdict.pulse);
            verdict.drive = InRange(verdict.kicksPerSecond, taste.fewKicks, taste.manyKicks);
            verdict.colour = cymbals == 0 ? 0.4f : 1f - Math.Abs(washy / cymbals - taste.wash);
            verdict.colour /= 1f + StrayCrashes(drums) / (float)drums.Measures;
            verdict.room = quiet == 0 ? 1f : 1f - trampled / (float)quiet;
            verdict.energy = EnergyMatch(riff, verdict.Busyness);
            verdict.steady = Steadiness(drums);
            verdict.story = Story(drums);

            verdict.overall = (3f * taste.togetherness * verdict.support + 2.5f * verdict.pulse + 1.5f * verdict.drive + 1.5f * verdict.energy +
                               2f * verdict.steady + 0.7f * verdict.colour + 1f * verdict.room + 0.8f * verdict.story) /
                              (3f * taste.togetherness + 10f);
            return verdict;
        }

        // Crashes in the middle of things sound random. On the first beat of a measure, in the ending,
        // or as a steady ride they don't.
        static int StrayCrashes(DrumPart drums)
        {
            int stray = 0, all = 0;
            for (int step = 0; step < drums.Steps; step++)
            {
                if (!drums.Has(step, DrumPart.Crash)) continue;
                all++;
                if (step % drums.stepsPerMeasure != 0 && step < drums.Steps - drums.stepsPerBeat * 2) stray++;
            }
            bool steady = all >= drums.Steps / drums.stepsPerBeat - 2;
            return steady ? 0 : stray;
        }

        // 1 inside the range. Twice as fast or as slow as the range allows is 0.
        static float InRange(float value, float low, float high)
        {
            if (value <= 0f) return 0f;
            float off = value < low ? low / value : value > high ? value / high : 1f;
            return Math.Max(0f, 1f - (float)Math.Log(off, 2.0));
        }

        // Busy riffs can carry busy drums. Drums that are far busier than the riff bury it.
        static float EnergyMatch(RiffReading riff, float drumming)
        {
            float wanted = 1.5f + riff.picksPerSecond * (riff.ampOn ? 1f : 0.4f);
            return Math.Max(0f, 1f - 0.6f * (float)Math.Abs(Math.Log((drumming + 0.5f) / wanted, 2.0)));
        }

        // The backbeat should come back in the same place every measure, and measures should start with something.
        static float Steadiness(DrumPart drums)
        {
            int same = 0, all = 0, starts = 0;
            for (int measure = 0; measure < drums.Measures; measure++)
            {
                int first = measure * drums.stepsPerMeasure;
                if (drums.HasAny(first, 1 << DrumPart.Kick | 1 << DrumPart.Crash | 1 << DrumPart.FloorTom)) starts++;
                bool ending = measure == drums.Measures - 1;
                int until = ending ? drums.stepsPerMeasure / 2 : drums.stepsPerMeasure; // the last bit is for fills
                const int Backbeat = 1 << DrumPart.Snare | DrumPart.Toms;
                for (int step = 0; step < until; step++)
                {
                    bool here = drums.HasAny(first + step, Backbeat), before = drums.HasAny(step, Backbeat);
                    if (!here && !before) continue;
                    all++;
                    if (here == before) same++;
                }
            }
            float backbeat = all == 0 ? 0.3f : same / (float)all;
            return 0.7f * backbeat + 0.3f * starts / drums.Measures;
        }

        // A little change at the end of the part is what makes it a part and not a loop.
        static float Story(DrumPart drums)
        {
            if (drums.Measures < 2) return 0.5f;
            int half = drums.stepsPerMeasure / 2, last = drums.Steps - half, changed = 0, hits = 0;
            for (int step = 0; step < half; step++)
            {
                int now = drums.hits[last + step], before = drums.hits[last + step - drums.stepsPerMeasure];
                changed += DrumPart.Count(now ^ before);
                hits += DrumPart.Count(now | before);
            }
            float change = hits == 0 ? 0f : changed / (float)hits;
            return change < 0.1f ? 0.3f : 1f;
        }

        static bool IsPlayable(DrumPart drums, double secondsPerStep)
        {
            float perSecond = 1f / (float)(drums.stepsPerBeat * secondsPerStep); // from hits in a beat
            for (int step = 0; step < drums.Steps; step++)
            {
                if (DrumPart.Count(drums.hits[step] & DrumPart.Hands) > 2) return false;
                if (DrumPart.Count(drums.hits[step] & DrumPart.Cymbals) > 1) return false;

                int hands = 0, cymbals = 0, kicks = 0;
                for (int i = 0; i < drums.stepsPerBeat; i++)
                {
                    int hits = drums.hits[(step + i) % drums.Steps]; // it repeats, so the end has to lead into the start
                    hands += DrumPart.Count(hits & DrumPart.Hands);
                    cymbals += DrumPart.Count(hits & DrumPart.Cymbals);
                    kicks += DrumPart.Count(hits & 1 << DrumPart.Kick);
                }
                if (hands * perSecond > FastestHands || cymbals * perSecond > FastestCymbalHand || kicks * perSecond > FastestFeet) return false;
            }
            return true;
        }
    }
}
