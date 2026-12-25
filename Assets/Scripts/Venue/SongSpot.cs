using Shredmancer.Room;

namespace Shredmancer.Venue
{
    // Press E to choose what the band plays, and E again to stop them. The sound desk and the set list are both one.
    public class SongSpot : RoomSpot
    {
        public BandShow band;
        public string invitation = "pick a riff for the band";

        void Update() => prompt = band.Playing ? $"stop \"{band.SongName}\"" : invitation;

        public override void Use(RoomPlayer player)
        {
            if (band.Playing)
            {
                band.Stop();
                return;
            }
            player.hud.Panel.AskWhichRiff(PlayerSave.Current.lastRiff, song =>
            {
                string problem = band.Play(song);
                if (problem != "") player.hud.Say(problem);
            });
        }
    }
}
