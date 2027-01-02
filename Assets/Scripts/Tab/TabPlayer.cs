using System;
using UnityEngine;

namespace Shredmancer.Tab
{
    // Connects the sequencer to Unity's audio. TabEditorController adds this by itself.
    [RequireComponent(typeof(AudioSource))]
    public class TabPlayer : MonoBehaviour, IRiffClock
    {
        TabSequencer sequencer;
        volatile int sampleRate; // kept here because Unity only allows reading it on the main thread
        volatile StarterAmp amp;
        volatile bool ampOn = true;

        class StartRequest { public double dspTime; public int step; }
        volatile StartRequest startRequest; // from the game to the audio thread

        public bool IsPlaying => startRequest != null || (sequencer != null && sequencer.IsPlaying);
        public int CurrentStep => sequencer.CurrentStep;
        public bool Loop { get => sequencer.Loop; set => sequencer.Loop = value; }

        public bool AmpOn { get => ampOn; set => ampOn = value; }

        // Swaps in a fresh amp with these knob positions. Safe to call while playing.
        public void SetAmp(AmpSettings knobs) => amp = new StarterAmp(knobs, AudioSettings.outputSampleRate);

        public void Load(Riff riff)
        {
            sampleRate = AudioSettings.outputSampleRate;
            bool loop = sequencer == null || sequencer.Loop; // keep the setting when switching riffs
            sequencer = new TabSequencer(riff, Instruments.CreateSound(riff.instrument, riff.StringCount, sampleRate), sampleRate) { Loop = loop };
            startRequest = null;
            ampOn = riff.ampOn;
            GetComponent<AudioSource>().Play(); // no clip: the sound comes from OnAudioFilterRead
        }

        // Call this when an edit made a new riff. The music keeps going.
        public void Change(Riff edited) => sequencer.Change(edited);

        public void Play(int fromStep)
        {
            startRequest = null;
            sequencer.Play(fromStep);
        }

        // Starts on an exact moment of Unity's audio clock (AudioSettings.dspTime), to line up with other sounds.
        public void PlayAt(double dspTime, int fromStep = 0) =>
            startRequest = new StartRequest { dspTime = dspTime, step = fromStep };

        public void Stop()
        {
            startRequest = null;
            sequencer.Stop();
        }

        // Unity calls this on the audio thread whenever it needs more sound.
        void OnAudioFilterRead(float[] data, int channels)
        {
            TabSequencer current = sequencer;
            StarterAmp currentAmp = amp;
            if (current == null || currentAmp == null) return;
            bool useAmp = ampOn;

            // Hand a timed start to the sequencer in the buffer it falls in, counted in samples.
            StartRequest start = startRequest;
            if (start != null)
            {
                int delay = (int)Math.Round((start.dspTime - AudioSettings.dspTime) * sampleRate);
                if (delay < data.Length / channels)
                {
                    current.Play(start.step, Math.Max(0, delay));
                    startRequest = null;
                }
            }

            for (int i = 0; i < data.Length; i += channels)
            {
                float sample = current.NextSample();
                sample = useAmp ? currentAmp.Process(sample)
                                : (float)Math.Tanh(sample); // keeps big clean chords from clipping harshly
                for (int c = 0; c < channels; c++) data[i + c] = sample;
            }
        }
    }
}
