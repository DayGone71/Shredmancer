using System;
using System.Collections.Generic;
using Shredmancer.Tab;

namespace Shredmancer.Songs
{
    // One row of the song: a player who plays blocks written for their instrument.
    public class SongTrack
    {
        public string name;       // unique in the song, for example "Rhythm guitar"
        public string instrument; // one of Instruments.All

        public SongTrack(string name, string instrument)
        {
            this.name = name;
            this.instrument = instrument;
        }
    }

    // What one track plays in one measure: one measure of a block, or nothing.
    public struct SongBar
    {
        public string block; // the riff's name, null for silence
        public int bar;      // which measure of it, from 0

        public bool IsEmpty => string.IsNullOrEmpty(block);

        // True if this bar carries on where the other one ended, so notes can ring across the bar line.
        public bool Continues(SongBar before) => !IsEmpty && block == before.block && bar == before.bar + 1;
    }

    // A stretch of the song with one time signature and one tempo.
    public class SongSection
    {
        public string kind = SectionKinds.Verse;
        public int tempo = 120;
        public int beatsPerMeasure = 4;
        public List<SongBar>[] bars; // one list per track, all the same length

        public int Measures => bars[0].Count;

        public SongSection(int trackCount, int measures)
        {
            bars = new List<SongBar>[trackCount];
            for (int t = 0; t < trackCount; t++) bars[t] = new List<SongBar>(new SongBar[measures]);
        }

        public bool IsEmpty => Array.TrueForAll(bars, row => row.TrueForAll(bar => bar.IsEmpty));

        // Cuts off the end, or adds silence to it.
        public void SetMeasures(int count)
        {
            foreach (List<SongBar> row in bars)
            {
                if (row.Count > count) row.RemoveRange(count, row.Count - count);
                while (row.Count < count) row.Add(default);
            }
        }

        public SongSection Copy()
        {
            var copy = (SongSection)MemberwiseClone();
            copy.bars = Array.ConvertAll(bars, row => new List<SongBar>(row));
            return copy;
        }
    }

    public static class SectionKinds
    {
        public const string Verse = "Verse";

        public static readonly string[] All =
        {
            "Intro", "Riff", Verse, "Pre-chorus", "Chorus", "Bridge", "Breakdown", "Solo", "Fill", "Interlude", "Outro"
        };

        // For naming parts. A plain riff only gets a number.
        public static string ShortName(string kind)
        {
            switch (kind)
            {
                case "Intro": return "Int";
                case "Riff": return "";
                case Verse: return "Ver";
                case "Pre-chorus": return "Pre";
                case "Chorus": return "Chor";
                case "Breakdown": return "Break";
                case "Interlude": return "Inter";
                case "Outro": return "Out";
                default: return kind;
            }
        }
    }

    // A song is pure data, like a riff: sections in order, and which block every track plays in every measure.
    // Measures are counted through the whole song. To read or play it, turn it into a SongTimeline.
    public class Song
    {
        public const int NewSectionMeasures = 4;
        public const int MaxMeasuresInSection = 64;

        public List<SongTrack> tracks = new List<SongTrack>();
        public List<SongSection> sections = new List<SongSection>();
        readonly Dictionary<string, Riff> blocks = new Dictionary<string, Riff>();
        // Blocks that had to stay as they were when their riff was changed, and what's different about the new version.
        readonly Dictionary<string, string> outdated = new Dictionary<string, string>();

        public static Song CreateNew()
        {
            var song = new Song();
            song.tracks.Add(new SongTrack("Lead guitar", Instruments.Guitar));
            song.tracks.Add(new SongTrack("Rhythm guitar", Instruments.Guitar));
            song.tracks.Add(new SongTrack("Bass", Instruments.Bass));
            song.tracks.Add(new SongTrack("Drums", Instruments.Drums));
            song.sections.Add(new SongSection(song.tracks.Count, NewSectionMeasures) { kind = "Intro" });
            return song;
        }

        // The riffs themselves are shared with the copy, because a song only ever replaces them whole.
        public Song Copy()
        {
            var copy = new Song { tracks = new List<SongTrack>(tracks), sections = sections.ConvertAll(section => section.Copy()) };
            foreach (KeyValuePair<string, Riff> block in blocks) copy.blocks[block.Key] = block.Value;
            foreach (KeyValuePair<string, string> block in outdated) copy.outdated[block.Key] = block.Value;
            return copy;
        }

        // ---------- Reading ----------

        public int MeasureCount
        {
            get
            {
                int count = 0;
                foreach (SongSection section in sections) count += section.Measures;
                return count;
            }
        }

        public bool IsEmpty => sections.TrueForAll(section => section.IsEmpty);

        // Which section a measure is in, and which measure of that section it is.
        public int SectionAt(int measure, out int inside)
        {
            inside = measure;
            for (int i = 0; i < sections.Count; i++)
            {
                if (inside < sections[i].Measures) return i;
                inside -= sections[i].Measures;
            }
            throw new ArgumentOutOfRangeException(nameof(measure));
        }

        public int FirstMeasureOf(int section)
        {
            int measure = 0;
            for (int i = 0; i < section; i++) measure += sections[i].Measures;
            return measure;
        }

        public SongBar BarAt(int track, int measure)
        {
            SongSection section = sections[SectionAt(measure, out int inside)];
            return section.bars[track][inside];
        }

        // The riff behind a block's name. Guitar, bass and drums each have their own names.
        public Riff GetBlock(string instrument, string name) =>
            name != null && blocks.TryGetValue(Key(instrument, name), out Riff riff) ? riff : null;

        public void SetBlock(string name, Riff riff)
        {
            blocks[Key(riff.instrument, name)] = riff;
            outdated.Remove(Key(riff.instrument, name));
        }

        // How the saved riff differs from this old version of it, like "2 measures instead of 4". Null if the block is up to date.
        public string WhyOutdated(string instrument, string name) =>
            name != null && outdated.TryGetValue(Key(instrument, name), out string why) ? why : null;

        public void MarkOutdated(string instrument, string name, string why) => outdated[Key(instrument, name)] = why;
        public void ClearOutdated() => outdated.Clear();

        public bool Plays(string instrument, string name) => BlocksInUse().Contains((instrument, name));

        static string Key(string instrument, string name) => instrument + "/" + name;

        // Everywhere in the song. Returns false if it doesn't have this block.
        public bool RenameBlock(string instrument, string from, string to)
        {
            if (from == to || !blocks.TryGetValue(Key(instrument, from), out Riff riff)) return false;
            blocks.Remove(Key(instrument, from));
            blocks[Key(instrument, to)] = riff;
            if (outdated.TryGetValue(Key(instrument, from), out string why))
            {
                outdated.Remove(Key(instrument, from));
                outdated[Key(instrument, to)] = why;
            }
            foreach (SongSection section in sections)
                for (int t = 0; t < tracks.Count; t++)
                {
                    if (tracks[t].instrument != instrument) continue;
                    List<SongBar> row = section.bars[t];
                    for (int m = 0; m < row.Count; m++)
                        if (row[m].block == from) row[m] = new SongBar { block = to, bar = row[m].bar };
                }
            return true;
        }

        // The tracks with this instrument that play something, the one that plays most first.
        public List<int> TracksPlaying(string instrument)
        {
            var playing = new List<int>();
            var bars = new int[tracks.Count];
            for (int t = 0; t < bars.Length; t++)
            {
                if (tracks[t].instrument != instrument) continue;
                foreach (SongSection section in sections) bars[t] += section.bars[t].FindAll(bar => !bar.IsEmpty).Count;
                if (bars[t] > 0) playing.Add(t);
            }
            playing.Sort((a, b) => bars[a] != bars[b] ? bars[b].CompareTo(bars[a]) : a.CompareTo(b));
            return playing;
        }

        // Every block that is played somewhere, once each: instrument and name.
        public List<(string instrument, string name)> BlocksInUse()
        {
            var used = new List<(string, string)>();
            for (int t = 0; t < tracks.Count; t++)
                foreach (SongSection section in sections)
                    foreach (SongBar bar in section.bars[t])
                        if (!bar.IsEmpty && !used.Contains((tracks[t].instrument, bar.block))) used.Add((tracks[t].instrument, bar.block));
            return used;
        }

        // ---------- Placing blocks ----------

        // Puts a block on a track, over whatever was there. The section grows if the block doesn't fit.
        // An empty section takes on the block's time signature and tempo.
        // Returns an empty text, or why it can't go there.
        public string Place(int track, int measure, string name, Riff riff)
        {
            SongSection section = sections[SectionAt(measure, out int inside)];
            if (riff.stepsPerBeat != SongTimeline.StepsPerBeat) return $"\"{name}\" isn't written in 16ths.";
            if (section.IsEmpty)
            {
                section.beatsPerMeasure = riff.beatsPerMeasure;
                section.tempo = riff.tempo;
            }
            else if (section.beatsPerMeasure != riff.beatsPerMeasure)
                return $"\"{name}\" is in {riff.beatsPerMeasure}/4 and this section is in {section.beatsPerMeasure}/4. Put it in a section of its own (I).";
            if (inside + riff.measures > MaxMeasuresInSection) return "This section is full. Start a new one (I).";

            SetBlock(name, riff);
            if (inside + riff.measures > section.Measures) section.SetMeasures(inside + riff.measures);
            for (int i = 0; i < riff.measures; i++) section.bars[track][inside + i] = new SongBar { block = name, bar = i };
            return "";
        }

        public void Clear(int track, int measure)
        {
            SongSection section = sections[SectionAt(measure, out int inside)];
            section.bars[track][inside] = default;
        }

        // Keeps playing the block at this measure (or the last one before it) in the empty measures after it,
        // up to the end of the section. Measures that already have something, like a fill, stay as they are.
        // Returns false if there was nothing to repeat or nowhere to put it.
        public bool Repeat(int track, int measure)
        {
            SongSection section = sections[SectionAt(measure, out int inside)];
            List<SongBar> row = section.bars[track];
            while (inside >= 0 && row[inside].IsEmpty) inside--;
            if (inside < 0) return false;

            SongBar source = row[inside];
            int length = GetBlock(tracks[track].instrument, source.block).measures;
            bool changed = false;
            for (int m = inside + 1; m < row.Count; m++)
            {
                if (!row[m].IsEmpty) continue;
                row[m] = new SongBar { block = source.block, bar = (source.bar + m - inside) % length };
                changed = true;
            }
            return changed;
        }
    }
}
