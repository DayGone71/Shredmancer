using System.Collections.Generic;
using UnityEngine;

namespace Shredmancer.Pit
{
    // The part of MoshPit about the room: who's in, who comes and goes, and where everybody stands.
    //
    // For whoever knows about music (the genre critic):
    //   Crowd             everybody who's in. Each has a Number (nobody else ever had it) and a Mood to fill in
    //   Directed = true   you do the deciding now. Without it people do a bit of everything by themselves
    //   Arrive(5)         five more come in through the door, one by one
    //   Leave(person)     they've had enough
    //   person.Say("nice"), Send(person, move), StartPit(move)
    public partial class MoshPit
    {
        [Header("Coming and going")]
        [Range(0f, 1f)] public float hereAtStart = 0.4f; // the rest comes when there's music
        public float hearing = 7f;                       // metres from which you can read what people say

        public bool Directed { get; set; }
        public IReadOnlyList<PitMosher> Crowd => crowd;
        public int MostPeople => crowd.Count + away.Count;
        public int OnTheWay { get; private set; } // asked in, but not through the door yet
        public PitMosher BarGuy { get; private set; }

        // To try things out: what everybody does, whatever their mood says. Null = up to them.
        public HeadMove? AllHeads { get; set; }
        public float? AllSway { get; set; }
        public CrowdLook? AllLooks { get; set; }
        public float? AllElbowRoom { get; set; }

        readonly List<PitMosher> away = new List<PitMosher>();
        readonly List<PitMosher> atTheDoor = new List<PitMosher>();
        CrowdTalk talk;
        Vector3 door;
        int hereFirst, nextNumber, turn;
        float nextIn, nextPlace, nextHabit, quietFor;

        // For when the music doesn't come from the BandShow. Call it every frame. Beats are quarter notes, as you hear them.
        public void Listen(double beats, float tempo)
        {
            otherBeats = beats;
            otherTempo = tempo;
            heardAt = Time.frameCount;
        }

        double otherBeats;
        float otherTempo;
        int heardAt = -10;
        bool ListensElsewhere => Time.frameCount - heardAt <= 1;
        bool MusicPlays => ListensElsewhere ? otherBeats >= 0.0 : band.Started;

        // The camera is on stage, whatever the player's own body is doing. The crowd goes dark, like when you climb up there.
        public bool SeenFromStage { get; set; }

        public Vector3 Door => door;
        // Is there a hole in the crowd for people to throw themselves around in?
        bool PitOpen => Move != CrowdMove.Watch && Energy > 0.05f;

        // ---- drinks, see Drinks/Drinking

        // 0 to 1: how many rounds somebody bought them. They get into it sooner, come closer, fall over more,
        // come for you more often, and forgive the band for longer.
        public float Rowdy { get; set; }

        // CLAUDE WROTE THESE: placeholders
        static readonly string[] thanks = { "who bought this?", "to that one!", "CHEERS", "I love that person", "free beer. FREE BEER." };

        // about: how much drunker everybody gets, of 1.
        public void EverybodyDrinks(float about)
        {
            foreach (PitMosher person in crowd) person.Drunk = Mathf.Min(1f, person.Drunk + about * Random.Range(0.6f, 1.3f));
            // Whoever's close enough to hear says something. Not all of them.
            int said = 0, first = Random.Range(0, thanks.Length);
            foreach (PitMosher person in crowd)
                if (said < 3 && person.Say(thanks[(first + said) % thanks.Length])) said++;
        }

        // You went out for some air. They're still where you left them.
        void RememberTheRounds()
        {
            Rowdy = Drinks.Drinking.RowdyIn(gameObject.scene.name);
            foreach (PitMosher person in crowd) person.Drunk = Mathf.Min(1f, person.Drunk + Rowdy * Random.Range(0.5f, 1f));
        }

        // ---- in and out

        // Returns how many are coming, which is less when the place is full.
        public int Arrive(int count)
        {
            count = Mathf.Clamp(count, 0, away.Count - OnTheWay);
            OnTheWay += count;
            return count;
        }

        // False if they're busy, or if they're one of those who always stay.
        public bool Leave(PitMosher person)
        {
            if (person.Moshes && !person.Recruit || person.IsBarGuy || person.Busy || person.IsDown || !crowd.Contains(person)) return false;
            person.LeavePit();
            person.GoOut(door);
            return true;
        }

        // They've reached the door.
        public void Gone(PitMosher person)
        {
            if (!atTheDoor.Contains(person)) atTheDoor.Add(person);
        }

        // Nobody comes or goes while you're looking at the door from nearby: it doesn't open, so they'd pop in and out.
        const float DoorWatchedFrom = 12f; // metres
        bool DoorWatched
        {
            get
            {
                if (SeenFromStage || player.OnStage) return false;
                Transform eyes = player.Eyes;
                Vector3 way = door + Vector3.up - eyes.position;
                return way.magnitude < 2f || way.magnitude < DoorWatchedFrom && Vector3.Angle(eyes.forward, way) < 60f;
            }
        }

        void FindTheDoor()
        {
            GameObject marker = GameObject.Find("Entrance");
            Vector3 place = marker != null ? marker.transform.position + marker.transform.forward * 0.7f : new Vector3(hall.xMax - 1f, 0f, hall.yMax - 0.7f);
            door = new Vector3(Mathf.Clamp(place.x, hall.xMin + 0.5f, hall.xMax - 0.5f), Floor, Mathf.Clamp(place.z, hall.yMin + 0.5f, hall.yMax - 0.5f));
        }

        // Before the evening starts, some of them are still at home.
        void SendSomeHome()
        {
            var guests = crowd.FindAll(person => !person.Moshes && !person.IsBarGuy);
            int stay = Mathf.RoundToInt(guests.Count * hereAtStart);
            while (guests.Count > stay)
            {
                PitMosher person = guests[Random.Range(0, guests.Count)];
                guests.Remove(person);
                TakeOut(person);
            }
            hereFirst = crowd.Count;
        }

        void TakeOut(PitMosher person)
        {
            person.Vanish();
            crowd.Remove(person);
            people.Remove(person);
            away.Add(person);
        }

        void ComeAndGo()
        {
            if (atTheDoor.Count == 0 && OnTheWay == 0 || DoorWatched) return;
            foreach (PitMosher person in atTheDoor) TakeOut(person);
            atTheDoor.Clear();

            if (OnTheWay > 0 && Time.time > nextIn && away.Count > 0)
            {
                nextIn = Time.time + Random.Range(0.25f, 0.7f);
                OnTheWay--;
                PitMosher person = away[Random.Range(0, away.Count)];
                away.Remove(person);
                crowd.Add(person);
                people.Add(person);
                person.Number = nextNumber++;
                Vector3 spot = door;
                CrowdHabits.Decide(person, Playing);
                bool room = BetterPlace(person, true, ref spot);
                person.ComeIn(door + new Vector3(Random.Range(-0.3f, 0.3f), 0f, 0f), spot);
                CrowdSpot corner = !room || !Directed && Random.value < 0.2f ? FreeSpot(Random.value < 0.4f ? CrowdMove.HangAtBar : Random.value < 0.5f ? CrowdMove.Chat : CrowdMove.LeanOnWall) : null;
                if (corner != null) person.HangAround(corner);
                else if (!room) Leave(person); // sold out
            }
        }

        // ---- while nobody directs them

        void Habits()
        {
            quietFor = MusicPlays ? 0f : quietFor + Time.deltaTime;
            if (Directed || Time.time < nextHabit || crowd.Count == 0) return;
            nextHabit = Time.time + 5f / crowd.Count; // everybody thinks about it every five seconds or so
            PitMosher person = crowd[Random.Range(0, crowd.Count)];
            CrowdHabits.Decide(person, Playing);
            if (Playing && Random.value < 0.12f) person.Say(CrowdHabits.Line());
            // Music brings people in. A silent band doesn't.
            if (MusicPlays && Random.value < 0.15f) Arrive(1);
            else if (quietFor > 40f && crowd.Count > hereFirst && Random.value < 0.03f) Leave(person);
        }

        public bool Say(PitMosher person, string line)
        {
            if (talk == null) talk = CrowdTalk.Make(this);
            return talk.Say(person, line);
        }

        // ---- where everybody stands

        // A few of them at a time think about moving up, back, or away from the pit.
        void SettleTheCrowd()
        {
            int moves = 0;
            if (PitOpen)
                foreach (PitMosher person in crowd)
                {
                    if (moves >= 3) break;
                    if (person.Moshes || !person.OnTheFloor || person.Busy || !InTheWay(person.home, person.radius)) continue;
                    MoveUp(person, true);
                    moves++;
                }
            if (Time.time < nextPlace || crowd.Count == 0) return;
            nextPlace = Time.time + 0.06f;
            turn = (turn + 1) % crowd.Count;
            PitMosher next = crowd[turn];
            if (!next.Moshes && next.OnTheFloor && !next.Busy && !next.IsDown && next.Restless) MoveUp(next, false);
        }

        bool InTheWay(Vector3 place, float size) => PitOpen && Flat(place - middle).magnitude < radius + size + 0.1f;

        void MoveUp(PitMosher person, bool must)
        {
            Vector3 spot = person.home;
            if (BetterPlace(person, must, ref spot)) person.GoStand(spot);
        }

        // Tries a few places, close by and further off. False if none is really better than the one they have.
        bool BetterPlace(PitMosher person, bool must, ref Vector3 spot)
        {
            float best = must ? float.PositiveInfinity : Dislike(person, person.home) - 0.8f;
            bool found = false;
            for (int i = 0; i < (must ? 40 : 20); i++)
            {
                Vector3 place = i % 2 == 0
                    ? new Vector3(Random.Range(area.xMin, area.xMax), Floor, Random.Range(area.yMin, area.yMax))
                    : person.home + new Vector3(Random.Range(-1.8f, 1.8f), 0f, Random.Range(-1.8f, 1.8f));
                place.x = Mathf.Clamp(place.x, area.xMin + person.radius, area.xMax - person.radius);
                place.z = Mathf.Clamp(place.z, area.yMin + person.radius, area.yMax - person.radius);
                float score = Dislike(person, place) + 0.12f * Flat(place - person.home).magnitude;
                if (score >= best) continue;
                best = score;
                spot = place;
                found = true;
            }
            return found;
        }

        // Roughly in metres away from the perfect place.
        float Dislike(PitMosher person, Vector3 place)
        {
            if (InTheWay(place, person.radius)) return float.PositiveInfinity;
            float close = person.Mood.closeness, room = Mathf.Lerp(0.02f, 0.9f, AllElbowRoom ?? person.Mood.elbowRoom);
            if (AllElbowRoom < 0.3f) close = Mathf.Max(close, 0.9f);
            float score = Mathf.Abs(place.z - area.yMin - person.radius - (1f - close) * (area.height - 1f)) + 0.3f * close * Mathf.Abs(place.x - stage.x);
            // Somebody has to stand at the edge of the pit and push people back in.
            float fromPit = Flat(place - middle).magnitude - radius - person.radius;
            if (PitOpen && person.Number % 5 < 2 && fromPit < 1.5f) score -= 1.2f * (1.5f - fromPit);
            if (player.Present)
            {
                float fromYou = Flat(place - player.transform.position).magnitude - person.radius;
                if (fromYou < 0.4f) return float.PositiveInfinity;
            }
            foreach (PitMosher other in crowd)
            {
                if (other == person || !other.OnTheFloor || other.Moshes && PitOpen) continue;
                float gap = Flat(other.home - place).magnitude - other.radius - person.radius;
                if (gap < 0f) return float.PositiveInfinity;
                if (gap < room) score += 1.3f * (room - gap) / room;
            }
            return score;
        }

        // How many people are standing around a place with their hands free.
        public int HandsAt(Vector3 place, float within, CrowdSurf surf)
        {
            int hands = 0;
            foreach (PitMosher person in crowd)
                if (Flat(person.position - place).sqrMagnitude < within * within && person.CanCarry(surf)) hands++;
            return hands;
        }

        // Somebody gets picked up a few metres from you, and comes your way.
        public bool SendOver()
        {
            if (!player.Present) return false;
            PitMosher rider = Nearest(player.position, 6f, person => !person.Moshes && person.OnTheFloor && !person.IsDown && !person.Busy
                && Flat(person.position - player.position).magnitude > 1.8f && HandsAt(person.position, 1.6f, null) >= 4);
            return rider != null && Send(rider, CrowdMove.Crowdsurf) && rider.HeadFor(player);
        }

        // You let somebody drop. That's not done.
        public void GetAngry(Vector3 where)
        {
            int angry = 0;
            foreach (PitMosher person in crowd)
            {
                if (angry >= 3 || person.IsDown || !person.Present || Flat(person.position - where).magnitude > 2.6f || Random.value < 0.4f) continue;
                person.HoldAGrudge(player);
                if (angry++ == 0) person.Say("what the hell, man?");
            }
        }
    }
}
