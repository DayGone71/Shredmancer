namespace Shredmancer.Tab
{
    // Anything that can sound a riff: today a simple plucked string, later a SoundFont, VST or MIDI out.
    // The sequencer only knows about these calls, so instruments can be swapped freely.
    public interface ITabInstrument
    {
        void Pluck(int stringIndex, int midiPitch, bool palmMuted = false);
        void Mute(int stringIndex);
        void MuteAll();
        float NextSample();
    }
}
