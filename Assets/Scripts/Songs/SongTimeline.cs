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
        public int firstStep, steps; // in 16ths from the start of the song
        public double beat, seconds, secondsPerStep;
    }

    public class TimelineTrack
    {
        public const short Mute = -1, Hold = -2;

        public string name, instrument;
        public int strings;
        public short[] actions; // [step * strings + string]: a pitch to pluck, Mute or Hold
        public bool[] amp;      // per measure: amp on or off
        public List<SongNote> notes = new List<SongNote>();
    }

    // A song laid out in time. Everything that follows a song reads this: the sound, and later the band,
    // the crowd, the lights and the rhythm game. It never changes; after an edit, make a new one.
    public class SongTimeline
    {
        public const int StepsPerBeat = 4;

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
                double secondsPerStep = 60.0 / section.tempo / StepsPerBeat;
                sections[i] = new TimelineSection
                {
                    kind = section.kind, genre = GenreOf(song, section), tempo = section.tempo, beatsPerMeasure = section.beatsPerMeasure,
                    firstMeasure = allMeasures.Count, measures = section.Measures, beat = beats, seconds = length
                };
                for (int m = 0; m < section.Measures; m++)
                {
                    int count = section.beatsPerMeasure * StepsPerBeat;
                    allMeasures.Add(new TimelineMeasure
                    {
                        section = i, firstStep = steps, steps = count, beat = beats, seconds = length, secondsPerStep = secondsPerStep
                    });
                    steps += count;
                    beats += section.beatsPerMeasure;
                    length += count * secondsPerStep;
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
            return measure.beat + (seconds - measure.seconds) / measure.secondsPerStep / StepsPerBeat;
        }

        // ---------- Building ----------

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
                for (int step = 0; step < measure.steps; step++)
                {
                    int action = (measure.firstStep + step) * track.strings + s;
                    TabCell cell = riff != null && s < riff.StringCount ? riff.Get(s, bar.bar * riff.StepsPerMeasure + step) : TabCell.Rest;

                    if (cell.type == CellType.Fret)
                    {
                        int pitch = riff.GetPitch(s, cell.fret);
                        track.actions[action] = (short)pitch;
                        ringing[s] = track.notes.Count;
                        track.notes.Add(new SongNote
                        {
                            beat = measure.beat + step / (double)StepsPerBeat, beats = 1.0 / StepsPerBeat,
                            seconds = measure.seconds + step * measure.secondsPerStep, length = measure.secondsPerStep,
                            stringIndex = s, fret = cell.fret, pitch = pitch
                        });
                    }
                    else if (cell.type == CellType.Link && ringing[s] >= 0)
                    {
                        track.actions[action] = TimelineTrack.Hold;
                        SongNote note = track.notes[ringing[s]];
                        note.beats += 1.0 / StepsPerBeat;
                        note.length += measure.secondsPerStep;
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
