using System;
using System.Collections.Generic;
using Shredmancer.Characters;
using Shredmancer.Drinks;
using Shredmancer.Hustle;
using Shredmancer.Lessons;
using Shredmancer.Room;
using Shredmancer.Store;
using Shredmancer.Story;
using Shredmancer.World;
using UnityEngine;

namespace Shredmancer.Days
{
    // Who is where at what time. Somebody is only in a scene during their hours there. They come and go while you
    // aren't looking: when you walk in, while time races because you wait or sleep, or behind your back while you hold T.
    //
    // To give somebody a day, add their stops to All. A stop with a marker also puts them on that object,
    // so the same person can be in several places in one scene. Those also come and go at normal speed while you look away.
    // If two stops fit, the first one counts.
    public class Routines
    {
        public class Stop
        {
            public string scene;
            public float from, to;
            public string marker; // null: where the scene put them
            public float seat;    // how high the marker is above the ground if they sit on it, or 0 to lean on the wall behind it
            public string wait;   // the line in the wait list for when this starts, or null
            public Func<bool> when; // only when this is true, or null for always

            public bool Counts => when == null || when();
        }

        public class Person
        {
            public string name;
            public Type spot;     // the script you talk to them through
            public string called; // the object that has it, if more people use the same script
            public string body;   // the object that's them, if that isn't the one with the script
            public Stop[] stops;
            public bool onTheDot; // comes and goes at normal speed too, like everybody with more than one stop
        }

        // The hours are the opening hours of where they work, where that's known.
        public static readonly Person[] All =
        {
            new Person
            {
                name = "Mike Jubal", spot = typeof(MikeSpot), body = "Mike",
                stops = new[] { new Stop { scene = Places.Store, from = 9f, to = 17f } }
            },
            new Person
            {
                name = "Sammie Rockbottom", spot = typeof(SammieSpot),
                stops = new[]
                {
                    new Stop { scene = Places.Store, from = 9f, to = 17f },
                    new Stop { scene = Places.Street, from = MyBand.SammieFrom, to = MyBand.UnitTo, wait = "Sammie is at the unit", when = () => MyBand.IsIn }
                }
            },
            new Person // the day shift at Animal Kingdom: one long cigarette break, until that has an inside
            {
                name = "Vargoth at work", spot = typeof(SmokeBreak), onTheDot = true,
                stops = new[] { new Stop { scene = Places.Street, from = SmokeBreak.From, to = SmokeBreak.To, wait = "Vargoth is at work" } }
            },
            new Person
            {
                name = "Vargoth", spot = typeof(VargothSpot),
                stops = new[]
                {
                    new Stop { scene = Places.Room, from = 17f, to = 9f, wait = "Vargoth is off work", when = () => !MyBand.Has("vargoth") },
                    new Stop { scene = Places.Room, from = 17f, to = 19f, wait = "Vargoth is off work", when = () => MyBand.Has("vargoth") },
                    new Stop { scene = Places.Room, from = MyBand.UnitTo % 24f, to = 9f, wait = "Vargoth is home from practice", when = () => MyBand.Has("vargoth") }
                }
            },

            new Person // open to close, until there's somebody else to do it
            {
                name = "Lizzy Sparks", spot = typeof(OrderSpot), called = "Order: coffee",
                stops = new[] { new Stop { scene = Places.Coffee, from = 8f, to = 16f } }
            },

            // At Sledge's unit, for whoever you got to join.
            AtTheUnit("vargoth"), AtTheUnit("leo"), AtTheUnit("lizzy"),

            // Uncle Jay isn't in here because he's always on his couch.
            new Person
            {
                name = "Sledge Jackson", spot = typeof(BuyerSpot), called = "Buyer: sledge",
                stops = new[]
                {
                    new Stop { scene = Places.Street, from = MyBand.UnitFrom, to = MyBand.UnitTo, marker = SledgeTalk.Unit, seat = 0.5f, wait = "Sledge is at his unit", when = () => MyBand.IsIn },
                    new Stop { scene = Places.Street, from = 11f, to = 2f, marker = "Sledge's wall", wait = "Sledge is out on the street" }
                }
            },
            new Person // on her way to work
            {
                name = "Night-Shift Linda", spot = typeof(BuyerSpot), called = "Buyer: linda",
                stops = new[] { new Stop { scene = Places.Street, from = 14f, to = 20f } }
            },
            new Person
            {
                name = "Two-Beer Todd", spot = typeof(BuyerSpot), called = "Buyer: todd",
                stops = new[] { new Stop { scene = Places.Street, from = 18f, to = 2f } }
            },
            // Leo Pitt comes and goes by himself, because you can watch him do it. See Outdoors/Busker.
            new Person
            {
                name = "Duck-Pond Doreen", spot = typeof(BuyerSpot), called = "Buyer: doreen",
                stops = new[] { new Stop { scene = Places.Park, from = 8f, to = 17f } }
            },
            new Person
            {
                name = "Hacky-Sack Hank", spot = typeof(BuyerSpot), called = "Buyer: hank",
                stops = new[] { new Stop { scene = Places.Park, from = 12f, to = 20f } }
            },
            new Person
            {
                name = "Midnight Marv", spot = typeof(BuyerSpot), called = "Buyer: marv",
                stops = new[] { new Stop { scene = Places.Park, from = 21f, to = 4f } }
            },
        };

        static Person AtTheUnit(string id) => new Person
        {
            name = Bandmate.Find(id).fullName + " at the unit", spot = typeof(BandmateSpot), called = "Bandmate: " + id, onTheDot = true,
            stops = new[] { new Stop { scene = Places.Street, from = MyBand.RecruitsFrom, to = MyBand.UnitTo, wait = "the whole band is at the unit", when = () => MyBand.IsIn && MyBand.Has(id) } }
        };

        class Here
        {
            public Person person;
            public readonly List<GameObject> things = new List<GameObject>();
            public MonoBehaviour spot;
            public Transform body;
            public Stop now;
            public bool shown = true;
        }

        readonly List<Here> here = new List<Here>();
        readonly string scene;

        // Call this when everything in the scene has been made, and everybody is still there to be found.
        public Routines(string scene)
        {
            this.scene = scene;
            foreach (Person person in All)
            {
                if (Array.TrueForAll(person.stops, stop => stop.scene != scene)) continue;
                MonoBehaviour found = Find(person);
                if (found == null) continue;
                var one = new Here { person = person, spot = found };
                GameObject body = person.body != null ? GameObject.Find(person.body) : BodyOf(found);
                if (body != null) one.things.Add(body);
                if (body != found.gameObject) one.things.Add(found.gameObject);
                one.body = body != null ? body.transform : found.transform;
                here.Add(one);
            }
        }

        static MonoBehaviour Find(Person person)
        {
            foreach (UnityEngine.Object one in UnityEngine.Object.FindObjectsByType(person.spot, FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (person.called == null || one.name == person.called) return one as MonoBehaviour;
            return null;
        }

        static GameObject BodyOf(MonoBehaviour spot)
        {
            if (spot is VargothSpot vargoth) return vargoth.body.gameObject;
            if (spot is SammieSpot sammie) return sammie.body.gameObject;
            if (spot is PersonSpot somebody && somebody.body != null) return somebody.body.gameObject;
            return spot.gameObject;
        }

        // eyes: yours, if you're walking around. Then whoever you could see come or go doesn't yet.
        // onlyMovers: just the people with more than one place to be, or who are on the dot. onlyArrivals: whoever is here stays as they are.
        // False if somebody still has to.
        public bool Follow(float hour, Transform eyes = null, bool onlyMovers = false, bool onlyArrivals = false)
        {
            bool done = true;
            foreach (Here one in here)
            {
                if (onlyMovers && one.person.stops.Length < 2 && !one.person.onTheDot || onlyArrivals && one.shown) continue;
                Stop stop = Array.Find(one.person.stops, s => s.scene == scene && DayRules.Between(hour, s.from, s.to) && s.Counts);
                bool moves = stop?.marker != null && stop != one.now, comesOrGoes = one.shown != (stop != null);
                if (!moves && !comesOrGoes)
                {
                    one.now = stop;
                    continue;
                }
                Transform place = moves ? Marker(one, stop.marker) : null;
                if (eyes != null && (one.shown && CouldSee(eyes, one.body) || stop != null && CouldSee(eyes, place != null ? place : one.body, one.shown ? Near : NearArrival)))
                {
                    done = false;
                    continue;
                }
                if (place != null) Put(one, place, stop.seat);
                one.now = stop;
                one.shown = stop != null;
                foreach (GameObject thing in one.things)
                    if (thing != null) thing.SetActive(one.shown);
                if (!one.shown || one.body == null) continue;
                foreach (HairLocks hair in one.body.GetComponentsInChildren<HairLocks>()) hair.Restart(); // or it swings in from where it was
            }
            return done;
        }

        const float Near = 6f; // metres. Closer than that you'd notice, whichever way you look.
        const float NearArrival = 1.5f; // somebody who walks in behind you can be closer, or nobody could ever join you in a small room
        const float Far = 12f; // from here on, something solid in between hides them

        static bool CouldSee(Transform eyes, Transform body, float near = Near)
        {
            if (body == null) return false;
            Vector3 way = body.position + Vector3.up - eyes.position;
            float far = way.magnitude;
            if (far < near) return true;
            if (Vector3.Angle(eyes.forward, way) >= 65f) return false;
            // The last bit doesn't count, because they're solid themselves.
            return far < Far || !Physics.Raycast(eyes.position, way, far - 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        static Transform Marker(Here one, string marker)
        {
            GameObject place = GameObject.Find(marker);
            if (place != null) return place.transform;
            Debug.LogWarning($"[Days] There's no object called \"{marker}\" for {one.person.name} to be at.");
            return null;
        }

        static void Put(Here one, Transform place, float seat)
        {
            if (one.spot is PersonSpot somebody && somebody.body != null) somebody.MoveTo(place, seat);
            else one.body.SetPositionAndRotation(place.position, place.rotation);
        }
    }
}
