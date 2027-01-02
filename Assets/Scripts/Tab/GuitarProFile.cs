using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace Shredmancer.Tab
{
    // Reads a tab made with Guitar Pro 7 or 8 (.gp). That's a zip file with the music in Content/score.gpif.
    // This only says what's in the file. TabImport turns it into riffs. (No Unity code.)
    //
    // In score.gpif nothing is written twice: bars point to voices, voices to beats, and beats to notes and a rhythm.
    public class GuitarProFile
    {
        const long MostBytes = 64 * 1024 * 1024; // of unpacked music; a long song is less than 1 MB

        public class Note
        {
            public double start, length;  // in 16ths, from the start of its bar
            public int line;              // 0 = the thickest string
            public int fret;
            public bool isTied;           // keeps the note before it ringing
            public bool isPalmMuted;
            public bool isDead, isGrace;  // x in the tab, and the tiny notes before a beat
            public readonly List<string> techniques = new List<string>();
        }

        public class Track
        {
            public string name;
            public string type;           // like "electricGuitar" or "drumKit"
            public int[] tuning;          // thickest string first, with the capo on
            public bool isClean;
            public List<Note>[] bars;

            public bool IsDrums => type.IndexOf("drum", StringComparison.OrdinalIgnoreCase) >= 0 || type.IndexOf("percussion", StringComparison.OrdinalIgnoreCase) >= 0;
            public bool IsBass => type.IndexOf("bass", StringComparison.OrdinalIgnoreCase) >= 0;
            public bool IsGuitar => !IsDrums && !IsBass && tuning.Length >= 4;
            public int BarsPlayed => bars.Count(bar => bar.Count > 0);
        }

        public class Bar
        {
            public int beats, beatUnit;   // 7 and 8 for 7/8
            public double tempo;          // quarter notes per minute, at the start of the bar
            public bool tempoChangesInside;
            public bool startsSection;    // it has a section name, or there's a double bar line before it
            public string sectionName = "";
        }

        public string title = "";
        public readonly List<Bar> bars = new List<Bar>();
        public readonly List<Track> tracks = new List<Track>();

        // Throws an exception that says what's wrong if this isn't a tab it can read.
        public static GuitarProFile Open(string path)
        {
            string type = Path.GetExtension(path).ToLowerInvariant();
            if (type == ".gpx" || type == ".gp5" || type == ".gp4" || type == ".gp3")
                throw new FormatException($"{type} files are from an older Guitar Pro. Open it in Guitar Pro 7 or 8 and save it as .gp first");
            try
            {
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var zip = new ZipArchive(file, ZipArchiveMode.Read))
                {
                    ZipArchiveEntry score = zip.GetEntry("Content/score.gpif") ?? throw new FormatException("there's no music in it");
                    if (score.Length > MostBytes) throw new FormatException("it's far too big for a tab");
                    using (Stream music = score.Open()) return Read(music);
                }
            }
            catch (InvalidDataException)
            {
                throw new FormatException("it isn't a Guitar Pro 7 or 8 file");
            }
            catch (XmlException)
            {
                throw new FormatException("the file is damaged");
            }
        }

        static GuitarProFile Read(Stream music)
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, CheckCharacters = false, MaxCharactersInDocument = MostBytes };
            using (XmlReader reader = XmlReader.Create(music, settings)) return new GuitarProFile(XDocument.Load(reader).Root);
        }

        readonly Dictionary<string, XElement> barsById, voices, beats, notes, rhythms;

        GuitarProFile(XElement score)
        {
            barsById = ById(score, "Bars");
            voices = ById(score, "Voices");
            beats = ById(score, "Beats");
            notes = ById(score, "Notes");
            rhythms = ById(score, "Rhythms");
            title = Text(score.Element("Score"), "Title");

            List<XElement> masterBars = score.Element("MasterBars")?.Elements("MasterBar").ToList() ?? new List<XElement>();
            if (masterBars.Count == 0) throw new FormatException("there's no music in it");
            ReadBars(masterBars, score.Element("MasterTrack"));

            // Every master bar lists one bar for each staff. A piano has two, so count along.
            int staff = 0;
            foreach (XElement track in score.Element("Tracks")?.Elements("Track") ?? Enumerable.Empty<XElement>())
            {
                tracks.Add(ReadTrack(track, masterBars, staff));
                staff += Math.Max(1, track.Element("Staves")?.Elements("Staff").Count() ?? 1);
            }
        }

        // ---------- Bars ----------

        void ReadBars(List<XElement> masterBars, XElement masterTrack)
        {
            var tempos = new Dictionary<int, List<(double position, double tempo)>>();
            foreach (XElement change in masterTrack?.Element("Automations")?.Elements("Automation") ?? Enumerable.Empty<XElement>())
            {
                if (Text(change, "Type") != "Tempo") continue;
                string[] value = Words(Text(change, "Value"));
                if (value.Length == 0) continue;
                int bar = (int)Number(Text(change, "Bar"));
                if (!tempos.TryGetValue(bar, out var inBar)) tempos[bar] = inBar = new List<(double, double)>();
                inBar.Add((Number(Text(change, "Position")), Number(value[0]) * QuartersPerCount(value.Length > 1 ? value[1] : "2")));
            }

            double tempo = 120.0;
            bool sectionNext = true;
            for (int i = 0; i < masterBars.Count; i++)
            {
                string[] time = Text(masterBars[i], "Time").Split('/');
                if (time.Length != 2) throw new FormatException($"bar {i + 1} has no time signature");
                var bar = new Bar { beats = (int)Number(time[0]), beatUnit = (int)Number(time[1]), startsSection = sectionNext };
                if (bar.beats < 1 || bar.beatUnit < 1) throw new FormatException($"bar {i + 1} has no time signature");

                XElement section = masterBars[i].Element("Section");
                if (section != null)
                {
                    bar.startsSection = true;
                    bar.sectionName = Text(section, "Text") != "" ? Text(section, "Text") : Text(section, "Letter");
                }
                sectionNext = masterBars[i].Element("DoubleBar") != null;

                bar.tempo = tempo;
                if (tempos.TryGetValue(i, out var changes))
                    foreach ((double position, double newTempo) in changes.OrderBy(change => change.position))
                    {
                        if (position <= 0.0) bar.tempo = newTempo;
                        else bar.tempoChangesInside = true;
                        tempo = newTempo;
                    }
                bars.Add(bar);
            }
        }

        // What a tempo counts: eighths, quarters, dotted quarters, halves or dotted halves.
        static double QuartersPerCount(string unit)
        {
            switch (unit)
            {
                case "1": return 0.5;
                case "3": return 1.5;
                case "4": return 2.0;
                case "5": return 3.0;
                default: return 1.0;
            }
        }

        // ---------- Tracks ----------

        Track ReadTrack(XElement element, List<XElement> masterBars, int staff)
        {
            var track = new Track
            {
                name = Text(element, "Name"),
                type = Text(element.Element("InstrumentSet"), "Type"),
                tuning = ReadTuning(element.Element("Staves")?.Element("Staff")?.Element("Properties")),
                bars = new List<Note>[masterBars.Count]
            };
            // General MIDI guitars: 24 to 28 are acoustic, clean and muted, 29 and up are overdriven.
            string program = element.Descendants("Program").FirstOrDefault()?.Value ?? "";
            track.isClean = int.TryParse(program, out int number) && number >= 24 && number <= 28;

            for (int i = 0; i < masterBars.Count; i++)
            {
                track.bars[i] = new List<Note>();
                string[] ids = Words(Text(masterBars[i], "Bars"));
                if (track.IsGuitar && staff < ids.Length && ids[staff] != "-1") ReadBar(Find(barsById, ids[staff]), track.bars[i]);
            }
            return track;
        }

        static int[] ReadTuning(XElement properties)
        {
            int capo = (int)Number(Property(properties, "CapoFret")?.Element("Fret")?.Value ?? "0");
            return Words(Property(properties, "Tuning")?.Element("Pitches")?.Value ?? "").Select(pitch => (int)Number(pitch) + capo).ToArray();
        }

        void ReadBar(XElement bar, List<Note> into)
        {
            foreach (string voice in Words(Text(bar, "Voices")))
            {
                if (voice == "-1") continue;
                double time = 0.0;
                foreach (string id in Words(Text(Find(voices, voice), "Beats")))
                {
                    XElement beat = Find(beats, id);
                    bool isGrace = beat.Element("GraceNotes") != null;
                    double length = isGrace ? 0.0 : LengthOf(Find(rhythms, beat.Element("Rhythm")?.Attribute("ref")?.Value ?? ""));
                    foreach (string note in Words(Text(beat, "Notes"))) into.Add(ReadNote(Find(notes, note), beat, time, length, isGrace));
                    time += length;
                }
            }
        }

        static Note ReadNote(XElement element, XElement beat, double start, double length, bool isGrace)
        {
            XElement properties = element.Element("Properties");
            var note = new Note
            {
                start = start, length = length, isGrace = isGrace,
                line = (int)Number(Property(properties, "String")?.Element("String")?.Value ?? "-1"),
                fret = (int)Number(Property(properties, "Fret")?.Element("Fret")?.Value ?? "-1"),
                isTied = element.Element("Tie")?.Attribute("destination")?.Value == "true",
                isDead = Property(properties, "Muted") != null,
                isPalmMuted = Property(properties, "PalmMuted") != null
            };

            void Add(bool has, string technique)
            {
                if (has) note.techniques.Add(technique);
            }
            Add(Property(properties, "HopoOrigin") != null, "hammer-ons and pull-offs");
            Add(Property(properties, "Slide") != null, "slides");
            Add(Property(properties, "Bended") != null, "bends");
            Add(element.Element("Vibrato") != null, "vibrato");
            Add(Property(properties, "Tapped") != null || Property(properties, "LeftHandTapped") != null, "taps");
            Add(Property(properties, "Harmonic") != null || Property(properties, "HarmonicType") != null, "harmonics");
            Add(element.Element("Trill") != null, "trills");
            Add(beat.Element("Tremolo") != null, "tremolo picking");
            Add(Property(beat.Element("Properties"), "WhammyBar") != null, "whammy bar");
            Add(element.Element("LetRing") != null, "let ring");
            Add(element.Element("Accent") != null, "accents");
            return note;
        }

        // In 16ths.
        static double LengthOf(XElement rhythm)
        {
            double length;
            switch (Text(rhythm, "NoteValue"))
            {
                case "Long": length = 64.0; break;
                case "DoubleWhole": length = 32.0; break;
                case "Whole": length = 16.0; break;
                case "Half": length = 8.0; break;
                case "Quarter": length = 4.0; break;
                case "Eighth": length = 2.0; break;
                case "16th": length = 1.0; break;
                case "32nd": length = 0.5; break;
                case "64th": length = 0.25; break;
                case "128th": length = 0.125; break;
                case "256th": length = 0.0625; break;
                default: throw new FormatException($"it has a note length the game doesn't know (\"{Text(rhythm, "NoteValue")}\")");
            }
            int dots = (int)Number(rhythm.Element("AugmentationDot")?.Attribute("count")?.Value ?? "0");
            length *= 2.0 - Math.Pow(0.5, Math.Max(0, dots));
            foreach (string name in new[] { "PrimaryTuplet", "SecondaryTuplet" })
            {
                XElement tuplet = rhythm.Element(name);
                double num = Number(tuplet?.Attribute("num")?.Value ?? "1"), den = Number(tuplet?.Attribute("den")?.Value ?? "1");
                if (num > 0.0 && den > 0.0) length *= den / num; // 3 in the time of 2
            }
            return length;
        }

        // ---------- Reading the XML ----------

        static Dictionary<string, XElement> ById(XElement score, string list)
        {
            var found = new Dictionary<string, XElement>();
            foreach (XElement element in score.Element(list)?.Elements() ?? Enumerable.Empty<XElement>())
                found[element.Attribute("id")?.Value ?? ""] = element;
            return found;
        }

        static XElement Find(Dictionary<string, XElement> list, string id) =>
            list.TryGetValue(id, out XElement element) ? element : throw new FormatException("a piece of the music is missing");

        static XElement Property(XElement properties, string name) =>
            properties?.Elements("Property").FirstOrDefault(property => property.Attribute("name")?.Value == name);

        static string Text(XElement parent, string child) => parent?.Element(child)?.Value.Trim() ?? "";

        static string[] Words(string text) => text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

        static double Number(string text) =>
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? number : throw new FormatException($"\"{text}\" should be a number");
    }
}
