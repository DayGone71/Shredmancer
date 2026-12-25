using System;
using System.Collections.Generic;
using System.Globalization;
using Shredmancer.Tab;

namespace Shredmancer.Songs
{
    // A song as it's written to a file. Every measure is a line of text, so it can be read and edited by hand:
    //   "Black Gate #2" = the second measure of Black Gate, "-" = silence.
    // The riffs are in the file too, so a song keeps working if one of them is renamed or lost.
    [Serializable]
    public class SongFile
    {
        public const int CurrentVersion = 1;
        const string Silence = "-";

        [Serializable]
        public class Track
        {
            public string name;
            public string instrument;
        }

        [Serializable]
        public class Row
        {
            public string track; // the name of the track
            public string[] bars;
        }

        [Serializable]
        public class Section
        {
            public string kind;
            public int tempo;
            public int beatsPerMeasure;
            public int measures;
            public Row[] rows; // tracks that are silent for the whole section are left out
        }

        public int version = CurrentVersion;
        public string name;
        public Track[] tracks;
        public Section[] sections;
        public SongPart[] blocks;

        public static SongFile FromSong(Song song, string name)
        {
            var file = new SongFile
            {
                name = name,
                tracks = song.tracks.ConvertAll(track => new Track { name = track.name, instrument = track.instrument }).ToArray(),
                sections = song.sections.ConvertAll(section => FromSection(song, section)).ToArray(),
                blocks = song.BlocksInUse().ConvertAll(block => SongPart.FromRiff(song.GetBlock(block.instrument, block.name), block.name)).ToArray()
            };
            return file;
        }

        static Section FromSection(Song song, SongSection section)
        {
            var rows = new List<Row>();
            for (int t = 0; t < section.bars.Length; t++)
                if (!section.bars[t].TrueForAll(bar => bar.IsEmpty))
                    rows.Add(new Row { track = song.tracks[t].name, bars = section.bars[t].ConvertAll(Write).ToArray() });
            return new Section
            {
                kind = section.kind, tempo = section.tempo, beatsPerMeasure = section.beatsPerMeasure,
                measures = section.Measures, rows = rows.ToArray()
            };
        }

        static string Write(SongBar bar) => bar.IsEmpty ? Silence : bar.block + " #" + (bar.bar + 1).ToString(CultureInfo.InvariantCulture);

        // Throws a FormatException that says what's wrong if the file has been damaged.
        public Song ToSong()
        {
            Check(version <= CurrentVersion, "it was made by a newer version of the game");
            Check(version >= 1 && tracks != null && sections != null && blocks != null, "it isn't a song file");
            Check(tracks.Length >= 1 && tracks.Length <= 16, "it has an impossible number of instruments");
            Check(sections.Length >= 1, "it has no sections");

            var song = new Song();
            foreach (Track track in tracks)
            {
                Check(Instruments.IsKnown(track.instrument), $"there's no instrument called \"{track.instrument}\"");
                Check(!song.tracks.Exists(other => other.name == track.name), $"it has two rows called \"{track.name}\"");
                song.tracks.Add(new SongTrack(track.name, track.instrument));
            }
            foreach (SongPart block in blocks) song.SetBlock(block.name, block.ToRiff());
            foreach (Section section in sections) song.sections.Add(ToSection(song, section));
            return song;
        }

        static SongSection ToSection(Song song, Section saved)
        {
            Check(saved.measures >= 1 && saved.measures <= Song.MaxMeasuresInSection, "a section has an impossible number of measures");
            Check(saved.beatsPerMeasure >= 1 && saved.beatsPerMeasure <= 16, "a time signature is wrong");
            var section = new SongSection(song.tracks.Count, saved.measures)
            {
                kind = string.IsNullOrEmpty(saved.kind) ? SectionKinds.Verse : saved.kind,
                tempo = Math.Max(Riff.MinTempo, Math.Min(Riff.MaxTempo, saved.tempo)),
                beatsPerMeasure = saved.beatsPerMeasure
            };
            foreach (Row row in saved.rows ?? new Row[0])
            {
                int t = song.tracks.FindIndex(track => track.name == row.track);
                Check(t >= 0, $"there's no row called \"{row.track}\"");
                Check(row.bars != null && row.bars.Length == saved.measures, $"a row for {row.track} doesn't have {saved.measures} measures");
                for (int m = 0; m < saved.measures; m++) section.bars[t][m] = ReadBar(song, song.tracks[t].instrument, saved, row.bars[m]);
            }
            return section;
        }

        static SongBar ReadBar(Song song, string instrument, Section section, string text)
        {
            if (string.IsNullOrEmpty(text) || text == Silence) return default;
            int mark = text.LastIndexOf(" #", StringComparison.Ordinal);
            Check(mark > 0 && int.TryParse(text.Substring(mark + 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out int _),
                  $"\"{text}\" isn't a measure of a riff");
            var bar = new SongBar { block = text.Substring(0, mark), bar = int.Parse(text.Substring(mark + 2), CultureInfo.InvariantCulture) - 1 };

            Riff riff = song.GetBlock(instrument, bar.block);
            Check(riff != null, $"the riff \"{bar.block}\" is missing");
            Check(bar.bar >= 0 && bar.bar < riff.measures, $"\"{bar.block}\" doesn't have a measure {bar.bar + 1}");
            Check(riff.beatsPerMeasure == section.beatsPerMeasure && riff.stepsPerBeat == SongTimeline.StepsPerBeat,
                  $"\"{bar.block}\" doesn't fit the time signature of its section");
            return bar;
        }

        static void Check(bool ok, string problem)
        {
            if (!ok) throw new FormatException(problem);
        }
    }
}
