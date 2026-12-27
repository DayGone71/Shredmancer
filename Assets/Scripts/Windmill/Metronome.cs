using System;
using UnityEngine;

namespace Shredmancer.Windmill
{
    // Makes the click and the kick drum, and tells everybody what time it is.
    // Time is counted in seconds from the first beat, so it's negative during the count-in.
    [RequireComponent(typeof(AudioSource))]
    public class Metronome : MonoBehaviour
    {
        public const int CountInBeats = 4;

        [Range(0f, 1f)] public float volume = 0.6f;

        [Range(0f, 1f)] public float volumeWithRiff = 0.35f; // quieter, so you can hear the guitar

        // The audio thread reads these. A new Settings object replaces the old one in one go.
        class Settings
        {
            public double startDspTime, beatSeconds, endTime;
            public int stepsPerBeat;
        }
        volatile Settings settings;

        volatile bool behindRiff, clickOn = true;

        public bool ClickOn { get => clickOn; set => clickOn = value; } // only matters while a riff plays

        double sampleSeconds;
        double audioMinusRealtime; // the audio clock and the keyboard clock start at different moments

        public double Now => TimeOf(Time.realtimeSinceStartupAsDouble);

        // Converts the time stamp of a key press to seconds from the first beat.
        public double TimeOf(double realtime) =>
            settings == null ? double.NegativeInfinity : realtime + audioMinusRealtime - settings.startDspTime;

        // Returns the audio clock's time of the first beat, so a riff can start exactly there.
        public double Begin(float bpm, int stepsPerBeat, int beats, bool withRiff)
        {
            behindRiff = withRiff;
            double beatSeconds = 60.0 / bpm;
            audioMinusRealtime = AudioSettings.dspTime - Time.realtimeSinceStartupAsDouble;
            var started = new Settings
            {
                beatSeconds = beatSeconds,
                stepsPerBeat = stepsPerBeat,
                startDspTime = AudioSettings.dspTime + 0.15 + CountInBeats * beatSeconds,
                endTime = (beats - 0.5 / stepsPerBeat) * beatSeconds,
            };
            settings = started;
            return started.startDspTime;
        }

        public void Silence() => settings = null;

        void Awake()
        {
            sampleSeconds = 1.0 / AudioSettings.outputSampleRate;
            GetComponent<AudioSource>().Play(); // no clip: the sound comes from OnAudioFilterRead
        }

        void Update()
        {
            // The audio clock moves in small jumps, so follow it gently instead of copying it.
            double measured = AudioSettings.dspTime - Time.realtimeSinceStartupAsDouble;
            double difference = measured - audioMinusRealtime;
            // While the game is paused the audio clock stands still, and so do we.
            audioMinusRealtime += Math.Abs(difference) > 0.1 || AudioListener.pause ? difference : difference * 0.02;
        }

        // Unity calls this on the audio thread whenever it needs more sound.
        void OnAudioFilterRead(float[] data, int channels)
        {
            Settings s = settings;
            if (s == null) return;

            float clickVolume = !behindRiff ? volume : clickOn ? volumeWithRiff : 0f;
            double bufferTime = AudioSettings.dspTime - s.startDspTime;
            for (int i = 0; i < data.Length; i += channels)
            {
                double time = bufferTime + i / channels * sampleSeconds;
                float loudness = time < 0.0 ? volume : clickVolume; // the count-in is always there
                float sample = loudness * Sound(s, time);
                for (int c = 0; c < channels; c++) data[i + c] += sample;
            }
        }

        static float Sound(Settings s, double time)
        {
            if (time < -CountInBeats * s.beatSeconds || time > s.endTime) return 0f;

            double stepSeconds = s.beatSeconds / s.stepsPerBeat;
            int step = (int)Math.Floor(time / stepSeconds + 1e-9);
            double sinceStep = Math.Max(0.0, time - step * stepSeconds);
            bool onBeat = step % s.stepsPerBeat == 0;

            if (time < -1e-9) // count-in: beats only
                return onBeat ? Tick(sinceStep, 1100.0, 0.7) : 0f;

            float sound = onBeat ? Tick(sinceStep, 1650.0, 0.55) : Tick(sinceStep, 1100.0, 0.22);
            double sinceBeat = time - Math.Floor(time / s.beatSeconds + 1e-9) * s.beatSeconds;
            return sound + Kick(Math.Max(0.0, sinceBeat));
        }

        static float Tick(double t, double pitch, double loudness) =>
            (float)(loudness * Math.Sin(2.0 * Math.PI * pitch * t) * Math.Exp(-t * 90.0));

        // A low thump that starts high and drops, like a beater hitting the skin.
        static float Kick(double t)
        {
            double cycles = 48.0 * t + 3.2 * (1.0 - Math.Exp(-t * 45.0));
            return (float)(0.8 * Math.Sin(2.0 * Math.PI * cycles) * Math.Exp(-t * 11.0));
        }
    }
}
