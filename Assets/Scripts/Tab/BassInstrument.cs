namespace Shredmancer.Tab
{
    // Placeholder bass: the same plucked string as the guitar, rounder and with more weight at the bottom.
    public class BassInstrument : ITabInstrument
    {
        const float Volume = 1.5f;

        readonly PluckedStringInstrument strings;
        readonly AudioFilter tone, weight, growl;

        public BassInstrument(int stringCount, int sampleRate)
        {
            strings = new PluckedStringInstrument(stringCount, sampleRate, 7);
            tone = AudioFilter.LowPass(sampleRate, 1400);
            weight = AudioFilter.Peak(sampleRate, 90, 0.8, 5);
            growl = AudioFilter.Peak(sampleRate, 700, 1.0, 4); // so it can still be heard under loud guitars
        }

        public void Pluck(int stringIndex, int midiPitch, bool palmMuted = false) => strings.Pluck(stringIndex, midiPitch, palmMuted);
        public void Mute(int stringIndex) => strings.Mute(stringIndex);
        public void MuteAll() => strings.MuteAll();
        public float NextSample() => growl.Process(weight.Process(tone.Process(strings.NextSample()))) * Volume;
    }
}
