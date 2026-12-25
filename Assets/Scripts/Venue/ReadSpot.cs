using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.Venue
{
    // Something small with a story: E says a line.
    public class ReadSpot : RoomSpot
    {
        [TextArea] public string line = "";

        public override void Use(RoomPlayer player) => player.hud.Say(line);
    }
}
