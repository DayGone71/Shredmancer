using System;
using Shredmancer.Songs;
using UnityEngine;

namespace Shredmancer.Gig
{
    // Ticks on every beat of a song, higher on the first one of a measure. It goes along with every change of tempo
    // and meter. Windmill/Metronome only knows one tempo: that does the count-in.
    [RequireComponent(typeof(AudioSource))]
    public class SongClicks : MonoBehaviour
    {
        [Range(0f, 1f)] public float volume = 0.5f;

        // The audio thread reads these. A new one replaces the old one in one go.
        class Clicks
        {
            public double start; // on the audio clock
            public double[] times;
            public bool[] first; // of a measure
            public int now;      // only for the audio thread
        }
        volatile Clicks clicks;
        double sampleSeconds;

        void Awake()
        {
            sampleSeconds = 1.0 / AudioSettings.outputSampleRate;
            GetComponent<AudioSource>().Play(); // no clip: the sound comes from OnAudioFilterRead
        }

        public void PlayAt(double dspTime, SongTimeline song)
        {
            var next = new Clicks { start = dspTime, times = new double[(int)Math.Round(song.beats)], first = new bool[(int)Math.Round(song.beats)] };
            int beat = 0;
            foreach (TimelineMeasure measure in song.measures)
                for (int i = 0; i < song.sections[measure.section].beatsPerMeasure; i++, beat++)
                {
                    next.times[beat] = measure.seconds + i * measure.secondsPerBeat;
                    next.first[beat] = i == 0;
                }
            clicks = next;
        }

        public void Stop() => clicks = null;

        // Unity calls this on the audio thread whenever it needs more sound.
        void OnAudioFilterRead(float[] data, int channels)
        {
            Clicks song = clicks;
            if (song == null) return;
            double bufferTime = AudioSettings.dspTime - song.start;
            for (int i = 0; i < data.Length; i += channels)
            {
                double time = bufferTime + i / channels * sampleSeconds;
                while (song.now + 1 < song.times.Length && song.times[song.now + 1] <= time) song.now++;
                double since = time - song.times[song.now];
                if (since < 0.0 || since > 0.2) continue;
                float sample = volume * (float)(Math.Sin(2.0 * Math.PI * (song.first[song.now] ? 1650.0 : 1100.0) * since) * Math.Exp(-since * 90.0));
                for (int c = 0; c < channels; c++) data[i + c] += sample;
            }
        }
    }
}
