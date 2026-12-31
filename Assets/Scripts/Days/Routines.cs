using System;
using System.Collections.Generic;
using Shredmancer.Characters;
using Shredmancer.Drinks;
using Shredmancer.Hustle;
using Shredmancer.Lessons;
using Shredmancer.Room;
using Shredmancer.Store;
using Shredmancer.World;
using UnityEngine;

namespace Shredmancer.Days
{
    // Who is where at what time. Somebody is only in a scene during their hours there. They come and go while you
    // aren't looking: when you walk in, while time races because you wait or sleep, or behind your back while you hold T.
    //
    // To give somebody a day, add their stops to All. A stop with a marker also puts them on that object,
    // so the same person can be in several places in one scene.
    public class Routines
    {
        public class Stop
        {
            public string scene;
            public float from, to;
            public string marker; // null: where the scene put them
            public string wait;   // the line in the wait list for when this starts, or null
        }

        public class Person
        {
            public string name;
            public Type spot;     // the script you talk to them through
            public string called; // the object that has it, if more people use the same script
            public string body;   // the object that's them, if that isn't the one with the script
            public Stop[] stops;
        }

        // The hours are the opening hours of where they work, where that's known.
        public static readonly Person[] All =
        {
            new Person
            {
                name = "Mike Jubal", spot = typeof(MikeSpot), body = "Mike",
                stops = new[] { new Stop { scene = Places.Store, from = 10f, to = 19f } }
            },
            new Person
            {
                name = "Sammie Rockbottom", spot = typeof(SammieSpot),
                stops = new[] { new Stop { scene = Places.Store, from = 10f, to = 19f } }
            },
            new Person // the day shift at Animal Kingdom, until that has an inside
            {
                name = "Vargoth", spot = typeof(VargothSpot),
                stops = new[] { new Stop { scene = Places.Room, from = 17f, to = 9f, wait = "Vargoth is off work" } }
            },

            new Person // open to close, until there's somebody else to do it
            {
                name = "Lizzy Sparks", spot = typeof(OrderSpot), called = "Order: coffee",
                stops = new[] { new Stop { scene = Places.Coffee, from = 7f, to = 23f } }
            },

            // Uncle Jay isn't in here because he's always on his couch.
            new Person
            {
                name = "Sledge Jackson", spot = typeof(BuyerSpot), called = "Buyer: sledge",
                stops = new[] { new Stop { scene = Places.Street, from = 11f, to = 2f, wait = "Sledge is out on the street" } }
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

        class Here
        {
            public Person person;
            public readonly List<GameObject> things = new List<GameObject>();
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
                var one = new Here { person = person };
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
        // False if somebody still has to.
        public bool Follow(float hour, Transform eyes = null)
        {
            bool done = true;
            foreach (Here one in here)
            {
                Stop stop = Array.Find(one.person.stops, s => s.scene == scene && DayRules.Between(hour, s.from, s.to));
                if (eyes != null && (one.shown != (stop != null) || stop != one.now && stop?.marker != null) && CouldSee(eyes, one.body))
                {
                    done = false;
                    continue;
                }
                if (stop != null && stop != one.now && stop.marker != null) StandAt(one, stop.marker);
                one.now = stop;
                if (one.shown == (stop != null)) continue;
                one.shown = stop != null;
                foreach (GameObject thing in one.things)
                    if (thing != null) thing.SetActive(one.shown);
                if (!one.shown || one.body == null) continue;
                foreach (HairLocks hair in one.body.GetComponentsInChildren<HairLocks>()) hair.Restart(); // or it swings in from where it was
            }
            return done;
        }

        const float Near = 6f; // metres. Closer than that you'd notice, whichever way you look.

        static bool CouldSee(Transform eyes, Transform body)
        {
            if (body == null) return false;
            Vector3 way = body.position + Vector3.up - eyes.position;
            return way.magnitude < Near || Vector3.Angle(eyes.forward, way) < 65f;
        }

        static void StandAt(Here one, string marker)
        {
            GameObject place = GameObject.Find(marker);
            if (place != null) one.body.SetPositionAndRotation(place.transform.position, place.transform.rotation);
            else Debug.LogWarning($"[Days] There's no object called \"{marker}\" for {one.person.name} to stand at.");
        }
    }
}
