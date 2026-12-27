using System;
using System.Collections.Generic;
using Shredmancer.Tab;

namespace Shredmancer.Playing
{
    public enum Touch
    {
        Open,     // rings for as long as the note is written
        Palm,     // palm muted: short and dark
        Choked,   // the pick attack only, while a harmonic is still being held back
        Dead,     // a mistake: a click with hardly any note
        Harmonic  // the squeal
    }

    // The guitar you play yourself. TabSequencer plays a riff by the clock, this one plays what it's told, when
    // it's told. No Unity in here. Play is called from the game, NextSample from the audio thread.
    public class StrumSound
    {
        const double PalmSeconds = 0.075, ChokedSeconds = 0.05, DeadSeconds = 0.012, LeastSeconds = 0.05;
        const float DarkBlend = 0.004f; // how quickly the tone goes dark and back

        class Note
        {
            public double time, length, ringOn;
            public int[] strings, pitches;
            public Touch touch;
        }

        readonly object door = new object();
        readonly List<Note> arriving = new List<Note>(); // behind the door
        readonly List<Note> coming = new List<Note>();   // audio thread only, like everything below
        readonly PluckedStringInstrument strings;
        readonly AudioFilter dark;
        readonly int stringCount, sampleRate;
        readonly int[] samplesLeft; // until each voice is stopped. Harmonics have voices of their own, after the strings.
        readonly int[] overtime;    // how much of that is after the written end
        bool isPalm, silence;
        float darkness;

        public StrumSound(int stringCount, int sampleRate)
        {
            this.stringCount = stringCount;
            this.sampleRate = sampleRate;
            strings = new PluckedStringInstrument(stringCount * 2, sampleRate);
            samplesLeft = new int[stringCount * 2];
            overtime = new int[stringCount * 2];
            dark = AudioFilter.LowPass(sampleRate, 650);
        }

        // time is on the audio clock. If it's already gone by, the note starts right away, but still ends when it should.
        // ringOn is how much longer it may ring if nothing else is played: when the next strum comes a little late,
        // there shouldn't be a hole before it.
        public void Play(double time, double length, int[] onStrings, int[] pitches, Touch touch, double ringOn = 0.0)
        {
            lock (door) arriving.Add(new Note { time = time, length = length, strings = onStrings, pitches = pitches, touch = touch, ringOn = ringOn });
        }

        public void Stop()
        {
            lock (door)
            {
                arriving.Clear();
                silence = true;
            }
        }

        // Before every buffer.
        public void Receive()
        {
            lock (door)
            {
                if (silence)
                {
                    coming.Clear();
                    strings.MuteAll();
                    Array.Clear(samplesLeft, 0, samplesLeft.Length);
                    silence = false;
                }
                coming.AddRange(arriving);
                arriving.Clear();
            }
        }

        // time is the audio clock's time of this sample.
        public float NextSample(double time)
        {
            for (int i = 0; i < coming.Count; i++)
            {
                if (coming[i].time > time) continue;
                Start(coming[i], time);
                coming.RemoveAt(i--);
            }
            for (int voice = 0; voice < samplesLeft.Length; voice++)
                if (samplesLeft[voice] > 0 && --samplesLeft[voice] == 0) strings.Mute(voice);

            float sample = strings.NextSample();
            float muffled = dark.Process(sample);
            darkness += ((isPalm ? 1f : 0f) - darkness) * DarkBlend;
            return sample + (muffled * 1.5f - sample) * darkness;
        }

        void Start(Note note, double now)
        {
            bool harmonic = note.touch == Touch.Harmonic;
            isPalm = note.touch == Touch.Palm || note.touch == Touch.Dead;
            double seconds = note.touch == Touch.Palm ? Math.Min(PalmSeconds, note.length)
                           : note.touch == Touch.Choked ? ChokedSeconds
                           : note.touch == Touch.Dead ? DeadSeconds
                           : note.time > 0.0 ? Math.Max(LeastSeconds, note.time + note.length - now) : note.length; // 0 is "right away"
            double ringOn = note.touch == Touch.Open ? note.ringOn : 0.0;

            // The next strum ends a squeal, and whatever should have ended already.
            if (!harmonic)
                for (int voice = 0; voice < samplesLeft.Length; voice++)
                    if (voice >= stringCount || samplesLeft[voice] <= overtime[voice]) End(voice);

            for (int i = 0; i < note.strings.Length; i++)
            {
                int voice = note.strings[i] + (harmonic ? stringCount : 0);
                strings.Pluck(voice, note.pitches[i]);
                overtime[voice] = (int)(ringOn * sampleRate);
                samplesLeft[voice] = Math.Max(1, (int)(seconds * sampleRate)) + overtime[voice];
            }
        }

        void End(int voice)
        {
            if (samplesLeft[voice] <= 0) return;
            samplesLeft[voice] = 0;
            strings.Mute(voice);
        }
    }
}
