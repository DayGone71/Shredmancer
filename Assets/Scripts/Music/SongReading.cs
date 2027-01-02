using System;
using System.Collections.Generic;
using Shredmancer.Songs;
using Shredmancer.Tab;

namespace Shredmancer.Music
{
    public enum MomentKind
    {
        Drop,    // the music gets clearly bigger
        Push,    // the tempo goes up
        Twist,   // the unexpected chord in a riff, the one a musician at the bar catches
        LastHit  // the last chord of the song
    }

    // A place in a song where something happens that people react to.
    public class SongMoment
    {
        public MomentKind kind;
        public double seconds;
        public float strength; // 0 to 1
        public int measure;
    }

    // What one measure of a song feels like, everything 0 to 1 unless it says otherwise.
    public class MeasureReading
    {
        public string genre;
        public int tempo;
        public float drive;     // how much the drums push
        public float heavy;     // how much weight is in the guitars
        public float full;      // how much of the band is playing
        public float energy;    // all of that together
        public float backbeats; // snares per second
        public int timesHeard;  // how often this exact measure of the whole band came by before
    }

    // What the critic hears in a whole song: how every measure feels, and where the moments are.
    // It only reads what's written. How well it's played is up to the band.
    public class SongReading
    {
        const int Kick = 36, Snare = 38;
        const float DropAt = 0.09f; // how much bigger the music has to get to count as a drop
        const int TwistPerMeasures = 4; // at most one twist in this many measures

        public readonly SongTimeline song;
        public readonly string genre; // what the song is, taken as a whole
        public readonly MeasureReading[] measures;
        public readonly List<SongMoment> moments = new List<SongMoment>();

        public SongReading(SongTimeline song)
        {
            this.song = song;
            genre = MainGenre();
            measures = new MeasureReading[song.measures.Length];
            var heard = new Dictionary<string, int>();
            for (int m = 0; m < measures.Length; m++)
            {
                measures[m] = Read(m, out string everything);
                heard.TryGetValue(everything, out measures[m].timesHeard);
                heard[everything] = measures[m].timesHeard + 1;
            }
            FindDropsAndPushes();
            FindTwists();
            FindLastHit();
            moments.Sort((a, b) => a.seconds.CompareTo(b.seconds));
        }

        // The genre that fills most of the song. Sections without one count as this.
        string MainGenre()
        {
            var seconds = new Dictionary<string, double>();
            string most = Genres.None;
            foreach (TimelineSection section in song.sections)
            {
                if (section.genre == Genres.None) continue;
                seconds.TryGetValue(section.genre, out double soFar);
                seconds[section.genre] = soFar + section.length;
                if (most == Genres.None || seconds[section.genre] > seconds[most]) most = section.genre;
            }
            return most;
        }

        double EndOf(int m) => m + 1 < song.measures.Length ? song.measures[m + 1].seconds : song.length;

        MeasureReading Read(int m, out string everything)
        {
            TimelineMeasure measure = song.measures[m];
            TimelineSection section = song.sections[measure.section];
            double start = measure.seconds, end = EndOf(m), length = Math.Max(0.01, end - start);
            var reading = new MeasureReading { genre = section.genre != Genres.None ? section.genre : genre, tempo = section.tempo };

            int kicks = 0, snares = 0, toms = 0;
            int guitars = 0, picks = 0, chords = 0;
            float low = 0f, amp = 0f;
            bool bass = false, drums = false;
            var print = new System.Text.StringBuilder().Append(section.tempo);
            foreach (TimelineTrack track in song.tracks)
            {
                print.Append('/');
                bool plays = false;
                double lastPick = -1;
                foreach (SongNote note in track.notes)
                {
                    if (note.seconds >= end - 0.001) break;
                    if (note.seconds + note.length <= start + 0.001) continue;
                    plays = true;
                    if (note.seconds < start - 0.001) continue; // still ringing from before
                    print.Append(note.pitch).Append('@').Append(Shredmancer.Tab.Ticks.FromBeats(note.beat - measure.beat)).Append(' ');
                    if (track.instrument == Instruments.Drums)
                    {
                        if (note.pitch == Kick) kicks++;
                        else if (note.pitch == Snare) snares++;
                        else if (note.pitch == 41 || note.pitch == 45 || note.pitch == 48) toms++;
                    }
                    else if (track.instrument == Instruments.Guitar)
                    {
                        if (note.seconds > lastPick + 0.001)
                        {
                            picks++;
                            low += Clamp(1f - (note.pitch - 45) / 24f);
                        }
                        else chords++;
                        lastPick = note.seconds;
                    }
                }
                if (!plays) continue;
                if (track.instrument == Instruments.Drums) drums = true;
                else if (track.instrument == Instruments.Bass) bass = true;
                else
                {
                    guitars++;
                    if (track.amp[m]) amp = 1f;
                }
            }
            everything = print.ToString();

            reading.backbeats = (float)(snares / length);
            float hits = (float)((kicks + snares + toms) / length);
            reading.drive = Clamp((snares > 0 ? 0.25f : 0f) + 0.75f * (float)Math.Sqrt(hits / 10f));
            if (guitars > 0)
            {
                float lowness = picks > 0 ? low / picks : 0.5f, chordShare = picks > 0 ? Clamp(chords / (float)picks) : 0.5f;
                reading.heavy = (0.3f + 0.7f * amp) * (0.4f + 0.3f * lowness + 0.3f * chordShare);
            }
            reading.full = (guitars > 0 ? 0.35f : 0f) + (guitars > 1 ? 0.15f : 0f) + (bass ? 0.2f : 0f) + (drums ? 0.3f : 0f);
            reading.energy = 0.4f * reading.drive + 0.3f * reading.heavy + 0.3f * reading.full;
            return reading;
        }

        void Add(MomentKind kind, double seconds, float strength, int measure) =>
            moments.Add(new SongMoment { kind = kind, seconds = seconds, strength = Clamp(strength), measure = measure });

        void FindDropsAndPushes()
        {
            for (int s = 1; s < song.sections.Length; s++)
            {
                TimelineSection before = song.sections[s - 1], now = song.sections[s];
                float rise = Average(now) - Average(before);
                if (now.tempo >= before.tempo * 1.03f)
                    Add(MomentKind.Push, now.seconds, 0.5f + 3f * (now.tempo / (float)before.tempo - 1f), now.firstMeasure);
                else if (rise >= DropAt)
                    Add(MomentKind.Drop, now.seconds, 0.35f + 3f * (rise - DropAt), now.firstMeasure);
            }
        }

        float Average(TimelineSection section)
        {
            float sum = 0f;
            for (int m = 0; m < section.measures; m++) sum += measures[section.firstMeasure + m].energy;
            return section.measures == 0 ? 0f : sum / section.measures;
        }

        // The chord that steps furthest outside the riff: a rare one, on a strained interval, after a leap.
        void FindTwists()
        {
            TimelineTrack guitar = null;
            foreach (TimelineTrack track in song.tracks)
                if (track.instrument == Instruments.Guitar && (guitar == null || track.notes.Count > guitar.notes.Count)) guitar = track;
            if (guitar == null || guitar.notes.Count == 0) return;

            // The lowest note of every pick: that's the root people hear.
            var roots = new List<SongNote>();
            foreach (SongNote note in guitar.notes)
            {
                int last = roots.Count - 1;
                if (last < 0 || note.beat > roots[last].beat + 0.001) roots.Add(note);
                else if (note.pitch < roots[last].pitch) roots[last] = note;
            }

            var time = new double[12];
            double all = 0;
            foreach (SongNote root in roots)
            {
                time[root.pitch % 12] += root.length;
                all += root.length;
            }
            int home = 0;
            for (int p = 1; p < 12; p++) if (time[p] > time[home]) home = p;

            // How strained every distance from home sounds. The flat fifth and the flat second win, it's metal.
            float[] strain = { 0f, 0.8f, 0.2f, 0.15f, 0.6f, 0.15f, 1f, 0.05f, 0.45f, 0.5f, 0.15f, 0.65f };
            for (int first = 0; first < measures.Length; first += TwistPerMeasures)
            {
                int until = Math.Min(first + TwistPerMeasures, measures.Length);
                double start = song.measures[first].seconds, end = EndOf(until - 1);
                float best = 0f;
                double when = 0;
                for (int i = 1; i < roots.Count; i++)
                {
                    SongNote root = roots[i];
                    if (root.seconds < start - 0.001 || root.seconds >= end - 0.001 || root.pitch == roots[i - 1].pitch) continue;
                    float rare = 1f - Clamp((float)(time[root.pitch % 12] / all) * 5f);
                    float leap = Clamp(Math.Abs(root.pitch - roots[i - 1].pitch) / 7f);
                    float rings = Clamp((float)root.length / 0.6f); // too short and nobody hears it
                    float score = (0.5f * strain[(root.pitch - home + 12) % 12] + 0.25f * rare + 0.25f * leap) * (0.4f + 0.6f * rings);
                    if (score <= best + 0.001f) continue;
                    best = score;
                    when = root.seconds;
                }
                if (best > 0.4f) Add(MomentKind.Twist, when, best, song.MeasureAt(when + 0.001));
            }
        }

        void FindLastHit()
        {
            double last = -1;
            foreach (TimelineTrack track in song.tracks)
                if (track.notes.Count > 0) last = Math.Max(last, track.notes[track.notes.Count - 1].seconds);
            if (last >= 0) Add(MomentKind.LastHit, last, 0.8f, song.MeasureAt(last + 0.001));
        }

        static float Clamp(float x) => Math.Max(0f, Math.Min(1f, x));
    }
}
