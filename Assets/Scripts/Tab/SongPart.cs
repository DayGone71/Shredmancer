using System;
using System.Text;

namespace Shredmancer.Tab
{
    // A riff as it's written to a file. Each guitar string is one line of text, so a file can be
    // read and edited by hand:  "0 - - 2 | L - - -"   (number = fret, L = link, - = rest)
    [Serializable]
    public class SongPart
    {
        public const int CurrentVersion = 1;
        const int MaxMeasures = 64;

        public int version = CurrentVersion;
        public string name;
        public string instrument = Instruments.Guitar; // one of Instruments.All
        public string genre = Genres.None; // one of Genres.All, or empty
        public bool amp = true; // false = clean guitar
        public bool imported;    // from a tab file
        public int tempo;
        public int stepsPerBeat;
        public int beatsPerMeasure;
        public int measures;
        public int frets;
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
                stepsPerBeat = riff.stepsPerBeat,
                beatsPerMeasure = riff.beatsPerMeasure,
                measures = riff.measures,
                frets = riff.maxFret,
                tuning = (int[])riff.tuning.Clone(),
                strings = new string[riff.StringCount]
            };

            for (int s = 0; s < riff.StringCount; s++)
            {
                var line = new StringBuilder();
                for (int step = 0; step < riff.StepCount; step++)
                {
                    if (step > 0) line.Append(step % riff.StepsPerMeasure == 0 ? " | " : " ");
                    TabCell cell = riff.Get(s, step);
                    if (cell.type == CellType.Fret) line.Append(cell.fret);
                    else line.Append(cell.type == CellType.Link ? 'L' : '-');
                }
                part.strings[s] = line.ToString();
            }
            return part;
        }

        // Throws a FormatException that says what's wrong if the file has been damaged.
        public Riff ToRiff()
        {
            Check(version <= CurrentVersion, "it was made by a newer version of the game");
            Check(version >= 1 && tuning != null && strings != null, "it isn't a riff file");
            Check(tuning.Length >= 1 && tuning.Length <= 12, "it has an impossible number of strings");
            Check(strings.Length == tuning.Length, "the tuning and the tab have different numbers of strings");
            Check(measures >= 1 && measures <= MaxMeasures, "it has an impossible number of measures");
            Check(stepsPerBeat >= 1 && stepsPerBeat <= 16 && beatsPerMeasure >= 1 && beatsPerMeasure <= 16, "the time signature is wrong");
            Check(frets >= 1 && frets <= 36, "the fret count is wrong");
            foreach (int pitch in tuning) Check(pitch >= 0 && pitch <= 127, "the tuning is wrong");

            string player = string.IsNullOrEmpty(instrument) ? Instruments.Guitar : instrument; // older files don't have one
            Check(Instruments.IsKnown(player), $"there's no instrument called \"{instrument}\"");

            var riff = new Riff(tuning, measures, frets)
            {
                instrument = player,
                tempo = Math.Max(Riff.MinTempo, Math.Min(Riff.MaxTempo, tempo)),
                genre = genre ?? Genres.None, // older files don't have one
                ampOn = amp,
                imported = imported,
                stepsPerBeat = stepsPerBeat,
                beatsPerMeasure = beatsPerMeasure
            };
            riff.cells = new TabCell[riff.StringCount * riff.StepCount];

            for (int s = 0; s < riff.StringCount; s++)
            {
                string[] steps = (strings[s] ?? "").Split(new[] { ' ', '|' }, StringSplitOptions.RemoveEmptyEntries);
                Check(steps.Length == riff.StepCount, $"string {s + 1} has {steps.Length} steps instead of {riff.StepCount}");
                for (int step = 0; step < steps.Length; step++)
                    riff.cells[s * riff.StepCount + step] = ReadCell(steps[step], s, step, frets);
            }
            return riff;
        }

        static TabCell ReadCell(string text, int s, int step, int frets)
        {
            if (text == "-") return TabCell.Rest;
            if (text == "L") return TabCell.Linked;
            Check(int.TryParse(text, out int fret) && fret >= 0 && fret <= frets,
                  $"\"{text}\" on string {s + 1}, step {step + 1} isn't a fret on this guitar");
            return TabCell.Note(fret);
        }

        static void Check(bool ok, string problem)
        {
            if (!ok) throw new FormatException(problem);
        }
    }
}
