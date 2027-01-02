using System.Collections.Generic;
using System.Linq;
using Shredmancer.Days;
using Shredmancer.Room;
using Shredmancer.Songs;
using Shredmancer.Story;

namespace Shredmancer.Gig
{
    // Your amp at the unit: E, and you pick a song to play with whoever of the band is there.
    public class PracticeSpot : RoomSpot
    {
        public BandPractice practice;

        void Awake()
        {
            prompt = "plug in and play with the band";
            whyNot = () => !MyBand.IsIn ? "This is the band's amp, and you're not in the band. Talk to Sledge." :
                !BandPractice.SomebodyIsHere ? $"Nobody's here to play with. Sledge is in from {DayRules.Clock(MyBand.UnitFrom)} to {DayRules.Clock(MyBand.UnitTo)}." : null;
        }

        public override void Use(RoomPlayer player) => Ask(player);

        // Also for a bandmate you ask (see SledgeTalk).
        public void Ask(RoomPlayer player)
        {
            List<string> songs = SongStorage.List();
            if (songs.Count == 0)
            {
                player.hud.Say("You have no songs yet. Put one together first: F1, then Songs.");
                return;
            }
            string last = songs.Contains(practice.LastSong) ? practice.LastSong : songs.First();
            player.hud.Panel.AskFromList("WHAT DO WE PLAY", songs, last, song =>
            {
                string problem = practice.Open(song, player);
                if (problem != "") player.hud.Say(problem);
            });
        }
    }
}
