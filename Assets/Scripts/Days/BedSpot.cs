using Shredmancer.Room;
using Shredmancer.World;
using UnityEngine;

namespace Shredmancer.Days
{
    // Somewhere to sleep. It's hung on the beds when a scene opens, so no scene has to be built again.
    public class BedSpot : RoomSpot
    {
        void Start() => prompt = "sleep";

        public override void Use(RoomPlayer player)
        {
            double now = DayClock.Now, until = DayClock.WhenYouWake;
            string what = DayClock.IsBedtime ? "Sleep until " : "Take a nap until ";
            string note = !DayClock.IsBedtime ? "A nap keeps you going, but it isn't a night's sleep."
                        : until - now >= DayRules.RestedAfter ? "You'll wake up rested. Practice and lessons go faster then."
                        : "It's too late to wake up rested.";
            player.hud.Panel.Confirm($"{what}{DayRules.Clock(until)}?\n\n<size=80%>{note}</size>", () => DayClock.Sleep(player));
        }

        public static void Hang(string scene)
        {
            if (scene == Places.Room) HangOn("Bed", new Vector3(0f, 0.35f, 0f), new Vector3(1.1f, 0.7f, 2f), null);
            if (scene == Places.Street) HangOn("Your bed", new Vector3(0.1f, 0.5f, -0.1f), new Vector3(1.8f, 0.7f, 1f), "Words: your bed");
        }

        // The box doesn't turn with the bed. replaces is an older thing to press E on in the same place.
        static void HangOn(string bed, Vector3 centre, Vector3 size, string replaces)
        {
            GameObject found = GameObject.Find(bed);
            if (found == null) return;
            GameObject old = replaces == null ? null : GameObject.Find(replaces);
            if (old != null) old.SetActive(false);
            var spot = new GameObject("Sleep in " + bed).AddComponent<BedSpot>();
            spot.transform.position = found.transform.position;
            spot.boxCentre = centre;
            spot.boxSize = size;
        }
    }
}
