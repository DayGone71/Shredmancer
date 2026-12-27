using Shredmancer.Room;
using Shredmancer.World;
using UnityEngine;

namespace Shredmancer.Bodies
{
    // A mirror you can look into. It's hung in the place of an older spot when a scene opens, so no scene has to be
    // built again. For a mirror in a new place, put this on it and set the box.
    public class MirrorSpot : RoomSpot
    {
        public string file = "House", part = "mirror"; // what's written under the glass: StreamingAssets/Talk

        public Vector3 glassOffset;                             // from here to the middle of the glass
        public Vector2 glassSize = new Vector2(0.49f, 0.62f);
        public Vector3 facing = Vector3.left;                   // where somebody looking out of it looks
        public float floor = -1.6f;                             // from here

        public Vector3 Glass => transform.position + glassOffset;
        public Vector3 Facing => facing;
        public float FloorY => transform.position.y + floor;

        // CLAUDE WROTE THIS: a placeholder
        const string Look = "look in the mirror", Talk = "talk to them";

        void Start() => prompt = Look;

        // While somebody walks up to the glass, there's nothing to press.
        public override void LookedAt(RoomPlayer player) => prompt = MirrorGuest.Current != null && MirrorGuest.Current.IsHere ? Talk : Look;

        public override void Use(RoomPlayer player)
        {
            if (MirrorGuest.Current == null) MirrorScreen.Open(player, file, part, this);
            else if (MirrorGuest.Current.IsHere) MirrorGuest.Current.Talk();
        }

        public static void Hang(string scene)
        {
            if (scene != Places.Street) return;
            GameObject old = GameObject.Find("Words: mirror"); // in Uncle Jay's bathroom
            if (old == null) return;
            var place = old.GetComponent<RoomSpot>();
            var spot = new GameObject("Mirror at Jay's").AddComponent<MirrorSpot>();
            spot.transform.position = old.transform.position;
            spot.boxCentre = place.boxCentre;
            spot.boxSize = place.boxSize;
            spot.glassOffset = new Vector3(-0.024f, 0f, 0f); // it hangs on the cabinet
            old.SetActive(false);
        }
    }
}
