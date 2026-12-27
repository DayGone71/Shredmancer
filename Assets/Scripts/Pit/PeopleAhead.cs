using System.Collections.Generic;
using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Pit
{
    // Making a whole crowd takes seconds, and nothing on the screen can move while a scene does it at its start.
    // So the loading screen makes the people beforehand, a few per frame, and PeopleCast takes them from here.
    // Without this (when you press Play in a venue) they're made on the spot, which gives the same people.
    public static class PeopleAhead
    {
        static readonly Queue<WindmillBody> waiting = new Queue<WindmillBody>();
        static readonly Dictionary<string, int> used = new Dictionary<string, int>(); // people per scene, the last time it opened

        public static int Made => waiting.Count;

        // How many people a scene is going to need. guess: for the first time.
        public static int Needed(string scene, int guess) =>
            !PersonBuilder.Ready ? 0 : used.TryGetValue(scene, out int count) ? count : guess;

        // Makes people for this long, and always at least one.
        public static void Make(int upTo, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            do
            {
                WindmillBody body = PeopleCast.Somebody();
                StillCrowd.PaintEyes(body);
                Object.DontDestroyOnLoad(body.gameObject);
                body.gameObject.SetActive(false);
                waiting.Enqueue(body);
            }
            while (waiting.Count < upTo && Time.realtimeSinceStartup < end);
        }

        // Somebody who was made already, or null. number: how many this scene had before.
        public static WindmillBody Take(string scene, int number)
        {
            used[scene] = number + 1;
            if (waiting.Count == 0) return null;
            WindmillBody body = waiting.Dequeue();
            body.gameObject.SetActive(true);
            return body;
        }

        // The scene is open, so whoever is left isn't needed.
        public static void Clear()
        {
            foreach (WindmillBody body in waiting) Object.Destroy(body.gameObject);
            waiting.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            waiting.Clear();
            used.Clear();
        }
    }
}
