using System;
using System.Collections.Generic;

namespace Shredmancer.Tab
{
    // Saves riffs, one file each (see SaveFolder for where they go). Guitar riffs are in the SongParts
    // folder itself; bass and drum parts each have a folder of their own inside it.
    public static class SongPartStorage
    {
        public const string RecoveryName = "Last unsaved riff";
        public const int MaxNameLength = 40;

        static readonly SaveFolder Guitar = new SaveFolder("SongParts");
        static readonly SaveFolder Bass = new SaveFolder("SongParts/Bass");
        static readonly SaveFolder Drums = new SaveFolder("SongParts/Drums");

        static SaveFolder FolderFor(string instrument) =>
            instrument == Instruments.Bass ? Bass : instrument == Instruments.Drums ? Drums : Guitar;

        public static bool IsAllowedInName(char c) => char.IsLetterOrDigit(c) || " -_'!&,()".IndexOf(c) >= 0;

        // All riff names, A to Z.
        public static List<string> List(string instrument = Instruments.Guitar) => FolderFor(instrument).List();

        // Every saved riff with the details the riff list shows.
        public static List<RiffInfo> ListDetails(string instrument = Instruments.Guitar)
        {
            var details = new List<RiffInfo>();
            foreach (string name in List(instrument))
            {
                var info = new RiffInfo { name = name };
                try
                {
                    Riff riff = Load(name, instrument);
                    info.genre = riff.genre;
                    info.measures = riff.measures;
                    info.beatsPerMeasure = riff.beatsPerMeasure;
                    info.tempo = riff.tempo;
                }
                catch (Exception)
                {
                    info.damaged = true; // opening it says what's wrong
                }
                details.Add(info);
            }
            return details;
        }

        public static bool Exists(string name, string instrument = Instruments.Guitar) => FolderFor(instrument).Exists(name);

        public static void Save(Riff riff, string name) => FolderFor(riff.instrument).Write(name, SongPart.FromRiff(riff, name), riff.imported);

        // Every measure in it is full, whatever was saved.
        public static Riff Load(string name, string instrument = Instruments.Guitar) => FolderFor(instrument).Read<SongPart>(name).ToRiff();

        // For editing: measures that don't add up yet are still like that.
        public static Riff LoadAsWritten(string name, string instrument = Instruments.Guitar) => FolderFor(instrument).Read<SongPart>(name).ToRiffAsWritten();

        // Only the file. PartRenamer also takes care of the songs that use it.
        public static void Rename(string from, string to, string instrument) =>
            FolderFor(instrument).Rename(from, to, SongPart.FromRiff(LoadAsWritten(from, instrument), to));

        public static void SaveRecovery(Riff riff) => FolderFor(riff.instrument).WriteRecovery(RecoveryName, SongPart.FromRiff(riff, RecoveryName));

        public static void DeleteRecovery(string instrument = Instruments.Guitar) => FolderFor(instrument).DeleteRecovery(RecoveryName);
    }
}
