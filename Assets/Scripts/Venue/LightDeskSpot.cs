using Shredmancer.Room;

namespace Shredmancer.Venue
{
    // Uri's lighting desk: E goes to the next genre's lights.
    public class LightDeskSpot : RoomSpot
    {
        public BandShow band;

        void Update() => prompt = "change the lights   (" + band.LookName + ")";

        public override void Use(RoomPlayer player) => band.NextLook();
    }
}
