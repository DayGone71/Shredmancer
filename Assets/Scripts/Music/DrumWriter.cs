using System;
using System.Collections.Generic;
using Shredmancer.Tab;

namespace Shredmancer.Music
{
    // The things about a drum part you can have an opinion on.
    [Flags]
    public enum DrumLayer { None = 0, Kicks = 1, Snare = 2, Cymbals = 4, Crashes = 8, Fill = 16 }

    // One of the parts a drummer offers you for a riff. It never changes; a suggestion makes a new one.
    public class DrumOffer
    {
        public DrumIdea idea;
        public DrumPart groove;    // without the fill at the end
        public DrumPart part;      // the whole thing
        public Verdict verdict;
        public float likes;        // how much the drummer likes it, 0 to 1
        public DrumLayer kept;     // what you asked for or want to keep, so new ideas leave it alone
        public string title, line; // what the drummer calls it, and says about it
    }

    // How a bandmate comes up with drums: they hear the riff, try every idea they know, let the critic
    // throw out what doesn't work, and pick from the rest with their own personality. You can send a part
    // back with a suggestion. There's no luck in it: the same requests always give the same parts.
    public class DrumWriter
    {
        const float GoodEnough = 0.8f;    // how close to the best idea an idea must come to be offered
        const float OwnWayEnough = 0.6f;  // the same for the part they play their own way
        const float WorthPlaying = 0.75f; // if the best idea left is worse than this, they're out of ideas
        const float OtherPulse = 1.8f;    // the second offer feels at least this much faster or slower
        const float AsBusy = 1.6f;        // "about as busy" is up to this much more or less

        // What they come up with by themselves.
        static readonly DrumFeel[] Feels = (DrumFeel[])Enum.GetValues(typeof(DrumFeel));
        static readonly KickStyle[] Kicks = { KickStyle.Sparse, KickStyle.Accents, KickStyle.Mirror, KickStyle.Gallop, KickStyle.Rolling, KickStyle.Beats, KickStyle.Eighths };
        static readonly CymbalStyle[] Cymbals =
        {
            CymbalStyle.HatEighths, CymbalStyle.HatQuarters, CymbalStyle.RideEighths, CymbalStyle.RideQuarters,
            CymbalStyle.OpenHatQuarters, CymbalStyle.CrashQuarters, CymbalStyle.WithRiff
        };
        static readonly CrashStyle[] Crashes = { CrashStyle.Start, CrashStyle.EveryOther, CrashStyle.Accents };
        static readonly DrumEnding[] Endings = (DrumEnding[])Enum.GetValues(typeof(DrumEnding));

        // What you can ask for, from little to a lot.
        static readonly KickStyle[] KickChoices = { KickStyle.Sparse, KickStyle.Accents, KickStyle.Beats, KickStyle.Eighths, KickStyle.Gallop, KickStyle.Mirror, KickStyle.Rolling };
        static readonly CymbalStyle[] CymbalChoices =
        {
            CymbalStyle.None, CymbalStyle.HatQuarters, CymbalStyle.HatEighths, CymbalStyle.RideQuarters, CymbalStyle.RideEighths,
            CymbalStyle.OpenHatQuarters, CymbalStyle.CrashQuarters, CymbalStyle.WithRiff
        };
        static readonly CrashStyle[] CrashChoices = { CrashStyle.None, CrashStyle.Start, CrashStyle.EveryOther, CrashStyle.EveryMeasure, CrashStyle.Accents };

        readonly RiffReading riff;
        readonly Bandmate drummer;
        readonly int measures;
        readonly List<DrumPart> seen = new List<DrumPart>();
        int suggestions;

        // measures: how long the part should be.
        public DrumWriter(Riff riff, int tempo, int measures, Bandmate drummer)
        {
            this.riff = new RiffReading(riff, tempo);
            this.measures = measures;
            this.drummer = drummer;
        }

        // ---------- New ideas ----------

        // Three parts they haven't offered before: one that goes with the riff, one that changes how fast it
        // feels, and one the drummer wants to play. There can be fewer when they're running out of ideas.
        // Given a part to go on from, they leave what you kept alone, and with sameBusyness they stay about as busy.
        public List<DrumOffer> Offer(DrumOffer goOnFrom = null, bool sameBusyness = false)
        {
            var offers = new List<DrumOffer>();
            if (riff.picks == 0) return offers;

            bool wished = goOnFrom != null && (sameBusyness || goOnFrom.kept != DrumLayer.None);
            DrumLayer kept = goOnFrom == null ? DrumLayer.None : goOnFrom.kept;
            float tooSimilar = TooSimilar(kept);
            List<DrumOffer> ideas = TryEverything(goOnFrom);
            ideas.RemoveAll(idea => seen.Exists(old => idea.part.DifferenceFrom(old) < tooSimilar));
            if (sameBusyness) ideas.RemoveAll(idea => !IsAbout(idea.verdict.Busyness, goOnFrom.verdict.Busyness));

            float best = 0f;
            foreach (DrumOffer idea in ideas) best = Math.Max(best, idea.verdict.overall);
            if (best < (wished ? WorthPlaying / 2f : WorthPlaying)) return offers; // you asked for it, so standards are lower

            DrumOffer first = Pick(ideas, offers, kept, idea => idea.verdict.overall < best * GoodEnough ? -1f :
                idea.verdict.overall + 0.3f * idea.verdict.support + 0.09f * idea.likes); // this one is about you, not them
            if (first == null) return offers;
            offers.Add(first);

            // If the first part is on the fast side for this genre, the second one is slower, and the other way around.
            float pulse = first.verdict.snaresPerSecond;
            bool slower = pulse >= GenreTaste.For(riff.genre, riff.ampOn).HomePulse * 0.9f;
            DrumOffer second = PickOtherPulse(ideas, offers, kept, best, pulse, slower) ?? PickOtherPulse(ideas, offers, kept, best, pulse, !slower);
            if (second == null && wished) // what you asked for may leave only one speed
                second = Pick(ideas, offers, kept, idea => idea.verdict.overall < best * GoodEnough ? -1f : idea.verdict.overall + 0.1f * idea.likes);
            if (second != null) offers.Add(second);

            DrumOffer third = Pick(ideas, offers, kept, idea => idea.verdict.overall < best * OwnWayEnough ? -1f :
                (1f - drummer.stubborn) * idea.verdict.overall + drummer.stubborn * idea.likes);
            if (third != null) offers.Add(third);

            foreach (DrumOffer offer in offers) seen.Add(offer.part);
            return offers;
        }

        static bool IsAbout(float a, float b) => Math.Max(a, b) <= Math.Min(a, b) * AsBusy;

        // Parts less different than this count as the same. The more has to stay, the smaller a change counts.
        static float TooSimilar(DrumLayer kept)
        {
            bool kicks = (kept & DrumLayer.Kicks) != 0, snare = (kept & DrumLayer.Snare) != 0;
            return kicks && snare ? 0.02f : kicks || snare ? 0.12f : 0.35f;
        }

        // Every idea that two hands and two feet can play, with what has to stay taken from the given part.
        List<DrumOffer> TryEverything(DrumOffer from)
        {
            DrumLayer kept = from == null ? DrumLayer.None : from.kept;
            bool keepKicks = (kept & DrumLayer.Kicks) != 0, keepSnare = (kept & DrumLayer.Snare) != 0;
            DrumFeel[] feels = keepSnare ? new[] { from.idea.feel } : Feels;
            KickStyle[] kickStyles = keepKicks ? new[] { from.idea.kicks } : Kicks;
            CymbalStyle[] cymbalStyles = (kept & DrumLayer.Cymbals) != 0 ? new[] { from.idea.cymbals } : Cymbals;
            CrashStyle[] crashStyles = (kept & DrumLayer.Crashes) != 0 ? new[] { from.idea.crashes } : Crashes;
            DrumEnding[] endings = (kept & DrumLayer.Fill) != 0 ? new[] { from.idea.ending } : Endings;

            var ideas = new List<DrumOffer>();
            foreach (DrumFeel feel in feels)
            foreach (KickStyle kicks in kickStyles)
            {
                if (!keepKicks && !FeetSuit(feel, kicks)) continue;
                foreach (CymbalStyle cymbals in cymbalStyles)
                foreach (CrashStyle crashes in crashStyles)
                {
                    var idea = new DrumIdea { feel = feel, kicks = kicks, cymbals = cymbals, crashes = crashes };
                    DrumPart groove = idea.WriteGroove(riff, measures, keepKicks ? from.groove : null);
                    foreach (DrumEnding ending in endings)
                    {
                        idea.ending = ending;
                        DrumOffer offer = Make(idea, groove);
                        if (!offer.verdict.playable) continue;
                        offer.kept = kept;
                        ideas.Add(offer);
                    }
                }
            }
            return ideas;
        }

        // Combinations nobody would think of by themselves are left out. You can still ask for them.
        bool FeetSuit(DrumFeel feel, KickStyle kicks)
        {
            if (feel == DrumFeel.Blast || feel == DrumFeel.Hammer) return kicks == KickStyle.Rolling || kicks == KickStyle.Eighths;
            if (kicks == KickStyle.Eighths) return false;
            // Under a riff that never stops, almost-doubles sound like mistakes. Play them straight.
            bool roomy = feel == DrumFeel.Crawl || feel == DrumFeel.Half || feel == DrumFeel.Straight;
            return !(roomy && riff.IsRunning && (kicks == KickStyle.Mirror || kicks == KickStyle.Gallop));
        }

        DrumOffer Make(DrumIdea idea, DrumPart groove)
        {
            DrumPart part = idea.Finish(groove, riff);
            drummer.words.TryGetValue(idea.feel, out Bandmate.PartWords words);
            return new DrumOffer
            {
                idea = idea, groove = groove, part = part, verdict = GenreCritic.Judge(riff, part), likes = drummer.Likes(idea),
                title = words.title ?? idea.feel.ToString(), line = words.line ?? ""
            };
        }

        // The idea with the highest score that isn't like the ones already on the table. A negative score is a no.
        static DrumOffer Pick(List<DrumOffer> ideas, List<DrumOffer> taken, DrumLayer kept, Func<DrumOffer, float> score)
        {
            bool sameSnare = (kept & DrumLayer.Snare) != 0;
            float tooSimilar = TooSimilar(kept);
            DrumOffer best = null;
            float bestScore = 0f;
            foreach (DrumOffer idea in ideas)
            {
                float value = score(idea);
                if (value <= bestScore) continue;
                // Another feel is most of the difference already, so then the rest may be more alike.
                if (taken.Exists(offer => offer.idea.feel == idea.idea.feel
                        ? !sameSnare || idea.part.DifferenceFrom(offer.part) < tooSimilar
                        : idea.part.DifferenceFrom(offer.part) < tooSimilar * 0.7f)) continue;
                best = idea;
                bestScore = value;
            }
            return best;
        }

        static DrumOffer PickOtherPulse(List<DrumOffer> ideas, List<DrumOffer> offers, DrumLayer kept, float best, float pulse, bool slower) =>
            Pick(ideas, offers, kept, idea =>
            {
                float other = idea.verdict.snaresPerSecond;
                bool different = slower ? other * OtherPulse <= pulse : other >= pulse * OtherPulse;
                return different && idea.verdict.overall >= best * GoodEnough ? idea.verdict.overall + 0.03f * idea.likes : -1f;
            });

        // ---------- Suggestions ----------

        // The same part with the next choice for one thing. Everything else stays exactly as it is,
        // also the bass drum when you move the snare. Returns null if nothing else is possible.
        public DrumOffer Change(DrumOffer offer, DrumLayer layer)
        {
            DrumIdea idea = offer.idea;
            for (int tries = 0; tries < 10; tries++)
            {
                switch (layer)
                {
                    case DrumLayer.Kicks: idea.kicks = Next(KickChoices, idea.kicks); break;
                    case DrumLayer.Snare: idea.feel = Next(Feels, idea.feel); break;
                    case DrumLayer.Cymbals: idea.cymbals = Next(CymbalChoices, idea.cymbals); break;
                    case DrumLayer.Crashes: idea.crashes = Next(CrashChoices, idea.crashes); break;
                    case DrumLayer.Fill: idea.ending = Next(Endings, idea.ending); break;
                }
                DrumOffer changed = Make(idea, idea.WriteGroove(riff, measures, layer == DrumLayer.Kicks ? null : offer.groove));
                if (!changed.verdict.playable || changed.part.SameAs(offer.part)) continue;
                changed.kept = offer.kept | layer;
                React(changed, offer);
                return changed;
            }
            return null;
        }

        static T Next<T>(T[] choices, T now) => choices[(Array.IndexOf(choices, now) + 1) % choices.Length];

        // The same part, but keep this for the next ideas, or stop keeping it.
        public DrumOffer ToggleKept(DrumOffer offer, DrumLayer layer) => new DrumOffer
        {
            idea = offer.idea, groove = offer.groove, part = offer.part, verdict = offer.verdict, likes = offer.likes,
            title = offer.title, line = offer.line, kept = offer.kept ^ layer
        };

        // A busier or calmer version that stays as close to this part as it can, and leaves what you kept alone.
        // Returns null if there isn't one.
        public DrumOffer ChangeBusyness(DrumOffer offer, bool busier)
        {
            DrumOffer best = null;
            float bestScore = float.MinValue, now = Math.Max(0.1f, offer.verdict.Busyness);
            foreach (DrumOffer idea in TryEverything(offer))
            {
                float ratio = Math.Max(0.1f, idea.verdict.Busyness) / now, steps = (float)Math.Log(busier ? ratio : 1f / ratio, 2.0);
                if (steps < 0.2f) continue; // you wouldn't notice
                // About one and a half times as much, or as little, is a good step.
                float score = idea.verdict.overall + 0.15f * idea.likes - 0.4f * Math.Abs(steps - 0.6f) - 0.4f * idea.part.DifferenceFrom(offer.part);
                if (idea.idea.cymbals != offer.idea.cymbals) score -= 0.05f;
                if (idea.idea.crashes != offer.idea.crashes) score -= 0.05f;
                if (idea.idea.ending != offer.idea.ending) score -= 0.05f;
                if (score <= bestScore) continue;
                best = idea;
                bestScore = score;
            }
            if (best != null) React(best, offer);
            return best;
        }

        // They always play what you ask. They just don't always keep quiet about it.
        void React(DrumOffer changed, DrumOffer before)
        {
            const float Noticed = 0.03f;
            string[] lines = changed.likes > before.likes + Noticed ? drummer.approves : changed.likes < before.likes - Noticed ? drummer.grumbles : null;
            if (lines != null && lines.Length > 0) changed.line = lines[suggestions++ % lines.Length];
        }

        // ---------- In plain words ----------

        public static string Describe(DrumOffer offer, DrumLayer layer)
        {
            switch (layer)
            {
                case DrumLayer.Kicks:
                    switch (offer.idea.kicks)
                    {
                        case KickStyle.Sparse: return "only your heaviest hits";
                        case KickStyle.Accents: return "your accents";
                        case KickStyle.Beats: return "on the beats";
                        case KickStyle.Eighths: return "steady 8ths";
                        case KickStyle.Gallop: return "gallop";
                        case KickStyle.Mirror: return "every note you pick";
                        default: return "straight doubles";
                    }
                case DrumLayer.Snare:
                    switch (offer.idea.feel)
                    {
                        case DrumFeel.Crawl: return "once every two measures";
                        case DrumFeel.Half: return "half-time";
                        case DrumFeel.Straight: return "on 2 and 4";
                        case DrumFeel.Skank: return "between the beats";
                        case DrumFeel.Stomp: return "on every beat";
                        case DrumFeel.Blast: return "blast, between the feet";
                        case DrumFeel.Hammer: return "blast, on every 8th";
                        default: return "none, toms on your accents";
                    }
                case DrumLayer.Cymbals:
                    switch (offer.idea.cymbals)
                    {
                        case CymbalStyle.None: return "none";
                        case CymbalStyle.HatQuarters: return "closed hat, on the beats";
                        case CymbalStyle.HatEighths: return "closed hat, 8ths";
                        case CymbalStyle.RideQuarters: return "ride, on the beats";
                        case CymbalStyle.RideEighths: return "ride, 8ths";
                        case CymbalStyle.OpenHatQuarters: return "open hat, on the beats";
                        case CymbalStyle.CrashQuarters: return "crash, on the beats";
                        default: return "ride, only your accents";
                    }
                case DrumLayer.Crashes:
                    switch (offer.idea.crashes)
                    {
                        case CrashStyle.None: return "none";
                        case CrashStyle.Start: return "at the start";
                        case CrashStyle.EveryOther: return "every two measures";
                        case CrashStyle.EveryMeasure: return "every measure";
                        default: return "your heaviest hits";
                    }
                default:
                    switch (offer.idea.ending)
                    {
                        case DrumEnding.Plain: return "none";
                        case DrumEnding.SnareRun: return "snare";
                        case DrumEnding.TomRun: return "down the toms";
                        case DrumEnding.KickRun: return "bass drum";
                        default: return "hits with the guitar";
                    }
            }
        }

        // What the critic makes of it.
        public static string Opinion(Verdict verdict)
        {
            float hit = verdict.accents == 0 ? 1f : verdict.accentsHit / (float)verdict.accents;
            string accents = hit >= 0.99f ? "Lands on every accent." : hit >= 0.7f ? "Lands on most of your accents."
                           : hit >= 0.4f ? "Lands on about half of your accents." : "Mostly ignores your accents.";
            return accents + (verdict.overall >= 0.9f ? " It fits." : verdict.overall >= 0.75f ? " It's a risk." : " It's wrong, and he knows it.");
        }
    }
}
