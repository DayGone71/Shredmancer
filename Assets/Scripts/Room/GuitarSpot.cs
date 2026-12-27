using Shredmancer.Lessons;

namespace Shredmancer.Room
{
    // Your guitar: write a riff, or practice.
    public class GuitarSpot : RoomSpot
    {
        HomePractice practice;

        public override void Use(RoomPlayer player)
        {
            if (practice == null) practice = new HomePractice(player, () => Write(player));
            practice.Open();
        }

        static void Write(RoomPlayer player)
        {
            if (!RoomVisit.OpenTabEditor(player))
                player.hud.Say("The tab editor scene isn't in the game yet. Stop, then run Shredmancer > Play the Game, which builds what's missing.");
        }
    }
}
