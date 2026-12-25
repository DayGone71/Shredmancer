using System;
using Shredmancer.Tab;
using UnityEngine;

namespace Shredmancer.Songs
{
    // Connects the song sequencer to Unity's audio, like TabPlayer does for one riff.
    [RequireComponent(typeof(AudioSource))]
    public class SongPlayer : MonoBehaviour
    {
        volatile SongSequencer sequencer;
        volatile int sampleRate; // kept here because Unity only allows reading it on the main thread

        class StartRequest { public double dspTime; public int measure; }
        volatile StartRequest startRequest; // from the game to the audio thread

        public SongTimeline Timeline { get; private set; }
        public bool IsPlaying => startRequest != null || (sequencer != null && sequencer.IsPlaying);
        public int CurrentMeasure => sequencer.CurrentMeasure;
        public int CurrentStep => sequencer.CurrentStep;
        public SongLoop Loop { get => sequencer.Loop; set => sequencer.Loop = value; }

        public bool IsMuted(int track) => sequencer.IsMuted(track);
        public void SetMuted(int track, bool muted) => sequencer.SetMuted(track, muted);

        // Stops, and gets another song ready.
        public void Load(Song song, AmpSettings amp)
        {
            sampleRate = AudioSettings.outputSampleRate;
            startRequest = null;
            Timeline = new SongTimeline(song);
            SongLoop loop = sequencer == null ? SongLoop.Off : sequencer.Loop; // keep the setting when switching songs
            sequencer = new SongSequencer(Timeline, amp, sampleRate) { Loop = loop };
            GetComponent<AudioSource>().Play(); // no clip: the sound comes from OnAudioFilterRead
        }

        // Call this after every edit. The music keeps going.
        public void Change(Song song)
        {
            Timeline = new SongTimeline(song);
            sequencer.Change(Timeline);
        }

        public void Play(int fromMeasure)
        {
            startRequest = null;
            sequencer.Play(fromMeasure);
        }

        // Starts on an exact moment of Unity's audio clock (AudioSettings.dspTime), to line up with other sounds.
        public void PlayAt(double dspTime, int fromMeasure = 0) =>
            startRequest = new StartRequest { dspTime = dspTime, measure = fromMeasure };

        public void Stop()
        {
            startRequest = null;
            sequencer.Stop();
        }

        // Unity calls this on the audio thread whenever it needs more sound.
        void OnAudioFilterRead(float[] data, int channels)
        {
            SongSequencer current = sequencer;
            if (current == null) return;

            // Hand a timed start to the sequencer in the buffer it falls in, counted in samples.
            StartRequest start = startRequest;
            if (start != null)
            {
                int delay = (int)Math.Round((start.dspTime - AudioSettings.dspTime) * sampleRate);
                if (delay < data.Length / channels)
                {
                    current.Play(start.measure, Math.Max(0, delay));
                    startRequest = null;
                }
            }

            for (int i = 0; i < data.Length; i += channels)
            {
                current.NextSample(out float left, out float right);
                if (channels == 1) data[i] = (left + right) * 0.5f;
                else
                {
                    data[i] = left;
                    data[i + 1] = right;
                    for (int c = 2; c < channels; c++) data[i + c] = 0f;
                }
            }
        }
    }
}
