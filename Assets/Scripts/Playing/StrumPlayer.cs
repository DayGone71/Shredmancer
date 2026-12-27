using System;
using Shredmancer.Tab;
using UnityEngine;

namespace Shredmancer.Playing
{
    // Puts the guitar you play yourself on Unity's audio clock, through the same amp as the tab editor.
    [RequireComponent(typeof(AudioSource))]
    public class StrumPlayer : MonoBehaviour
    {
        volatile StrumSound sound;
        volatile StarterAmp amp;
        volatile bool ampOn = true;
        double sampleSeconds; // kept here because Unity only allows reading it on the main thread

        public void Load(int stringCount, AmpSettings knobs)
        {
            int rate = AudioSettings.outputSampleRate;
            sampleSeconds = 1.0 / rate;
            amp = new StarterAmp(knobs, rate);
            sound = new StrumSound(stringCount, rate);
            GetComponent<AudioSource>().Play(); // no clip: the sound comes from OnAudioFilterRead
        }

        public bool AmpOn { get => ampOn; set => ampOn = value; }

        public void Play(double dspTime, double seconds, int[] strings, int[] pitches, Touch touch, double ringOn = 0.0) =>
            sound?.Play(dspTime, seconds, strings, pitches, touch, ringOn);

        public void Stop() => sound?.Stop();

        // Unity calls this on the audio thread whenever it needs more sound.
        void OnAudioFilterRead(float[] data, int channels)
        {
            StrumSound current = sound;
            StarterAmp currentAmp = amp;
            if (current == null || currentAmp == null) return;
            bool useAmp = ampOn;
            double time = AudioSettings.dspTime;
            current.Receive();
            for (int i = 0; i < data.Length; i += channels)
            {
                float sample = current.NextSample(time);
                time += sampleSeconds;
                sample = useAmp ? currentAmp.Process(sample) : (float)Math.Tanh(sample); // the same as TabPlayer
                for (int c = 0; c < channels; c++) data[i + c] = sample;
            }
        }
    }
}
