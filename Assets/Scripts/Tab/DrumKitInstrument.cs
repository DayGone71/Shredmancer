using System;

namespace Shredmancer.Tab
{
    // Placeholder drum kit, made from falling tones and noise. Which drum sounds depends on the pitch
    // (see Instruments). Drums ring out by themselves, so muting does nothing.
    // Runs on the audio thread, so it never allocates after creation.
    public class DrumKitInstrument : ITabInstrument
    {
        const float Volume = 0.55f;

        // One drum: a tone that drops in pitch, plus noise and a metallic shimmer.
        class Drum
        {
            public int pitch;
            public float hz, drop, dropSeconds, toneSeconds, toneLevel;  // drop: how much higher the tone starts
            public float noiseSeconds, noiseLevel, metalLevel;
            public float clickLevel;                                     // the beater or stick itself
            public AudioFilter noiseFilter;

            public float toneGain, noiseGain, clickGain, bend, phase;    // while it sounds
            public float toneFade, noiseFade, bendFade;
        }

        const float ClickSeconds = 0.004f;
        static readonly float[] MetalHz = { 263f, 400f, 421f, 474f, 587f, 845f }; // clashing on purpose, like a cymbal

        readonly Drum[] drums;
        readonly int sampleRate;
        readonly float clickFade;
        readonly float[] metalPhase = new float[MetalHz.Length];
        uint noise = 77777;

        public DrumKitInstrument(int sampleRate)
        {
            this.sampleRate = sampleRate;
            clickFade = Fade(ClickSeconds);
            drums = new[]
            {
                Skin(Instruments.Kick, 48f, 3.2f, 0.035f, 0.30f, 1.1f, 0.7f),
                Skin(Instruments.HighTom, 150f, 0.7f, 0.06f, 0.45f, 0.75f, 0.25f),
                Skin(Instruments.MidTom, 110f, 0.7f, 0.07f, 0.55f, 0.8f, 0.25f),
                Skin(Instruments.FloorTom, 75f, 0.7f, 0.08f, 0.70f, 0.95f, 0.25f),
                new Drum
                {
                    pitch = Instruments.Snare, hz = 185f, drop = 0.6f, dropSeconds = 0.02f, toneSeconds = 0.16f, toneLevel = 0.6f,
                    noiseSeconds = 0.24f, noiseLevel = 0.65f, clickLevel = 0.4f, noiseFilter = AudioFilter.HighPass(sampleRate, 1400)
                },
                Cymbal(Instruments.ClosedHat, 0.07f, 0.35f, 0.5f, 7000),
                Cymbal(Instruments.OpenHat, 0.6f, 0.35f, 0.5f, 6000),
                Cymbal(Instruments.Ride, 1.1f, 0.10f, 0.45f, 5000),
                Cymbal(Instruments.Crash, 2.2f, 0.50f, 0.35f, 3000)
            };
            Array.Find(drums, drum => drum.pitch == Instruments.Ride).clickLevel = 0.3f; // the "ping"

            foreach (Drum drum in drums)
            {
                drum.toneFade = Fade(drum.toneSeconds);
                drum.noiseFade = Fade(drum.noiseSeconds);
                drum.bendFade = Fade(drum.dropSeconds * 3f);
            }
        }

        static Drum Skin(int pitch, float hz, float drop, float dropSeconds, float seconds, float level, float click) =>
            new Drum { pitch = pitch, hz = hz, drop = drop, dropSeconds = dropSeconds, toneSeconds = seconds, toneLevel = level, clickLevel = click };

        Drum Cymbal(int pitch, float seconds, float noiseLevel, float metalLevel, double above) =>
            new Drum { pitch = pitch, noiseSeconds = seconds, noiseLevel = noiseLevel, metalLevel = metalLevel, noiseFilter = AudioFilter.HighPass(sampleRate, above) };

        // How much is left after each sample, to be down to a thousandth after this many seconds.
        float Fade(float seconds) => seconds <= 0f ? 0f : (float)Math.Pow(0.001, 1.0 / (sampleRate * (double)seconds));

        public void Pluck(int stringIndex, int midiPitch, bool palmMuted = false)
        {
            foreach (Drum drum in drums)
            {
                if (drum.pitch == midiPitch)
                {
                    drum.toneGain = drum.toneLevel;
                    drum.noiseGain = 1f;
                    drum.clickGain = drum.clickLevel;
                    drum.bend = drum.drop;
                    drum.phase = 0f;
                }
                // Closing the hi-hat stops it ringing.
                else if (drum.pitch == Instruments.OpenHat && midiPitch == Instruments.ClosedHat) drum.noiseGain = 0f;
            }
        }

        public void Mute(int stringIndex) { }
        public void MuteAll() { }

        public float NextSample()
        {
            float hiss = NextNoise();
            float metal = 0f;
            for (int i = 0; i < metalPhase.Length; i++)
            {
                metalPhase[i] += MetalHz[i] / sampleRate;
                if (metalPhase[i] >= 1f) metalPhase[i] -= 1f;
                metal += metalPhase[i] < 0.5f ? 0.3f : -0.3f;
            }

            float mix = 0f;
            foreach (Drum drum in drums)
            {
                if (drum.toneGain > 0.0001f)
                {
                    drum.phase += drum.hz * (1f + drum.bend) / sampleRate;
                    mix += (float)Math.Sin(drum.phase * 2.0 * Math.PI) * drum.toneGain;
                    drum.toneGain *= drum.toneFade;
                    drum.bend *= drum.bendFade;
                }
                if (drum.noiseFilter != null && drum.noiseGain > 0.0001f)
                {
                    mix += drum.noiseFilter.Process((hiss * drum.noiseLevel + metal * drum.metalLevel) * drum.noiseGain);
                    drum.noiseGain *= drum.noiseFade;
                }
                if (drum.clickGain > 0.0001f)
                {
                    mix += hiss * drum.clickGain;
                    drum.clickGain *= clickFade;
                }
            }
            return mix * Volume;
        }

        float NextNoise()
        {
            noise ^= noise << 13;
            noise ^= noise >> 17;
            noise ^= noise << 5;
            return noise / (float)uint.MaxValue * 2f - 1f;
        }
    }
}
