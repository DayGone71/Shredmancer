using System;
using System.Collections.Generic;

namespace Shredmancer.Music
{
    // A drummer's personality: what they'd rather play, whatever your riff needs.
    public class Bandmate
    {
        public string name;
        public float stubborn; // when they play it their own way: 0 = still what suits the riff, 1 = only what they like
        public Dictionary<DrumFeel, float> feels = new Dictionary<DrumFeel, float>();          // 0 = never, 1 = always
        public Dictionary<CymbalStyle, float> cymbals = new Dictionary<CymbalStyle, float>();
        public Dictionary<DrumEnding, float> endings = new Dictionary<DrumEnding, float>();
        public Dictionary<DrumFeel, PartWords> words = new Dictionary<DrumFeel, PartWords>();

        // What they say when they play what you asked for: when they like it, and when they don't.
        public string[] approves = new string[0], grumbles = new string[0];

        // What they call a part, and what they say when they offer it.
        public struct PartWords
        {
            public string title, line;
            public PartWords(string title, string line)
            {
                this.title = title;
                this.line = line;
            }
        }

        const float Indifferent = 0.4f;

        // How much they like an idea, 0 to 1.
        public float Likes(DrumIdea idea) =>
            0.6f * Get(feels, idea.feel) + 0.2f * Get(cymbals, idea.cymbals) + 0.2f * Get(endings, idea.ending);

        static float Get<T>(Dictionary<T, float> likes, T thing) => likes.TryGetValue(thing, out float value) ? value : Indifferent;

        // Black metal, ritual, and no patience for showing off.
        public static readonly Bandmate Vargoth = new Bandmate
        {
            name = "Vargoth",
            stubborn = 0.6f,
            feels =
            {
                { DrumFeel.Blast, 1f }, { DrumFeel.Ritual, 0.9f }, { DrumFeel.Hammer, 0.75f }, { DrumFeel.Crawl, 0.7f },
                { DrumFeel.Half, 0.5f }, { DrumFeel.Skank, 0.5f }, { DrumFeel.Stomp, 0.3f }, { DrumFeel.Straight, 0.2f }
            },
            cymbals = { { CymbalStyle.RideEighths, 1f }, { CymbalStyle.CrashQuarters, 0.8f }, { CymbalStyle.HatEighths, 0.2f } },
            endings = { { DrumEnding.Plain, 0.7f }, { DrumEnding.KickRun, 0.8f }, { DrumEnding.WithRiff, 0.8f }, { DrumEnding.TomRun, 0.3f }, { DrumEnding.SnareRun, 0.2f } },
            approves = new[] { "Good. You have been listening to the walls.", "Yes. Colder.", "Even the goat is nodding." },
            grumbles = new[] { "I will do it. I will not enjoy it.", "So be it. The candle saw this too.", "This rhythm has a mortgage." },
            words =
            {
                { DrumFeel.Crawl, new PartWords("Funeral Crawl", "The coffin is heavy. Why would you run?") },
                { DrumFeel.Half, new PartWords("Grave March", "Half the steps. Twice the graves.") },
                { DrumFeel.Straight, new PartWords("Two and Four", "Two. Four. The goat also counts this way.") },
                { DrumFeel.Skank, new PartWords("Chapel Fire", "Something is burning. Play as if it is you.") },
                { DrumFeel.Stomp, new PartWords("Nail by Nail", "Every beat is a nail. I brought many nails.") },
                { DrumFeel.Blast, new PartWords("Winter Blast", "This is not fast. You are only warm.") },
                { DrumFeel.Hammer, new PartWords("Bone Hammer", "Everything at once. As it was in the beginning.") },
                { DrumFeel.Ritual, new PartWords("Night Rite", "No snare. The snare has not been forgiven.") }
            }
        };
    }
}
