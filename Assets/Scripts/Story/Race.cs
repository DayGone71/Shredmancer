using System;
using System.Collections.Generic;
using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.Story
{
    public enum Candidate { Nobody, Cain, Abel }

    // What player.json keeps about it.
    [Serializable]
    public class RaceState
    {
        public List<Candidate> won = new List<Candidate>(); // who won each act that's over, Act Zero first
        public Candidate mayor;                             // Nobody until the epilogue
    }

    // Cain Dashan against Abel Ratsack. The story calls EndAct when an act is over, and the city reads the rest from here:
    // the price of bread in the Park is the first thing that does.
    //   Race.EndAct(Candidate.Abel);    // the next act begins. The winner of the last act is the Mayor
    //   Race.Changed += ...             // when something that's on screen has to follow at once
    public static class Race
    {
        public const int LastAct = 3; // after Acts Zero, 1 and 2. Then comes the epilogue

        public static event Action Changed;

        static RaceState State => PlayerSave.Current.race ??= new RaceState();

        public static int Act => Mathf.Min(State.won.Count, LastAct);
        public static Candidate Mayor => State.mayor;
        public static bool Epilogue => State.mayor != Candidate.Nobody;

        // Acts Cain won, minus acts Abel won.
        public static int CainsLead => Wins(Candidate.Cain) - Wins(Candidate.Abel);

        public static int Wins(Candidate who) => State.won.FindAll(winner => winner == who).Count;

        // Nobody: a neutral act, like Act Zero. The last one needs a winner.
        public static void EndAct(Candidate winner)
        {
            if (Epilogue) return;
            bool last = State.won.Count >= LastAct;
            if (last && winner == Candidate.Nobody)
            {
                Debug.LogWarning("[Story] The last act needs a winner, because that's the Mayor.");
                return;
            }
            State.won.Add(winner);
            if (last) State.mayor = winner;
            Keep();
        }

        // Straight to the epilogue.
        public static void Elect(Candidate winner)
        {
            State.mayor = winner;
            Keep();
        }

        public static void StartOver()
        {
            PlayerSave.Current.race = new RaceState();
            Keep();
        }

        static void Keep()
        {
            PlayerSave.Current.Save();
            Changed?.Invoke();
        }

        // Unity can keep this between two plays.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Changed = null;
    }
}
