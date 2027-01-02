using Shredmancer.Characters;
using Shredmancer.Days;
using Shredmancer.Hustle;
using Shredmancer.Venue;
using Shredmancer.World;
using UnityEngine;

namespace Shredmancer.Drinks
{
    // Whoever is sitting in the Coffee Shop. Different people every few hours, but always the same ones at the same
    // time, so they're still there when you step outside for a moment. E on them gets you one line, nothing more.
    public class CoffeeGuests : MonoBehaviour
    {
        public Transform[] seats; // the top of each chair. +Z is the way they look
        public float floor;

        const float StayFor = 3f; // hours

        // CLAUDE WROTE THESE: placeholders
        static readonly string[] Seen =
        {
            "They've been on the same page for an hour.",
            "They're writing lyrics. You can tell by the crossing out.",
            "They nod at you. It's a slow nod. It might be a song.",
            "Fourth cup. Their knee is doing sixteenths.",
            "They're waiting for somebody. So is everybody.",
            "Asleep with their eyes open. That's a skill.",
        };

        // Before the player looks for things to press E on.
        void Awake()
        {
            if (!PersonBuilder.Ready) return;
            int shift = (int)(DayClock.Now / StayFor);
            var random = new System.Random(shift * 7919 + 5);
            int lastLine = random.Next(Seen.Length);
            foreach (Transform seat in seats)
            {
                bool taken = random.NextDouble() < Busy(DayClock.Hour);
                int who = random.Next();
                if (!taken) continue;
                WindmillBody body = PersonBuilder.Build(PersonRecipe.Random(who));
                body.transform.SetParent(transform, false);
                Lounger.Sit(body, seat, floor);
                foreach (HairLocks hair in body.GetComponentsInChildren<HairLocks>()) hair.Restart(); // it remembers where it grew
                foreach (HairStrands hair in body.GetComponentsInChildren<HairStrands>()) hair.Restart();

                var spot = new GameObject("Guest").AddComponent<ReadSpot>();
                spot.transform.SetParent(transform, false);
                spot.transform.position = seat.position;
                spot.boxCentre = new Vector3(0f, 0.45f, 0f);
                spot.boxSize = new Vector3(0.7f, 1.1f, 0.7f);
                spot.prompt = "look at them";
                spot.line = Seen[lastLine = (lastLine + 1) % Seen.Length];
            }
        }

        // The share of the chairs that's taken.
        static float Busy(float hour) => Openings.WhyClosed(Places.Coffee) != null ? 0f : DayRules.Between(hour, 7f, 11f) ? 0.7f : DayRules.Between(hour, 17f, 21f) ? 0.6f : 0.35f;
    }
}
