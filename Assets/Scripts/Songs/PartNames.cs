using System;
using System.Linq;
using Shredmancer.Tab;

namespace Shredmancer.Songs
{
    // Names parts after their song and section, so you don't have to think of one: "Grave Raise Ver1".
    public static class PartNames
    {
        // The next free name, or null if this part already has a name like that.
        // Guitar, bass and drums are numbered separately, because each has names of its own.
        public static string Suggest(string songName, string sectionKind, string instrument, Song song, string current = "")
        {
            string section = SectionKinds.ShortName(sectionKind);
            int room = SongPartStorage.MaxNameLength - section.Length - 4; // for the space and the number
            string start = (songName.Length > room ? songName.Substring(0, room).TrimEnd() : songName) + " " + section;
            if (IsNumbered(current, start)) return null;

            var taken = SongPartStorage.List(instrument)
                .Concat(song.BlocksInUse().Where(block => block.instrument == instrument).Select(block => block.name))
                .Select(Simplify).ToHashSet();
            int number = 1;
            while (taken.Contains(Simplify(start + number))) number++;
            return start + number;
        }

        // For an old version that stays in a song next to the new one.
        public static string ForOldVersion(string name, string instrument, Song song)
        {
            const int Room = SongPartStorage.MaxNameLength - 7; // for " old" and a number
            string start = (name.Length > Room ? name.Substring(0, Room).TrimEnd() : name) + " old", free = start;
            for (int number = 2; SongPartStorage.Exists(free, instrument) || song.GetBlock(instrument, free) != null; number++) free = $"{start} {number}";
            return free;
        }

        static bool IsNumbered(string name, string start)
        {
            name = Simplify(name);
            start = Simplify(start);
            return name.Length > start.Length && name.StartsWith(start, StringComparison.Ordinal) && name.Skip(start.Length).All(char.IsDigit);
        }

        // "Grave Raise ver 1" and "Grave Raise Ver1" count as the same name.
        static string Simplify(string name) => name.Replace(" ", "").ToLowerInvariant();
    }
}
