using System;

namespace Shredmancer.Tab
{
    // Placeholder guitar, before any amp (Karplus-Strong): fill a short loop with noise, then keep
    // replaying and slightly blurring it, and it rings like a plucked string.
    // One voice per guitar string. Runs on the audio thread, so it never allocates after creation.
    public class PluckedStringInstrument : ITabInstrument
    {
        const float RingSeconds = 5f;     // time for a held note to fade out
        const float MuteSeconds = 0.03f;  // quick fade instead of a hard cut, which would click
        const float PalmSeconds = 0.35f;  // a palm muted note fades this fast...
        const float PalmHz = 650f;        // ...and keeps only what's below this
        const float PalmVolume = 1.5f;    // which makes up for what's gone
        const float LowestPitchHz = 20f;
        const float Volume = 0.3f;

        class Voice
        {
            public float[] loop;
            public int length, position;
            public float feedback;             // how much is kept each time round the loop
            public float tuneCoef, tuneIn, tuneOut; // fine tuning between whole samples
            public float previous;
            public bool palmMuted;
            public float dark, darker;         // the palm's two filters
            public float gain, gainStep;       // gainStep is 1 while ringing, below 1 while muting
        }

        readonly Voice[] voices;
        readonly int sampleRate;
        readonly float palmBlend;
        uint noise = 22222;

        public PluckedStringInstrument(int stringCount, int sampleRate, int take = 0)
        {
            noise += (uint)take * 7919; // every take picks the strings slightly differently
            this.sampleRate = sampleRate;
            palmBlend = 1f - (float)Math.Exp(-2.0 * Math.PI * PalmHz / sampleRate);
            voices = new Voice[stringCount];
            for (int i = 0; i < stringCount; i++)
                voices[i] = new Voice { loop = new float[(int)(sampleRate / LowestPitchHz) + 2] };
        }

        public void Pluck(int stringIndex, int midiPitch, bool palmMuted = false)
        {
            Voice v = voices[stringIndex];
            double hz = 440.0 * Math.Pow(2.0, (midiPitch - 69) / 12.0);
            double period = sampleRate / Math.Max(hz, LowestPitchHz);

            // The blur below delays the loop by half a sample; the rest that isn't a whole
            // number of samples is made up by the tuning filter.
            v.length = Math.Max(2, (int)(period - 0.6));
            double fraction = period - 0.5 - v.length;
            v.tuneCoef = (float)((1.0 - fraction) / (1.0 + fraction));
            v.feedback = (float)Math.Pow(0.001, period / (sampleRate * (palmMuted ? PalmSeconds : RingSeconds)));

            float smooth = 0f, sum = 0f;
            for (int i = 0; i < v.length; i++)
            {
                smooth += 0.6f * (NextNoise() - smooth); // soften the pick a little
                v.loop[i] = smooth;
                sum += smooth;
            }
            float average = sum / v.length;
            for (int i = 0; i < v.length; i++) v.loop[i] -= average;

            v.position = 0;
            v.palmMuted = palmMuted;
            v.dark = v.darker = 0f;
            v.previous = v.tuneIn = v.tuneOut = 0f;
            v.gain = 1f;
            v.gainStep = 1f;
        }

        public void Mute(int stringIndex) =>
            voices[stringIndex].gainStep = (float)Math.Pow(0.001, 1.0 / (sampleRate * MuteSeconds));

        public void MuteAll()
        {
            for (int i = 0; i < voices.Length; i++) Mute(i);
        }

        public float NextSample()
        {
            float mix = 0f;
            for (int i = 0; i < voices.Length; i++)
            {
                Voice v = voices[i];
                if (v.gain < 0.000001f) continue; // silent, even through a cranked amp

                float current = v.loop[v.position];
                float blurred = 0.5f * (current + v.previous) * v.feedback;
                v.previous = current;

                float tuned = v.tuneCoef * (blurred - v.tuneOut) + v.tuneIn;
                v.tuneIn = blurred;
                v.tuneOut = tuned;

                v.loop[v.position] = tuned;
                if (++v.position >= v.length) v.position = 0;

                if (v.palmMuted)
                {
                    v.dark += palmBlend * (current - v.dark);
                    v.darker += palmBlend * (v.dark - v.darker);
                    current = v.darker * PalmVolume;
                }
                mix += current * v.gain;
                v.gain *= v.gainStep;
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
