using System.Collections.Generic;
using Shredmancer.Pit;
using Shredmancer.Songs;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shredmancer.Crowd
{
    // The critic at a show. Whoever plays a song tells it where the song is and how it's going,
    // and it runs everybody in the Mosh Pit. What people think is in CrowdMind and CrowdRoom.
    // It puts itself in every scene with a Mosh Pit. Nothing to set up.
    public class CrowdCritic : MonoBehaviour, IVenue
    {
        const float LookAround = 0.5f; // seconds between checks for people who came in or couldn't be bothered just now

        // The one in this scene, or null if there's no crowd here.
        public static CrowdCritic Here { get; private set; }

        MoshPit pit;
        CrowdRoom room;
        bool playing;
        float nextLook;
        readonly Dictionary<PitMosher, CrowdMind> minds = new Dictionary<PitMosher, CrowdMind>();
        readonly Dictionary<CrowdMind, PitMosher> people = new Dictionary<CrowdMind, PitMosher>();
        readonly Dictionary<CrowdMind, CrowdMove> waiting = new Dictionary<CrowdMind, CrowdMove>(); // for when they have a moment
        readonly HashSet<PitMosher> here = new HashSet<PitMosher>();
        readonly List<CrowdMind> list = new List<CrowdMind>();

        // These stay readable after the song, until the next one starts.
        public float Room => room != null ? room.Room : 0f;         // how into it everybody is, 0 to 1
        public float Together => room != null ? room.Together : 0f; // the share of the people on the beat
        public int Came => room != null ? room.Came : 0;
        public int Left => room != null ? room.Left : 0;
        public string Best => room != null ? room.Best : "";        // the part of the song that got them most
        public string Worst => room != null ? room.Worst : "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            Here = null;
            SceneManager.sceneLoaded -= Join;
            SceneManager.sceneLoaded += Join;
        }

        static void Join(Scene scene, LoadSceneMode mode)
        {
            var pit = FindFirstObjectByType<MoshPit>();
            if (pit != null && pit.GetComponent<CrowdCritic>() == null) pit.gameObject.AddComponent<CrowdCritic>();
        }

        void Awake()
        {
            pit = GetComponent<MoshPit>();
            Here = this;
        }

        void OnDestroy()
        {
            if (Here == this) Here = null;
        }

        // ---------- For whoever plays the song ----------

        // Call this when the count-in begins.
        public void StartSong(SongTimeline song)
        {
            if (playing) EndSong();
            minds.Clear();
            people.Clear();
            waiting.Clear();
            room = new CrowdRoom(song, this, pit.MostPeople, Random.Range(0, int.MaxValue));
            foreach (PitMosher person in pit.Crowd) Meet(person, false);
            playing = true;
            pit.Directed = true;
            pit.StartPit(CrowdMove.Watch);
        }

        // Call this every frame. seconds: how far the song is, as it sounds right now. Below 0 while counting in.
        public void Follow(double seconds)
        {
            if (!playing) return;
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + LookAround;
                CountHeads();
                SendTheWaiting();
            }
            room.Rowdy = pit.Rowdy;
            room.Follow(seconds);
            // The pit starts by itself when a band does. Not tonight: first they have to like it.
            if (seconds < 1.0 && pit.Move != room.Pit) pit.StartPit(room.Pit);
        }

        // Call this for every strum the player should make: 0 = missed, 1 = locked in. A wrong extra strum is a 0.
        // If nobody plays by hand, don't call it. The room then hears a decent band, not a great one.
        public void Played(float quality)
        {
            if (playing) room.Played(quality);
        }

        public void EndSong()
        {
            if (!playing) return;
            room.End();
            playing = false;
            waiting.Clear();
            pit.Directed = false;
        }

        // ---------- Keeping track of who's here ----------

        void Meet(PitMosher person, bool justCame)
        {
            if (person.Doing == CrowdMove.Leave) return;
            CrowdMind mind = room.Add(person.Number, person.Moshes, IsAside(person) ? CrowdPlace.Bar : CrowdPlace.Floor, justCame, person.IsBarGuy);
            minds[person] = mind;
            people[mind] = person;
        }

        // At the bar, against the wall, outside for a smoke: around, but not watching up close.
        static bool IsAside(PitMosher person) =>
            person.IsBarGuy || person.Doing == CrowdMove.HangAtBar || person.Doing == CrowdMove.LeanOnWall
            || person.Doing == CrowdMove.Smoke || person.Doing == CrowdMove.Chat;

        void CountHeads()
        {
            here.Clear();
            foreach (PitMosher person in pit.Crowd) here.Add(person);
            foreach (PitMosher person in here)
                if (!minds.ContainsKey(person)) Meet(person, true);

            list.Clear();
            foreach (KeyValuePair<CrowdMind, PitMosher> pair in people)
                if (!here.Contains(pair.Value)) list.Add(pair.Key);
            foreach (CrowdMind mind in list)
            {
                room.Forget(mind);
                waiting.Remove(mind);
                minds.Remove(people[mind]);
                people.Remove(mind);
            }
        }

        // Nobody walks off while they're lying on the floor or on top of the crowd.
        void SendTheWaiting()
        {
            list.Clear();
            foreach (CrowdMind mind in waiting.Keys)
                if (!IsTiedUp(people[mind])) list.Add(mind);
            foreach (CrowdMind mind in list)
            {
                CrowdMove move = waiting[mind];
                bool goes = move == CrowdMove.Leave ? pit.Leave(people[mind]) : pit.Send(people[mind], move);
                if (goes || move != CrowdMove.Leave) waiting.Remove(mind); // no room at the bar? Then they stay where they are
            }
        }

        static bool IsTiedUp(PitMosher person) => person.Busy || person.IsDown;

        // ---------- What the room asks for ----------

        void IVenue.Show(CrowdMind mind)
        {
            CrowdMood mood = people[mind].Mood;
            mood.head = mind.head;
            mood.timing = mind.beat;
            mood.reach = mind.reach;
            mood.sway = mind.sway;
            mood.closeness = mind.closeness;
            mood.elbowRoom = mind.elbowRoom;
            mood.look = mind.look;
            people[mind].Mood = mood;
        }

        bool IVenue.Say(CrowdMind mind, string line) => people[mind].Say(line);

        void IVenue.Send(CrowdMind mind, CrowdMove move)
        {
            // Going up on people only makes sense right now. Going for a beer can wait a second.
            if (!IsTiedUp(people[mind])) pit.Send(people[mind], move);
            else if (move != CrowdMove.Crowdsurf) waiting[mind] = move;
        }

        void IVenue.StartPit(CrowdMove move) => pit.StartPit(move);

        void IVenue.Leave(CrowdMind mind) => waiting[mind] = CrowdMove.Leave;

        void IVenue.Arrive(int count) => pit.Arrive(count);
    }
}
