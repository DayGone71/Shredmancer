using System;
using System.Collections.Generic;
using System.Text;

namespace Shredmancer.Tab
{
    // A riff as it's written to a file. Each guitar string is one line of text, so a file can be
    // read and edited by hand:  "0 - - 2 | L - - -"   (number = fret, L = link, - = rest, 0m = palm muted)
    // Normally every step is a 16th. If not, rhythm has the length of each one:  "8 16 16 8(3:2) 8(3:2) 8(3:2) 2"
    // (see NoteLength). Parts without that, and without palm mutes, are written just like before there was any.
    // If a measure doesn't add up yet, the | in the rhythm say where the measures are.
    [Serializable]
    public class SongPart
    {
        public const int CurrentVersion = 2;
        const int PlainVersion = 1; // 16ths only
        const int UnfinishedVersion = 3; // with measures that don't add up
        const int MaxMeasures = 64, PlainSteps = 4;
        const string PalmMute = "m";

        public int version = PlainVersion;
        public string name;
        public string instrument = Instruments.Guitar; // one of Instruments.All
        public string genre = Genres.None; // one of Genres.All, or empty
        public bool amp = true; // false = clean guitar
        public bool imported;    // from a tab file
        public int tempo;
        public int stepsPerBeat; // 4, or whatever an old file was written in. Doesn't count if there's a rhythm.
        public int beatsPerMeasure;
        public int measures;
        public int frets;
        public string rhythm = ""; // the length of every step, or empty
        public int[] tuning;     // MIDI pitch per string, top line of the tab first
        public string[] strings; // same order as tuning

        public static SongPart FromRiff(Riff riff, string name)
        {
            var part = new SongPart
            {
                name = name,
                instrument = riff.instrument,
                genre = riff.genre,
                amp = riff.ampOn,
                imported = riff.imported,
                tempo = riff.tempo,
                stepsPerBeat = PlainSteps,
                beatsPerMeasure = riff.beatsPerMeasure,
                rhythm = riff.IsInSixteenths && riff.IsComplete ? "" : WriteLine(riff, step => NoteLength.Write(riff.LengthOf(step))),
                measures = riff.measures,
                frets = riff.maxFret,
                tuning = (int[])riff.tuning.Clone(),
                strings = new string[riff.StringCount]
            };

            for (int s = 0; s < riff.StringCount; s++) part.strings[s] = WriteLine(riff, step => Write(riff.Get(s, step)));
            if (part.rhythm != "" || Array.Exists(riff.cells, cell => cell.palmMuted)) part.version = CurrentVersion;
            if (!riff.IsComplete) part.version = UnfinishedVersion;
            return part;
        }

        static string WriteLine(Riff riff, Func<int, string> write)
        {
            var line = new StringBuilder();
            for (int step = 0; step < riff.StepCount; step++)
            {
                if (step > 0) line.Append(step == riff.FirstStepOf(riff.MeasureOf(step)) ? " | " : " ");
                line.Append(write(step));
            }
            return line.ToString();
        }

        static string Write(TabCell cell) =>
            cell.type == CellType.Fret ? cell.fret + (cell.palmMuted ? PalmMute : "") : cell.type == CellType.Link ? "L" : "-";

        // With only full measures, so it can be played along with anything (see Riff.Fitted).
        // Throws a FormatException that says what's wrong if the file has been damaged.
        public Riff ToRiff() => ToRiffAsWritten().Fitted();

        // Just like it was saved, also if there are measures that don't add up yet.
        public Riff ToRiffAsWritten()
        {
            Check(version <= UnfinishedVersion, "it was made by a newer version of the game");
            Check(version >= 1 && tuning != null && strings != null, "it isn't a riff file");
            Check(tuning.Length >= 1 && tuning.Length <= 12, "it has an impossible number of strings");
            Check(strings.Length == tuning.Length, "the tuning and the tab have different numbers of strings");
            Check(measures >= 1 && measures <= MaxMeasures, "it has an impossible number of measures");
            Check(stepsPerBeat >= 1 && stepsPerBeat <= 16 && beatsPerMeasure >= 1 && beatsPerMeasure <= 16, "the time signature is wrong");
            Check(frets >= 1 && frets <= 36, "the fret count is wrong");
            foreach (int pitch in tuning) Check(pitch >= 0 && pitch <= 127, "the tuning is wrong");

            string player = string.IsNullOrEmpty(instrument) ? Instruments.Guitar : instrument; // older files don't have one
            Check(Instruments.IsKnown(player), $"there's no instrument called \"{instrument}\"");

            List<long> starts = ReadRhythm(out List<long> bars);
            var riff = new Riff(tuning, measures, frets, beatsPerMeasure, starts, bars)
            {
                instrument = player,
                tempo = Math.Max(Riff.MinTempo, Math.Min(Riff.MaxTempo, tempo)),
                genre = genre ?? Genres.None, // older files don't have one
                ampOn = amp,
                imported = imported
            };

            for (int s = 0; s < riff.StringCount; s++)
            {
                string[] steps = Words(strings[s]);
                Check(steps.Length == riff.StepCount, $"string {s + 1} has {steps.Length} steps instead of {riff.StepCount}");
                for (int step = 0; step < steps.Length; step++)
                    riff.cells[s * riff.StepCount + step] = ReadCell(steps[step], s, step, frets);
            }
            return riff;
        }

        static string[] Words(string line) => (line ?? "").Split(new[] { ' ', '|' }, StringSplitOptions.RemoveEmptyEntries);

        // Where every step starts. bars is null if all the measures are full.
        List<long> ReadRhythm(out List<long> bars)
        {
            bars = null;
            if (version == UnfinishedVersion) return ReadUnfinished(out bars);
            var starts = new List<long>();
            long measure = beatsPerMeasure * Ticks.PerBeat, end = measures * measure, at = 0;
            if (string.IsNullOrEmpty(rhythm))
            {
                for (int i = 0; i < measures * beatsPerMeasure * stepsPerBeat; i++) starts.Add(i * Ticks.PerBeat / stepsPerBeat);
                return starts;
            }
            foreach (string word in Words(rhythm))
            {
                long length = NoteLength.Read(word);
                Check(length > 0, $"\"{word}\" isn't the length of a note");
                Check(at < end && at / measure == (at + length - 1) / measure, $"the rhythm doesn't fit in measure {at / measure + 1}");
                starts.Add(at);
                at += length;
            }
            Check(at == end, "the rhythm is too short for its measures");
            return starts;
        }

        List<long> ReadUnfinished(out List<long> bars)
        {
            var starts = new List<long>();
            bars = new List<long>();
            long at = 0, longest = 16 * beatsPerMeasure * Ticks.PerBeat;
            foreach (string measure in (rhythm ?? "").Split('|'))
            {
                bars.Add(at);
                string[] words = Words(measure);
                Check(words.Length > 0, $"measure {bars.Count} is empty");
                foreach (string word in words)
                {
                    long length = NoteLength.Read(word);
                    Check(length > 0 && length <= longest, $"\"{word}\" isn't the length of a note");
                    starts.Add(at);
                    at += length;
                }
            }
            Check(bars.Count == measures, $"it has {bars.Count} measures instead of {measures}");
            bars.Add(at);
            return starts;
        }

        static TabCell ReadCell(string text, int s, int step, int frets)
        {
            if (text == "-") return TabCell.Rest;
            if (text == "L") return TabCell.Linked;
            string number = text.EndsWith(PalmMute, StringComparison.Ordinal) ? text.Substring(0, text.Length - PalmMute.Length) : text;
            Check(int.TryParse(number, out int fret) && fret >= 0 && fret <= frets,
                  $"\"{text}\" on string {s + 1}, step {step + 1} isn't a fret on this guitar");
            return TabCell.Note(fret, number != text);
        }

        static void Check(bool ok, string problem)
        {
            if (!ok) throw new FormatException(problem);
        }
    }
}
