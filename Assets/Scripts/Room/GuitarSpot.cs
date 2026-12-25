namespace Shredmancer.Room
{
    // The guitar: opens the tab editor.
    public class GuitarSpot : RoomSpot
    {
        public override void Use(RoomPlayer player)
        {
            if (!RoomVisit.OpenTabEditor(player))
                player.hud.Say("The tab editor scene isn't in the game yet. Stop, then run Shredmancer > Create Tab Editor Scene and Shredmancer > Connect Room Scenes.");
        }
    }
}
