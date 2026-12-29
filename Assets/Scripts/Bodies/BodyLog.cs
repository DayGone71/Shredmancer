using System;
using System.Collections.Generic;
using Shredmancer.Days;
using UnityEngine;

namespace Shredmancer.Bodies
{
    // What happened to your body and what every bit of it did, for the numbers on F9 (BodyNumbers).
    // Around anything that changes the body:
    //   using (BodyLog.During("Espresso")) { ... }
    // It compares before and after. Something inside something else counts as part of the outer one.
    public static class BodyLog
    {
        public class Entry
        {
            public double when;   // hours, like DayClock.Now
            public string what;
            public float[] change; // in the order of Fields. null: only words
            internal float at;    // seconds
        }

        public class Field
        {
            public string name, unit = "";
            public bool isDebt; // more of it is worse
            public Func<float> value;
        }

        const int Most = 30;
        const float SameThing = 4f; // seconds. Three hits in a row are one line.

        public static readonly Field[] Fields = MakeFields();
        public static readonly List<Entry> Entries = new List<Entry>(); // the newest first
        static int depth;

        static Field[] MakeFields()
        {
            var fields = new List<Field>
            {
                New(BodyRules.Energy, () => PlayerBody.State.energy),
                New(BodyRules.Food, () => PlayerBody.State.food),
                New("Food quality", () => PlayerBody.State.foodQuality),
                New("Breath", () => PlayerBody.Breath),
                New(BodyRules.Stamina, () => PlayerBody.State.stamina),
                New(BodyRules.Calm, () => PlayerBody.CalmNow),
                New(BodyRules.Buzz, () => PlayerBody.State.buzz),
                New(BodyRules.Strength, () => PlayerBody.State.strength),
            };
            for (int i = 0; i < BodyRules.Parts.Length; i++)
            {
                int part = i;
                fields.Add(New(BodyRules.Parts[i], () => PlayerBody.State.condition[part]));
            }
            fields.Add(New("Energy owed", () => PlayerBody.State.energyOwed, isDebt: true));
            fields.Add(New("Food owed", () => PlayerBody.State.foodOwed, isDebt: true));
            fields.Add(New("Coffee works", () => PlayerBody.State.wiredLeft, " h"));
            fields.Add(New("J works", () => PlayerBody.State.jLeft, " h"));
            fields.Add(New("Smoke works", () => PlayerBody.State.smokeLeft, " h"));
            return fields.ToArray();
        }

        static Field New(string name, Func<float> value, string unit = "", bool isDebt = false)
            => new Field { name = name, value = value, unit = unit, isDebt = isDebt };

        public static Scope During(string what) => new Scope(what);

        public readonly struct Scope : IDisposable
        {
            readonly string what;
            readonly float[] before;

            internal Scope(string what)
            {
                this.what = what;
                before = depth++ == 0 ? Now() : null;
            }

            public void Dispose()
            {
                depth--;
                if (before == null) return;
                float[] change = Now();
                for (int i = 0; i < change.Length; i++) change[i] -= before[i];
                Add(what, change);
            }
        }

        static float[] Now() => Array.ConvertAll(Fields, field => field.value());

        // Only words, like a coffee that stops working.
        public static void Note(string what) => Add(what, null);

        static void Add(string what, float[] change)
        {
            Entry last = Entries.Count > 0 ? Entries[0] : null;
            if (last != null && change != null && last.change != null && last.what == what && Time.unscaledTime - last.at < SameThing)
            {
                for (int i = 0; i < change.Length; i++) last.change[i] += change[i];
                last.at = Time.unscaledTime;
                return;
            }
            Entries.Insert(0, new Entry { when = DayClock.Now, what = what, change = change, at = Time.unscaledTime });
            if (Entries.Count > Most) Entries.RemoveAt(Most);
        }

        // Unity can keep these between two plays.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            Entries.Clear();
            depth = 0;
        }
    }
}
