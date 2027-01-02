using System;
using System.Collections.Generic;
using Shredmancer.Tab;

namespace Shredmancer.Songs
{
    // One note of a song. Beats are quarter notes, counted from the start of the song.
    public struct SongNote
    {
        public double beat, beats;      // when, and how long
        public double seconds, length;  // the same in seconds
        public int stringIndex, fret, pitch; // for drums, pitch says which piece of the kit
        public bool palmMuted;
    }

    public class TimelineSection
    {
        public string kind;   // one of SectionKinds.All
        public string genre;  // of the first guitar riff in it that has one, otherwise Genres.None
        public int tempo, beatsPerMeasure;
        public int firstMeasure, measures;
        public double beat, seconds, length; // start in beats, start in seconds, length in seconds
    }

    public class TimelineMeasure
    {
        public int section;
        public int firstStep, steps; // counted from the start of the song. There's one wherever any track has one.
        public long[] starts;        // of those steps, in ticks from the start of the measure, and the end
        public double beat, seconds, secondsPerBeat;

        // How far into the measure a step is, from 0 to 1.
        public float ShareOf(int step) => starts[step < steps ? step : 0] / (float)starts[steps];
    }

    public class TimelineTrack
    {
        public const short Mute = -1, Hold = -2;

        public string name, instrument;
        public int strings;
        public const short Palm = 256;  // added to the pitch of a palm muted note
        public short[] actions; // [step * strings + string]: a pitch to pluck, Mute or Hold
        public bool[] amp;      // per measure: amp on or off
        public List<SongNote> notes = new List<SongNote>();
    }

    // A song laid out in time. Everything that follows a song reads this: the sound, and later the band,
    // the crowd, the lights and the rhythm game. It never changes; after an edit, make a new one.
    public class SongTimeline
    {
        public readonly TimelineSection[] sections;
        public readonly TimelineMeasure[] measures;
        public readonly TimelineTrack[] tracks;
        public readonly int steps;
        public readonly double beats, length; // the whole song, in beats and in seconds

        public SongTimeline(Song song)
        {
            sections = new TimelineSection[song.sections.Count];
            var allMeasures = new List<TimelineMeasure>();
            for (int i = 0; i < sections.Length; i++)
            {
                SongSection section = song.sections[i];
                double secondsPerBeat = 60.0 / section.tempo;
                sections[i] = new TimelineSection
                {
                    kind = section.kind, genre = GenreOf(song, section), tempo = section.tempo, beatsPerMeasure = section.beatsPerMeasure,
                    firstMeasure = allMeasures.Count, measures = section.Measures, beat = beats, seconds = length
                };
                for (int m = 0; m < section.Measures; m++)
                {
                    long[] starts = StepsOf(song, section, m);
                    allMeasures.Add(new TimelineMeasure
                    {
                        section = i, firstStep = steps, steps = starts.Length - 1, starts = starts, beat = beats, seconds = length, secondsPerBeat = secondsPerBeat
                    });
                    steps += starts.Length - 1;
                    beats += section.beatsPerMeasure;
                    length += section.beatsPerMeasure * secondsPerBeat;
                }
                sections[i].length = length - sections[i].seconds;
            }
            measures = allMeasures.ToArray();

            tracks = new TimelineTrack[song.tracks.Count];
            for (int t = 0; t < tracks.Length; t++)
            {
                tracks[t] = Lay(song, t);
                tracks[t].notes.Sort((a, b) => a.beat != b.beat ? a.beat.CompareTo(b.beat) : a.stringIndex.CompareTo(b.stringIndex));
            }
        }

        // ---------- Finding your place ----------

        public int MeasureAt(double seconds)
        {
            int low = 0, high = measures.Length - 1;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (measures[middle].seconds <= seconds) low = middle;
                else high = middle - 1;
            }
            return low;
        }

        public TimelineSection SectionAt(double seconds) => sections[measures[MeasureAt(seconds)].section];

        public double BeatAt(double seconds)
        {
            TimelineMeasure measure = measures[MeasureAt(seconds)];
            return measure.beat + (seconds - measure.seconds) / measure.secondsPerBeat;
        }

        // ---------- Building ----------

        // Everywhere that one of the tracks starts something in this measure, and its end.
        static long[] StepsOf(Song song, SongSection section, int measure)
        {
            var starts = new SortedSet<long> { 0, section.beatsPerMeasure * Ticks.PerBeat };
            for (int t = 0; t < song.tracks.Count; t++)
            {
                SongBar bar = section.bars[t][measure];
                Riff riff = song.GetBlock(song.tracks[t].instrument, bar.block);
                if (riff == null) continue;
                for (int step = riff.FirstStepOf(bar.bar); step < riff.FirstStepOf(bar.bar + 1); step++) starts.Add(riff.StartOf(step) - bar.bar * riff.TicksPerMeasure);
            }
            var all = new long[starts.Count];
            starts.CopyTo(all);
            return all;
        }

        static string GenreOf(Song song, SongSection section)
        {
            for (int t = 0; t < song.tracks.Count; t++)
            {
                if (song.tracks[t].instrument != Instruments.Guitar) continue;
                foreach (SongBar bar in section.bars[t])
                {
                    Riff riff = song.GetBlock(Instruments.Guitar, bar.block);
                    if (riff != null && riff.genre != Genres.None) return riff.genre;
                }
            }
            return Genres.None;
        }

        TimelineTrack Lay(Song song, int t)
        {
            string instrument = song.tracks[t].instrument;
            var track = new TimelineTrack
            {
                name = song.tracks[t].name,
                instrument = instrument,
                strings = Instruments.TuningFor(instrument).Length,
                amp = new bool[measures.Length]
            };
            foreach ((string player, string name) in song.BlocksInUse())
                if (player == instrument) track.strings = Math.Max(track.strings, song.GetBlock(player, name).StringCount);

            track.actions = new short[steps * track.strings];
            var ringing = new int[track.strings]; // which note in the list, or -1
            for (int s = 0; s < ringing.Length; s++) ringing[s] = -1;

            int measure = 0;
            foreach (SongSection section in song.sections)
            {
                SongBar before = default; // nothing rings on into a new section
                foreach (SongBar bar in section.bars[t])
                {
                    LayBar(track, measures[measure], bar, song.GetBlock(instrument, bar.block), bar.Continues(before), ringing);
                    track.amp[measure] = AmpFor(track, song.GetBlock(instrument, bar.block), measure);
                    before = bar;
                    measure++;
                }
            }
            return track;
        }

        // Silent measures keep the tone of the one before, so nothing changes while notes die away.
        static bool AmpFor(TimelineTrack track, Riff riff, int measure) =>
            riff != null ? riff.ampOn : measure > 0 && track.amp[measure - 1];

        static void LayBar(TimelineTrack track, TimelineMeasure measure, SongBar bar, Riff riff, bool continues, int[] ringing)
        {
            for (int s = 0; s < track.strings; s++)
            {
                if (!continues) ringing[s] = -1;
                int own = riff == null ? 0 : riff.FirstStepOf(bar.bar); // the riff's steps can be longer than the song's
                for (int step = 0; step < measure.steps; step++)
                {
                    int action = (measure.firstStep + step) * track.strings + s;
                    if (riff != null && step > 0)
                    {
                        long start = measure.starts[step] + bar.bar * riff.TicksPerMeasure;
                        if (own + 1 >= riff.StepCount || riff.StartOf(own + 1) > start)
                        {
                            track.actions[action] = TimelineTrack.Hold;
                            continue;
                        }
                        own++;
                    }
                    TabCell cell = riff != null && s < riff.StringCount ? riff.Get(s, own) : TabCell.Rest;
                    double beats = riff == null ? 0.0 : riff.BeatsOf(own);

                    if (cell.type == CellType.Fret)
                    {
                        int pitch = riff.GetPitch(s, cell.fret);
                        track.actions[action] = (short)(cell.palmMuted ? pitch + TimelineTrack.Palm : pitch);
                        ringing[s] = track.notes.Count;
                        double inside = Ticks.ToBeats(measure.starts[step]);
                        track.notes.Add(new SongNote
                        {
                            beat = measure.beat + inside, beats = beats,
                            seconds = measure.seconds + inside * measure.secondsPerBeat, length = beats * measure.secondsPerBeat,
                            stringIndex = s, fret = cell.fret, pitch = pitch, palmMuted = cell.palmMuted
                        });
                    }
                    else if (cell.type == CellType.Link && ringing[s] >= 0)
                    {
                        track.actions[action] = TimelineTrack.Hold;
                        SongNote note = track.notes[ringing[s]];
                        note.beats += beats;
                        note.length += beats * measure.secondsPerBeat;
                        track.notes[ringing[s]] = note;
                    }
                    else
                    {
                        track.actions[action] = TimelineTrack.Mute;
                        ringing[s] = -1;
                    }
                }
            }
        }
    }
}
