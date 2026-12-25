using System;

namespace Shredmancer.Tab
{
    // The player's first amp: a cheap little solid-state practice combo.
    //   pickup -> preamp distortion -> harsh clipping -> tone knobs -> small boxy speaker
    // Runs at 4x the sample rate, because heavy distortion makes ugly digital whistles otherwise.
    public class StarterAmp
    {
        const int Oversample = 4;
        const float OutputLevel = 0.045f;      // a bit louder than the clean guitar
        const float Bias = 0.3f;                // pushes the distortion off-center, like cheap circuits do
        static readonly float BiasOffset = (float)Math.Tanh(Bias);

        readonly AudioFilter pickup, lowCut, betweenStages, bass, mid, treble, speakerLow, speakerThump, speakerBark, speakerHigh1, speakerHigh2;
        readonly float drive;
        float previousInput;

        public StarterAmp(AmpSettings knobs, int sampleRate)
        {
            double rate = sampleRate * (double)Oversample;

            drive = (float)Math.Pow(10, (6 + knobs.gain * 4.4) / 20); // 6 dB on 0, 50 dB on 10

            pickup = AudioFilter.LowPass(rate, 3800, 1.2);
            lowCut = AudioFilter.HighPass(rate, 110);         // too much bass before distortion turns to mud
            betweenStages = AudioFilter.HighPass(rate, 90);

            bass = AudioFilter.Peak(rate, 120, 0.8, KnobDecibels(knobs.bass));
            mid = AudioFilter.Peak(rate, 750, 0.8, KnobDecibels(knobs.mid));
            treble = AudioFilter.Peak(rate, 3200, 0.7, KnobDecibels(knobs.treble));

            // An 8-inch speaker in a thin box: no real lows, a boxy thump, a nasal bark, no sparkle.
            speakerLow = AudioFilter.HighPass(rate, 95, 0.9);
            speakerThump = AudioFilter.Peak(rate, 180, 1.2, 3);
            speakerBark = AudioFilter.Peak(rate, 2600, 1.4, 5);
            speakerHigh1 = AudioFilter.LowPass(rate, 4600, 0.54);
            speakerHigh2 = AudioFilter.LowPass(rate, 4600, 1.31);
        }

        // 5 is neutral, 0 cuts, 10 boosts.
        static double KnobDecibels(float knob) => (knob - 5) * 1.6;

        public float Process(float input)
        {
            float output = 0f;
            for (int i = 1; i <= Oversample; i++)
            {
                float x = previousInput + (input - previousInput) * i / Oversample;

                x = lowCut.Process(pickup.Process(x)) * drive;
                x = (float)Math.Tanh(x + Bias) - BiasOffset;           // lopsided, a bit warm
                x = betweenStages.Process(x) * 3f;
                x = x > 1f ? 1f : x < -1f ? -1f : x;                   // cheap parts running out of headroom

                x = treble.Process(mid.Process(bass.Process(x)));
                x = speakerBark.Process(speakerThump.Process(speakerLow.Process(x)));
                output = speakerHigh2.Process(speakerHigh1.Process(x)); // also makes it safe to drop back to 1x
            }
            previousInput = input;
            return (float)Math.Tanh(output * OutputLevel);
        }
    }
}
