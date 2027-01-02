using System;
using Shredmancer.Tab;

namespace Shredmancer.Songs
{
    public enum SongLoop { Off, Section, Song }

    // Plays a whole song: every track has its own instrument and amp, mixed to stereo.
    // Time is counted in audio samples, like TabSequencer. NextSample runs on the audio thread;
    // everything else is called from the game.
    public class SongSequencer
    {
        const float ToneSwitchSeconds = 0.01f; // a quick blend between clean and amp, so it doesn't click
        const float GuitarSpread = 0.4f;       // how far two guitars are pulled apart, left and right

        class Channel
        {
            public ITabInstrument sound;
            public StarterAmp amp;
            public float ampBlend, ampTarget;
            public float left, right;
            public volatile bool muted;
        }

        readonly Channel[] channels;
        readonly int sampleRate;

        volatile SongTimeline timeline;
        volatile bool playing;
        volatile SongLoop loop;
        volatile int startRequest = -1;
        int startDelay; // in samples; written just before startRequest
        volatile int currentMeasure, currentStep;

        // Audio thread only
        bool wasPlaying;
        int measure, step;
        long tick; // where in the measure the next step is. An edit can change which steps there are.
        double samplesUntilNextStep;

        public SongSequencer(SongTimeline song, AmpSettings knobs, int sampleRate)
        {
            timeline = song;
            this.sampleRate = sampleRate;
            channels = new Channel[song.tracks.Length];
            int guitars = Array.FindAll(song.tracks, track => track.instrument == Instruments.Guitar).Length;
            int guitar = 0;
            for (int t = 0; t < channels.Length; t++)
            {
                TimelineTrack track = song.tracks[t];
                float pan = 0f;
                if (track.instrument == Instruments.Guitar && guitars > 1) pan = guitar % 2 == 0 ? GuitarSpread : -GuitarSpread;
                float level = LevelOf(track.instrument);
                channels[t] = new Channel
                {
                    // Spare strings, in case a riff with more of them is added while it plays.
                    sound = Instruments.CreateSound(track.instrument, Math.Max(12, track.strings), sampleRate, guitar),
                    amp = new StarterAmp(knobs, sampleRate),
                    left = level * (1f - Math.Max(0f, pan)),
                    right = level * (1f + Math.Min(0f, pan))
                };
                if (track.instrument == Instruments.Guitar) guitar++;
            }
        }

        // The mix.
        static float LevelOf(string instrument) =>
            instrument == Instruments.Drums ? 0.7f : instrument == Instruments.Bass ? 1.05f : 0.85f;

        public bool IsPlaying => playing;
        public int CurrentMeasure => currentMeasure;
        public int CurrentStep => currentStep; // inside the measure, see TimelineMeasure
        public SongLoop Loop { get => loop; set => loop = value; }
        public int TrackCount => channels.Length;

        public bool IsMuted(int track) => channels[track].muted;
        public void SetMuted(int track, bool muted) => channels[track].muted = muted;

        // Swaps in an edited version, also while it's playing. It has to have the same tracks.
        public void Change(SongTimeline song) => timeline = song;

        public void Play(int fromMeasure, int delaySamples = 0)
        {
            currentMeasure = fromMeasure;
            currentStep = 0;
            startDelay = delaySamples;
            startRequest = fromMeasure;
            playing = true;
        }

        public void Stop() => playing = false;

        public void NextSample(out float left, out float right)
        {
            if (playing) Advance();
            else if (wasPlaying) MuteAll();
            wasPlaying = playing;

            left = right = 0f;
            foreach (Channel channel in channels)
            {
                float dry = channel.sound.NextSample();
                if (channel.ampBlend != channel.ampTarget)
                {
                    float change = 1f / (ToneSwitchSeconds * sampleRate);
                    channel.ampBlend = channel.ampTarget > channel.ampBlend
                        ? Math.Min(channel.ampTarget, channel.ampBlend + change)
                        : Math.Max(channel.ampTarget, channel.ampBlend - change);
                }
                float sample = dry;
                if (channel.ampBlend > 0f) sample += (channel.amp.Process(dry) - dry) * channel.ampBlend;
                if (channel.muted) continue;
                left += sample * channel.left;
                right += sample * channel.right;
            }
            left = (float)Math.Tanh(left); // rounds off the loudest moments
            right = (float)Math.Tanh(right);
        }

        void MuteAll()
        {
            foreach (Channel channel in channels) channel.sound.MuteAll();
        }

        void Advance()
        {
            int request = startRequest;
            if (request >= 0)
            {
                startRequest = -1;
                measure = request;
                tick = 0;
                samplesUntilNextStep = startDelay;
                MuteAll();
            }

            if (samplesUntilNextStep <= 0)
            {
                SongTimeline song = timeline;
                if (!FindNextStep(song))
                {
                    playing = false;
                    MuteAll();
                    return;
                }
                TimelineMeasure now = song.measures[measure];
                step = 0;
                while (now.starts[step] < tick) step++;
                long until = now.starts[step];
                if (until == tick)
                {
                    PlayStep(song);
                    currentMeasure = measure;
                    currentStep = step;
                    until = now.starts[step + 1];
                }
                samplesUntilNextStep += sampleRate * (now.secondsPerBeat * Ticks.ToBeats(until - tick));
                tick = until;
            }
            samplesUntilNextStep--;
        }

        // Moves on to the next measure when this one is done. The song may have been edited in the meantime.
        // Returns false at the end of the song.
        bool FindNextStep(SongTimeline song)
        {
            if (measure < song.measures.Length && tick < song.measures[measure].starts[song.measures[measure].steps]) return true;

            SongLoop looping = loop;
            int section = song.measures[Math.Min(measure, song.measures.Length - 1)].section;
            measure++;
            tick = 0;
            bool sectionDone = measure >= song.measures.Length || song.measures[measure].section != section;
            if (looping == SongLoop.Section && sectionDone) measure = song.sections[section].firstMeasure;
            else if (measure >= song.measures.Length)
            {
                if (looping != SongLoop.Song) return false;
                measure = 0;
            }
            return true;
        }

        void PlayStep(SongTimeline song)
        {
            int songStep = song.measures[measure].firstStep + step;
            for (int t = 0; t < channels.Length; t++)
            {
                TimelineTrack track = song.tracks[t];
                channels[t].ampTarget = track.amp[measure] ? 1f : 0f;
                for (int s = 0; s < track.strings; s++)
                {
                    short action = track.actions[songStep * track.strings + s];
                    if (action >= TimelineTrack.Palm) channels[t].sound.Pluck(s, action - TimelineTrack.Palm, true);
                    else if (action >= 0) channels[t].sound.Pluck(s, action);
                    else if (action == TimelineTrack.Mute) channels[t].sound.Mute(s);
                }
            }
        }
    }
}
