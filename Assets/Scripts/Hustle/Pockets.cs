using System;
using System.Collections.Generic;
using Shredmancer.Days;
using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.Hustle
{
    // What's saved about the Js, in player.json. Pockets is the way to get at it.
    [Serializable]
    public class HustleState
    {
        [Serializable]
        public class Dealing
        {
            public string with;      // the id of a customer, or "jay"
            public int day, today;   // Js that changed hands on that day
            public int ever;
            public bool met;
        }

        public int js; // on you
        public List<Dealing> dealings = new List<Dealing>();
    }

    // The Js you carry, and how many everybody still gives or takes today. Talking is the only way in, so there's
    // no inventory screen: whoever you talk to tells you what you have.
    public static class Pockets
    {
        const string Jay = "jay";

        static HustleState State => PlayerSave.Current.hustle;

        public static int Js => State.js;
        public static int Room => Mathf.Max(0, HustleRules.MostOnYou - Js);

        static int Today => DayRules.Day(DayClock.Now - HustleRules.NewDayAt);

        static HustleState.Dealing With(string who)
        {
            HustleState.Dealing dealing = State.dealings.Find(one => one.with == who);
            if (dealing == null) State.dealings.Add(dealing = new HustleState.Dealing { with = who });
            if (dealing.day != Today)
            {
                dealing.day = Today;
                dealing.today = 0;
            }
            return dealing;
        }

        // ---------- Uncle Jay ----------

        public static int JayHasLeft => Mathf.Max(0, HustleRules.JayGivesADay - With(Jay).today);
        public static int CanTake => Mathf.Min(JayHasLeft, Room);

        // Returns how many you got.
        public static int Take(int count)
        {
            count = Mathf.Clamp(count, 0, CanTake);
            State.js += count;
            Count(Jay, count);
            return count;
        }

        // ---------- Customers ----------

        public static int StillWants(HustleRules.Customer customer) => Mathf.Max(0, customer.mostADay - With(customer.id).today);
        public static int CanSell(HustleRules.Customer customer) => Mathf.Min(Js, StillWants(customer));

        // Returns what they paid.
        public static int Sell(HustleRules.Customer customer, int count)
        {
            count = Mathf.Clamp(count, 0, CanSell(customer));
            State.js -= count;
            PlayerSave.Current.cash += count * customer.price;
            Count(customer.id, count);
            return count * customer.price;
        }

        static void Count(string who, int count)
        {
            HustleState.Dealing dealing = With(who);
            dealing.today += count;
            dealing.ever += count;
            PlayerSave.Current.Save();
        }

        // True the first time you talk to somebody.
        public static bool Meet(string who)
        {
            HustleState.Dealing dealing = With(who);
            if (dealing.met) return false;
            dealing.met = true;
            PlayerSave.Current.Save();
            return true;
        }

        public static bool MeetJay() => Meet(Jay);
        public static bool HasMet(string who) => With(who).met;

        // ---------- For the notepad ----------

        public static void Fill(int count)
        {
            State.js = Mathf.Clamp(count, 0, HustleRules.MostOnYou);
            PlayerSave.Current.Save();
        }

        public static void ForgetToday()
        {
            foreach (HustleState.Dealing dealing in State.dealings) dealing.today = 0;
            PlayerSave.Current.Save();
        }

        public static void Forget(string who)
        {
            State.dealings.RemoveAll(one => one.with == who);
            PlayerSave.Current.Save();
        }

        public static void ForgetEverything()
        {
            PlayerSave.Current.hustle = new HustleState();
            PlayerSave.Current.Save();
        }
    }
}
