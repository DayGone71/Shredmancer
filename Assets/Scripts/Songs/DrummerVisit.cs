using System;
using System.Collections.Generic;
using Shredmancer.Music;
using Shredmancer.Tab;

namespace Shredmancer.Songs
{
    // A drummer listening to a riff in the Composer and offering parts for it. Holds what's on offer, passes
    // your suggestions on, and writes the chosen part into a song. The Composer handles the keys and the sound.
    public class DrummerVisit
    {
        public const string NameSeparator = ", "; // "Black Gate, Night Rite" is a part for Black Gate
        const int UsualMeasures = 4; // short riffs get a part this long, so the fill doesn't come around every few seconds

        class Moment { public List<DrumOffer> offers; public int selected; public bool busynessChosen; }

        public readonly Song original; // the song as it was before the drummer sat down
        public readonly int measure;   // where the riff starts being played in its section
        public string riffName { get; private set; }
        readonly Bandmate drummer;
        readonly Riff riff;
        readonly int section, guitarTrack, drumTrack;
        readonly int partMeasures, tempo;
        DrumWriter writer;
        Stack<Moment> before = new Stack<Moment>();

        List<DrumOffer> offers = new List<DrumOffer>();
        int selected;
        bool busynessChosen; // you asked for busier or calmer, so new ideas should stay near that

        // Listens to the guitar under this measure. Returns null and says why if there's nothing to play to.
        // last is a visit you walked away from. If it was about the same riff, he carries on where you left him.
        public static DrummerVisit Start(Song song, int measure, Bandmate drummer, DrummerVisit last, out string problem)
        {
            int drums = song.tracks.FindIndex(track => track.instrument == Instruments.Drums);
            int section = song.SectionAt(measure, out int inside);
            // The rhythm guitar comes last, and it's the one a drummer listens to.
            int guitar = song.tracks.FindLastIndex(track => track.instrument == Instruments.Guitar);
            while (guitar >= 0 && (song.tracks[guitar].instrument != Instruments.Guitar || song.sections[section].bars[guitar][inside].IsEmpty)) guitar--;

            problem = drums < 0 ? "This song has no drums." : guitar < 0 ? $"There's no guitar in this measure for {drummer.name} to hear." : "";
            if (problem != "") return null;

            var visit = new DrummerVisit(song, drummer, section, guitar, drums, song.sections[section].bars[guitar][inside].block);
            if (last != null && last.IsAboutTheSame(visit))
            {
                visit.CarryOn(last);
                return visit;
            }
            visit.offers = visit.writer.Offer();
            if (visit.offers.Count > 0) return visit;
            problem = $"{drummer.name} hears only silence in \"{visit.riffName}\", and approves of it.";
            return null;
        }

        DrummerVisit(Song song, Bandmate drummer, int section, int guitarTrack, int drumTrack, string riffName)
        {
            original = song;
            this.drummer = drummer;
            this.section = section;
            this.guitarTrack = guitarTrack;
            this.drumTrack = drumTrack;
            this.riffName = riffName;
            riff = song.GetBlock(Instruments.Guitar, riffName);
            List<SongBar> row = song.sections[section].bars[guitarTrack];
            measure = song.FirstMeasureOf(section) + row.FindIndex(bar => bar.block == riffName);
            partMeasures = PartLength(row);
            tempo = song.sections[section].tempo; // the song itself may change after he steps aside
            writer = new DrumWriter(riff, tempo, partMeasures, drummer);
        }

        bool IsAboutTheSame(DrummerVisit other) =>
            drummer == other.drummer && riffName == other.riffName && partMeasures == other.partMeasures && tempo == other.tempo &&
            riff.genre == other.riff.genre && riff.ToAsciiTab() == other.riff.ToAsciiTab();

        void CarryOn(DrummerVisit last)
        {
            writer = last.writer;
            before = last.before;
            offers = last.offers;
            selected = last.selected;
            busynessChosen = last.busynessChosen;
        }

        // As long as the riff keeps being played here, so the fill comes where it's needed, up to the usual length.
        int PartLength(List<SongBar> guitar)
        {
            int longest = 0, inARow = 0;
            foreach (SongBar bar in guitar)
            {
                inARow = bar.block == riffName ? inARow + 1 : 0;
                longest = Math.Max(longest, inARow);
            }
            if (longest < UsualMeasures) return longest;
            int measures = riff.measures;
            while (measures < UsualMeasures) measures += riff.measures;
            return measures;
        }

        // The riff he's playing to got another name. The original song has it already.
        public void RiffRenamed(string from, string to)
        {
            if (riffName == from) riffName = to;
        }

        public int Count => offers.Count;
        DrumOffer Current => offers[selected];

        public void Select(int index) => selected = Math.Max(0, Math.Min(offers.Count - 1, index));
        public void Move(int by) => Select(selected + by);

        // ---------- Suggestions ----------
        // These return false, and change nothing, if the drummer can't do it.

        // Three new ideas that respect what you kept on the selected one.
        public bool AskForMore()
        {
            List<DrumOffer> more = writer.Offer(Current, busynessChosen);
            if (more.Count == 0) return false;
            Remember();
            offers = more;
            selected = 0;
            return true;
        }

        public bool Change(DrumLayer layer) => Replace(writer.Change(Current, layer));

        public bool ChangeBusyness(bool busier)
        {
            if (!Replace(writer.ChangeBusyness(Current, busier))) return false;
            busynessChosen = true;
            return true;
        }

        public void ToggleKept(DrumLayer layer) => Replace(writer.ToggleKept(Current, layer));

        public bool TakeBack()
        {
            if (before.Count == 0) return false;
            Moment last = before.Pop();
            offers = last.offers;
            selected = last.selected;
            busynessChosen = last.busynessChosen;
            return true;
        }

        void Remember() => before.Push(new Moment { offers = new List<DrumOffer>(offers), selected = selected, busynessChosen = busynessChosen });

        bool Replace(DrumOffer offer)
        {
            if (offer == null) return false;
            Remember();
            offers[selected] = offer;
            return true;
        }

        // ---------- Into the song ----------

        // The original song with the selected part under every measure that plays the riff.
        public Song WithPart(string partName)
        {
            Song song = original.Copy();
            song.SetBlock(partName, PartAsRiff());
            List<SongBar> guitar = song.sections[section].bars[guitarTrack], drums = song.sections[section].bars[drumTrack];
            int length = Current.part.Measures, played = 0;
            for (int m = 0; m < guitar.Count; m++)
            {
                if (guitar[m].block != riffName)
                {
                    played = 0; // start over when the riff comes back
                    continue;
                }
                // Stay with the riff: its first measure always gets a first measure of drums.
                while (played % riff.measures != guitar[m].bar) played++;
                drums[m] = new SongBar { block = partName, bar = played % length };
                played++;
            }
            return song;
        }

        public Riff PartAsRiff() => Current.part.ToRiff(tempo, riff.genre);

        // For example "Black Gate, Grave March". Cut short if it has to be, with room for a number after it.
        public string PartName()
        {
            string ending = NameSeparator + Current.title;
            int room = SongPartStorage.MaxNameLength - ending.Length - 3;
            return (riffName.Length > room ? riffName.Substring(0, room).TrimEnd() : riffName) + ending;
        }

        // What the part is called in the song while you're only listening. The song may have another part with that
        // name already, and other measures may be playing it, so it never takes that one's place.
        public string TrialName()
        {
            string wanted = PartName(), name = wanted;
            for (int number = 2; IsTaken(name); number++) name = $"{wanted} {number}";
            return name;
        }

        bool IsTaken(string name)
        {
            Riff there = original.GetBlock(Instruments.Drums, name);
            return there != null && there.ToAsciiTab() != PartAsRiff().ToAsciiTab();
        }

        // ---------- On screen ----------

        public string DrummerName => drummer.name;
        public int Selected => selected;
        public string Title(int index) => offers[index].title;
        public string Line => Current.line;
        public string Opinion => DrumWriter.Opinion(Current.verdict);
        public string Describe(DrumLayer layer) => DrumWriter.Describe(Current, layer);
        public bool IsKept(DrumLayer layer) => (Current.kept & layer) != 0;
        public bool CanTakeBack => before.Count > 0;
    }
}
