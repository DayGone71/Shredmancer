using Shredmancer.Days;
using Shredmancer.Room;
using Shredmancer.World;
using UnityEngine;

namespace Shredmancer.Bodies
{
    // Something to eat. It's hung on the food that's already there when a scene opens, so no scene has to be built again.
    public class EatSpot : RoomSpot
    {
        public float fills = BodyRules.HomeFills, quality = BodyRules.HomeQuality;

        void Start()
        {
            prompt = "eat something";
            whyNot = () => PlayerBody.State.food > 90f ? "You're full." : null; // CLAUDE WROTE THIS: a placeholder
        }

        public override void Use(RoomPlayer player)
        {
            PlayerBody.Eat(fills, quality);
            DayClock.Pass(BodyRules.MealHours);
        }

        public static void Hang(string scene)
        {
            if (scene == Places.Room)
            {
                HangOn("Open pizza box", new Vector3(0f, 0.08f, 0f), new Vector3(0.5f, 0.3f, 0.5f), BodyRules.JunkFills, BodyRules.JunkQuality);
                HangOn("Fridge", new Vector3(0f, 0.8f, 0f), new Vector3(0.75f, 1.6f, 0.7f), BodyRules.HomeFills, BodyRules.HomeQuality);
            }
            // A bit behind the front of the door, so you can still look at the calendar on it.
            if (scene == Places.Street) HangOn("Fridge", new Vector3(0.4f, 0.9f, 0f), new Vector3(0.9f, 1.8f, 0.75f), BodyRules.HomeFills, BodyRules.HomeQuality);
        }

        // The box doesn't turn with the thing.
        static void HangOn(string food, Vector3 centre, Vector3 size, float fills, float quality)
        {
            GameObject found = GameObject.Find(food);
            if (found == null) return;
            var spot = new GameObject("Eat from " + food).AddComponent<EatSpot>();
            spot.transform.position = found.transform.position;
            spot.boxCentre = centre;
            spot.boxSize = size;
            spot.fills = fills;
            spot.quality = quality;
        }
    }
}
