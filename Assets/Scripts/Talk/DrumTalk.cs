using System;
using Shredmancer.Music;
using Shredmancer.Room;
using Shredmancer.Songs;
using Shredmancer.Tab;
using UnityEngine;

namespace Shredmancer.Talk
{
    // Asking a drummer for a part in person. He's the same as in the Composer (see DrummerVisit): he hears one of your
    // riffs and offers three parts, you hear them together, and the one you keep is there for your songs.
    // Only the plain requests are here. Asking for exact changes happens in the Composer.
    public class DrumTalk : MonoBehaviour
    {
        const int Measures = 4;

        TalkScreen talk;
        Bandmate drummer;
        DrummerVisit visit;
        SongPlayer music;

        public string RiffName { get; private set; } = "";
        public string KeptName { get; private set; } = "";

        public static DrumTalk Create() => new GameObject("Drum Talk", typeof(AudioSource)).AddComponent<DrumTalk>();

        // Asks which riff, and takes it from there. At the end the conversation goes on with "drums kept" or "drums left".
        public void Begin(TalkScreen newTalk, RoomPlayer player, Bandmate newDrummer)
        {
            talk = newTalk;
            drummer = newDrummer;
            player.hud.Panel.AskWhichRiff(PlayerSave.Current.lastRiff, Listen);
        }

        void Listen(string riffName)
        {
            RiffName = riffName;
            string problem;
            try
            {
                Song song = SongWith(riffName, out problem);
                if (problem == "") visit = DrummerVisit.Start(song, 0, drummer, null, out problem);
            }
            catch (Exception e) // the file is damaged or gone
            {
                problem = $"\"{riffName}\" can't be opened: {e.Message}";
            }
            if (problem != "")
            {
                talk.Ask(problem, null, ("Another riff", () => talk.Go("!drums")), ("Never mind", () => talk.Go("menu")));
                return;
            }
            PlayerSave.Current.RememberRiff(riffName);

            if (music == null) music = gameObject.AddComponent<SongPlayer>();
            music.Load(visit.WithPart(visit.TrialName()), new AmpSettings());
            music.Loop = SongLoop.Song;
            music.Play(0);
            Offer("");
        }

        // A little song with only that riff, as long as the parts he writes.
        static Song SongWith(string riffName, out string problem)
        {
            Riff riff = SongPartStorage.Load(riffName);
            Song song = Song.CreateNew();
            int rhythm = song.tracks.FindLastIndex(track => track.instrument == Instruments.Guitar);
            song.sections[0].SetMeasures(Mathf.Max(1, riff.measures));
            problem = "";
            for (int m = 0; m < Mathf.Max(Measures, riff.measures) && problem == ""; m += riff.measures) problem = song.Place(rhythm, Mathf.Min(m, song.MeasureCount - 1), riffName, riff);
            return song;
        }

        void Offer(string answer)
        {
            string text = $"{(answer != "" ? answer : visit.Line)}\n<size=75%><color=#FF8C1A>{visit.Title(visit.Selected)}</color>, {visit.Selected + 1} of {visit.Count} for \"{RiffName}\"</size>";
            talk.Ask(text, Leave,
                ("Play me another one.", () => { visit.Select((visit.Selected + 1) % visit.Count); Changed(); }),
                ("Keep that one.", Keep),
                ("Calmer.", () => Suggest(visit.ChangeBusyness(false), "It does not get calmer than this. That is called silence.")),
                ("Busier.", () => Suggest(visit.ChangeBusyness(true), "I have two hands and two feet. Count them.")),
                ("Three new ideas.", () => Suggest(visit.AskForMore(), "I have said everything about this riff.")),
                ("Not today.", Leave));
        }

        void Suggest(bool done, string otherwise)
        {
            if (done) Changed();
            else Offer(otherwise);
        }

        void Changed()
        {
            music.Change(visit.WithPart(visit.TrialName()));
            Offer("");
        }

        void Keep()
        {
            music.Stop();
            try
            {
                KeptName = SaveNew(visit.PartAsRiff(), visit.PartName());
            }
            catch (Exception e)
            {
                talk.Ask($"Couldn't save the part: {e.Message}", null, ("Leave it", () => talk.Go("menu")));
                return;
            }
            talk.Go("drums kept");
        }

        // Never writes over a part that's there already. If it's the very same part, that one is used.
        static string SaveNew(Riff part, string wanted)
        {
            string name = wanted, tab = part.ToAsciiTab();
            for (int number = 2; SongPartStorage.Exists(name, Instruments.Drums); number++)
            {
                try
                {
                    if (SongPartStorage.Load(name, Instruments.Drums).ToAsciiTab() == tab) return name;
                }
                catch (Exception) { } // a damaged file: leave it alone and use another name
                name = $"{wanted} {number}";
            }
            SongPartStorage.Save(part, name);
            return name;
        }

        void Leave()
        {
            music.Stop();
            talk.Go("drums left");
        }
    }
}
