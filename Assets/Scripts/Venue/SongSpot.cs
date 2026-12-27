using System.Collections.Generic;
using Shredmancer.Room;
using Shredmancer.Songs;

namespace Shredmancer.Venue
{
    // Press E to choose what the band plays, and E again to stop them. The sound desk and the set list are both one.
    // They play a whole song once, or one riff over and over.
    public class SongSpot : RoomSpot
    {
        const string JustARiff = "Just a riff, over and over";

        public BandShow band;
        public string invitation = "pick a song for the band";

        void Awake()
        {
            // Venues made before the band knew whole songs still have the old words.
            if (invitation == "pick a riff for the band") invitation = "pick a song for the band";
        }

        void Update() => prompt = band.Playing ? $"stop \"{band.SongName}\"" : invitation;

        public override void Use(RoomPlayer player)
        {
            if (band.Playing)
            {
                band.Stop();
                return;
            }
            List<string> choices = SongStorage.List();
            if (choices.Count == 0)
            {
                AskWhichRiff(player);
                return;
            }
            choices.Add(JustARiff);
            player.hud.Panel.AskFromList("WHAT SHOULD THEY PLAY?", choices, choices[0], choice =>
            {
                if (choice == JustARiff) AskWhichRiff(player);
                else Complain(player, band.PlaySong(choice));
            });
        }

        void AskWhichRiff(RoomPlayer player) =>
            player.hud.Panel.AskWhichRiff(PlayerSave.Current.lastRiff, riff => Complain(player, band.Play(riff)));

        static void Complain(RoomPlayer player, string problem)
        {
            if (problem != "") player.hud.Say(problem);
        }
    }
}
