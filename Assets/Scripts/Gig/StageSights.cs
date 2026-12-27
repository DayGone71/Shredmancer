using System;
using System.Collections.Generic;
using Shredmancer.Pit;
using Shredmancer.Venue;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shredmancer.Gig
{
    // Something worth looking at from the stage.
    public class Sight
    {
        public string name;
        public Func<float, Vector3> place;  // where it is. The number runs from 0 to 1 while you look
        public Func<bool> over;             // true when there's nothing left to see. Null = just look for that long
        public float seconds = 7f;
        public int weight;                  // 0 = looking around. Higher ones pull your eyes away from lower ones
    }

    // Keeps an eye on the room for StageEyes: what's happening, and what else there is to look at when nothing is.
    // Nothing here is a fixed list, so no two shows look the same.
    public class StageSights
    {
        const float LookAround = 0.2f;   // seconds between checks
        const float SmallThings = 12f;   // at most one small thing (weight 1) per this many seconds
        const float StaysNews = 2.5f;    // after this many seconds, something that happened is old

        readonly BandShow band;
        readonly MoshPit pit;            // null in a place without a crowd
        readonly Dictionary<PitMosher, CrowdMove> doing = new Dictionary<PitMosher, CrowdMove>();
        readonly HashSet<PitMosher> down = new HashSet<PitMosher>();
        readonly Queue<string> lately = new Queue<string>();
        CrowdMove pitMove;
        int newest;
        float nextCheck, nextSmall, newsAt;
        Sight news;

        public StageSights(BandShow band)
        {
            this.band = band;
            pit = UnityEngine.Object.FindFirstObjectByType<MoshPit>();
        }

        // Everything that's already going on isn't news.
        public void Open()
        {
            doing.Clear();
            down.Clear();
            news = null;
            nextSmall = 0f;
            newest = 0;
            if (pit == null) return;
            pitMove = pit.Move;
            foreach (PitMosher person in pit.Crowd)
            {
                newest = Mathf.Max(newest, person.Number);
                doing[person] = person.Doing;
                if (person.IsDown) down.Add(person);
            }
        }

        // Something that just happened and beats what you're looking at now, or null.
        public Sight News(int beats)
        {
            if (pit == null) return null;
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + LookAround;
                Check();
            }
            if (news == null || Time.time > newsAt + StaysNews || news.over != null && news.over()) news = null;
            if (news == null || news.weight <= beats) return null;
            Sight now = news;
            news = null;
            if (now.weight == 1) nextSmall = Time.time + SmallThings;
            return now;
        }

        void Check()
        {
            if (pit.Move != pitMove)
            {
                pitMove = pit.Move;
                if (pitMove != CrowdMove.Watch) Happened("the pit opens", 2, 6f, t => pit.middle + Vector3.up * 1.1f, () => pit.Move == CrowdMove.Watch);
            }
            int seen = newest;
            foreach (PitMosher person in pit.Crowd)
            {
                CrowdMove before = doing.TryGetValue(person, out CrowdMove was) ? was : CrowdMove.Watch;
                CrowdMove move = person.Doing;
                doing[person] = move;
                if (person.Number > newest)
                {
                    seen = Mathf.Max(seen, person.Number);
                    Follow("somebody comes in", person, 1, 4f, () => false);
                }
                else if (move != before)
                {
                    if (move == CrowdMove.Crowdsurf) Follow("crowdsurfer", person, 3, 8f, () => person.Doing != CrowdMove.Crowdsurf);
                    else if (move == CrowdMove.StageDive || move == CrowdMove.ClimbStage) Follow("stage diver", person, 3, 7f, () => person.Doing != move);
                    else if (move == CrowdMove.Leave) Follow("somebody walks out", person, 1, 4f, () => false);
                }
                if (!person.IsDown) down.Remove(person);
                else if (down.Add(person) && Random.value < 0.4f) Follow("somebody falls", person, 1, 3f, () => false);
            }
            newest = seen;
        }

        void Follow(string name, PitMosher person, int weight, float seconds, Func<bool> over)
        {
            Vector3 last = person.HeadPlace;
            Happened(name, weight, seconds, t => last = IsHere(person) ? person.HeadPlace : last, () => !IsHere(person) || over());
        }

        void Happened(string name, int weight, float seconds, Func<float, Vector3> place, Func<bool> over)
        {
            if (weight == 1 && Time.time < nextSmall) return;
            if (news != null && news.weight >= weight && Time.time < newsAt + StaysNews) return;
            news = new Sight { name = name, weight = weight, seconds = seconds, place = place, over = over };
            newsAt = Time.time;
        }

        bool IsHere(PitMosher person)
        {
            foreach (PitMosher other in pit.Crowd)
                if (other == person) return true;
            return false;
        }

        // ---------- When nothing happens ----------

        // big: the song is going off, so it's all about the crowd.
        public Sight LookRound(bool big)
        {
            var choices = new List<Sight>();
            Sweep(choices, "left to right", -1f, 1f);
            Sweep(choices, "right to left", 1f, -1f);
            choices.Add(new Sight { name = "far back", place = t => new Vector3(Mathf.Lerp(-1.5f, 1.5f, t), 1.4f, Mathf.Lerp(5f, 8f, t)) });
            if (pit != null)
            {
                if (pit.Moshing) choices.Add(new Sight { name = "the pit", place = t => pit.middle + Vector3.up * 1.1f });
                PitMosher fan = Fan();
                if (fan != null) choices.Add(Person("somebody who's into it", fan));
                if (pit.BarGuy != null && !big) choices.Add(Person("bar guy", pit.BarGuy));
            }
            if (!big)
            {
                if (band.singer != null) choices.Add(new Sight { name = "singer", seconds = 5f, place = t => band.singer.head.position });
                if (band.guitarists.Length > 1) choices.Add(new Sight { name = "bass", seconds = 5f, place = t => band.guitarists[1].body.neck.position });
            }

            while (lately.Count > 0 && lately.Count > (big ? 1 : choices.Count / 2)) lately.Dequeue();
            choices.RemoveAll(choice => lately.Contains(choice.name));
            Sight chosen = choices[Random.Range(0, choices.Count)];
            lately.Enqueue(chosen.name);
            return chosen;
        }

        void Sweep(List<Sight> choices, string name, float from, float to)
        {
            float wide = Random.Range(3f, 4.5f), far = Random.Range(3f, 5f);
            choices.Add(new Sight { name = name, place = t => new Vector3(Mathf.Lerp(from, to, t) * wide, 1.2f, far) });
        }

        Sight Person(string name, PitMosher person)
        {
            Vector3 last = person.HeadPlace;
            return new Sight { name = name, seconds = 5f, place = t => last = IsHere(person) ? person.HeadPlace : last };
        }

        // Somebody near the stage whose head is really going.
        PitMosher Fan()
        {
            PitMosher best = null;
            float most = 0f;
            foreach (PitMosher person in pit.Crowd)
            {
                if (person.IsDown || !person.OnTheFloor || person.position.z > 5f) continue;
                float score = 1f + (int)person.Mood.head + Random.value * 1.5f;
                if (score <= most) continue;
                most = score;
                best = person;
            }
            return best;
        }
    }
}
