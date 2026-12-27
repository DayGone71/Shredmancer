using System;
using Shredmancer.Characters;
using Shredmancer.World;
using UnityEngine;

namespace Shredmancer.Drinks
{
    // Every number about drinks, and every counter that sells them. Change them as you like: nothing else has to
    // change with them. What people say is in StreamingAssets/Talk. What a buzz does once it's in you is in Bodies/BodyRules.
    // The beer prices are the ones on the board behind the bar. All the other numbers are Claude's first guess.
    public static class DrinkRules
    {
        public class Drink
        {
            public string id;        // in the Talk files: {price beer}, [can pay beer], !buy beer, and what's said is in "beer"
            public int price;        // dollars
            public float hours;      // how long it takes to drink
            public float buzz;       // for the liquor. It's what you have to keep under BlackoutAt.
            public float fills;      // as food
            public float breath;     // back, right away
            public float energy;     // for the coffee: what it lends you
            public float wired;      // hours that it lasts. After that you pay for it.
            public float jitters;    // calm that you miss while it lasts
        }

        public class Counter
        {
            public string id;
            public string scene, on; // it hangs itself on this object when the scene opens. +Z is the customer's side.
            public string name, prompt, file;
            public string[] drinks;
            public Vector3 stands;   // whoever serves, measured from that object
            public Vector3 middle, size; // the box to look at, measured the same way
            public Func<PersonRecipe> look;
        }

        public static readonly Drink[] Drinks =
        {
            new Drink { id = "beer", price = 3, hours = 0.15f, buzz = 12f, fills = 2f },
            new Drink { id = "cold beer", price = 5, hours = 0.15f, buzz = 12f, fills = 2f, breath = 35f },
            new Drink { id = "stout", price = 6, hours = 0.25f, buzz = 16f, fills = 12f }, // half a meal
            new Drink { id = "shot", price = 4, buzz = 22f },
            new Drink { id = "coffee", price = 2, hours = 0.25f, energy = 15f, wired = 3f, jitters = 3f },
            new Drink { id = "espresso", price = 3, hours = 0.05f, energy = 25f, wired = 2f, jitters = 10f },
        };

        static readonly string[] Liquor = { "beer", "cold beer", "stout", "shot" };

        static readonly Vector3 BehindTheBar = new Vector3(-0.35f, 0f, 0.74f), BarMiddle = new Vector3(-0.35f, 1.5f, 0.78f), BarSize = new Vector3(2.2f, 1.3f, 0.5f);

        // The people are stand-ins without a name. The one at The Lion's Den is probably the owner, once dDd has made them.
        public static readonly Counter[] Counters =
        {
            new Counter { id = "den", scene = Places.Club, on = "Bar", name = "The bartender", prompt = "order a drink", file = "Bartender", drinks = Liquor,
                          stands = BehindTheBar, middle = BarMiddle, size = BarSize, look = Den },
            new Counter { id = "maze", scene = Places.Hall, on = "Bar", name = "The bartender", prompt = "order a drink", file = "Bartender", drinks = Liquor,
                          stands = BehindTheBar, middle = BarMiddle, size = BarSize, look = Maze },
            new Counter { id = "maze 2", scene = Places.Hall, on = "Second bar", name = "The other bartender", prompt = "order a drink", file = "Bartender", drinks = Liquor,
                          stands = BehindTheBar, middle = BarMiddle, size = BarSize, look = OtherMaze },
            new Counter { id = "coffee", scene = Places.Coffee, on = "Coffee Counter", name = "The barista", prompt = "talk to the barista", file = "Barista", drinks = new[] { "coffee", "espresso" },
                          stands = new Vector3(-0.1f, 0f, -0.62f), middle = new Vector3(-0.1f, 1.45f, -0.55f), size = new Vector3(1.2f, 1.1f, 0.5f), look = Barista },
        };

        public static Drink Find(string id) => Array.Find(Drinks, drink => drink.id == id);

        // ---------- A round for everybody: they get rowdier, and it lasts all night ----------

        public const int RoundPerPerson = 2, CheapestRound = 20, DearestRound = 100; // dollars
        public const float RoundMakesRowdy = 0.4f;   // of 1. So the third one is the last that does anything.
        public const float RoundMakesDrunk = 0.35f;  // each of them, about. At 1 they fall over everything.
        public const float RowdyUntil = 6f;          // o'clock

        public static int RoundPrice(int people) => Mathf.Clamp(Mathf.CeilToInt(people * RoundPerPerson / 5f) * 5, CheapestRound, DearestRound);

        // ---------- Too much: the night ends for you ----------

        public const float WarnedAt = 76f;           // buzz where the bartender says something
        public const float BlackoutAt = 100f;
        public const float WakesAt = 13f;            // o'clock, at home
        public const float LosesShare = 0.25f;       // of your cash
        public const int LosesAtMost = 40;           // dollars
        public const float BlackoutHead = 25f, BlackoutFood = 25f, BlackoutEnergy = 40f; // what it costs, and all the energy you wake up with

        // ---------- Who's behind the counter ----------

        static PersonRecipe Den()
        {
            var hair = new HairStyle { line = HairLines.BaldOnTop, type = HairType.Straight, beardLine = HairLines.Moustache, beardType = HairType.Straight, roots = new Color(0.20f, 0.18f, 0.18f), tips = new Color(0.45f, 0.43f, 0.42f) };
            hair.Set(null, 0.30f);
            hair.SetBeard(0.05f, 0.08f, 0.35f);
            return new PersonRecipe
            {
                name = "Bartender at The Lion's Den",
                height = 1.08f, head = 1.05f, torso = 1.2f, shoulders = 1.2f, belly = 0.4f, chest = 0.3f, arms = 1.3f, legs = 1.1f, neck = 1.2f,
                skin = new Color(0.62f, 0.43f, 0.31f), eyeColour = new Color(0.33f, 0.22f, 0.10f),
                eyes = 3, brows = 3, nose = 3, mouth = 0, hair = hair,
                shirt = 0, trousers = 0, cut = PersonRecipe.Cut.Sleeveless, gauntlets = true,
            };
        }

        static PersonRecipe Maze()
        {
            var hair = new HairStyle { type = HairType.Straight, roots = new Color(0.30f, 0.05f, 0.06f), tips = new Color(0.62f, 0.10f, 0.10f) };
            hair.Set(null, 0.42f);
            hair.Set(d => d.z > 0.30f && d.y > 0.30f && Mathf.Abs(d.x) < 0.55f, 0.10f);
            return new PersonRecipe
            {
                name = "Bartender at Minotaur's Maze",
                height = 1.0f, torso = 0.92f, shoulders = 0.92f, waist = 0.8f, hips = 1.1f, bust = 0.4f, arms = 0.85f, neck = 0.85f,
                skin = new Color(0.86f, 0.66f, 0.55f), eyeColour = new Color(0.30f, 0.45f, 0.35f),
                eyes = 3, brows = 1, nose = 0, mouth = 0, paint = 1, hair = hair,
                shirt = 7, trousers = 2, cut = PersonRecipe.Cut.TShirt, earrings = true, bangles = 3,
            };
        }

        static PersonRecipe OtherMaze()
        {
            PersonRecipe twin = Maze(); // nobody has ever seen them both at once
            twin.name = "The other bartender at Minotaur's Maze";
            twin.hair.roots = new Color(0.05f, 0.07f, 0.24f);
            twin.hair.tips = new Color(0.12f, 0.24f, 0.62f);
            twin.eyeColour = new Color(0.45f, 0.30f, 0.12f);
            return twin;
        }

        // She sings. Nobody has asked her yet.
        static PersonRecipe Barista()
        {
            var hair = new HairStyle { type = HairType.Wavy, roots = new Color(0.07f, 0.05f, 0.06f), tips = new Color(0.15f, 0.42f, 0.40f) };
            hair.Set(null, 0.28f);
            hair.Set(d => d.z > 0.30f && d.y > 0.30f && Mathf.Abs(d.x) < 0.55f, 0.12f);
            return new PersonRecipe
            {
                name = "The barista",
                height = 0.98f, torso = 0.9f, shoulders = 0.88f, waist = 0.84f, hips = 1.12f, bust = 0.35f, arms = 0.78f, legs = 0.95f, neck = 0.8f,
                skin = new Color(0.56f, 0.37f, 0.27f), eyeColour = new Color(0.20f, 0.42f, 0.38f),
                eyes = 4, brows = 0, nose = 0, mouth = 1, hair = hair,
                shirt = 9, trousers = 1, cut = PersonRecipe.Cut.LongSleeves, shoes = PersonRecipe.Shoes.RedTrainers, earrings = true, choker = true,
            };
        }
    }

    // What the drinks remember. It's in the save file.
    [Serializable]
    public class DrinkState
    {
        public string rowdyIn = "";    // the scene where you bought a round
        public float rowdy;            // 0 to 1
        public double rowdyUntil = -1; // hours, like DayClock.Now
        public int blackouts;
        public bool metBarista, metBartender;
    }
}
