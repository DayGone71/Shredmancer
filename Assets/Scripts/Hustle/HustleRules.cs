using System;
using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Hustle
{
    // Every number about selling Js for Uncle Jay, and everybody who buys them. Change them as you like: nothing else
    // has to change with them. What people say is in StreamingAssets/Talk, in a file for each of them.
    // Jay's cut is the rent, so what you're paid is yours. The rent itself isn't collected yet.
    public static class HustleRules
    {
        public const int MostOnYou = 10;    // Js you can hold
        public const int JayGivesADay = 5;
        public const float NewDayAt = 6f;   // when everybody starts counting again: not at midnight, because nights are long

        public class Customer
        {
            public string id;           // in the save file and in BuyerSpot, so don't change it
            public string name, prompt;
            public string file;         // in StreamingAssets/Talk
            public int price = 20;      // dollars for one J
            public int mostADay;
            public Func<PersonRecipe> look; // null for somebody with a body of their own
        }

        public static readonly Customer[] Customers =
        {
            new Customer { id = "sledge", name = "Sledge Jackson", prompt = "talk to Sledge", file = "Sledge", mostADay = 3 },
            // These two are Claude's, and their names are placeholders.
            new Customer { id = "linda", name = "Night-Shift Linda", prompt = "talk to Linda", file = "Linda", mostADay = 2, look = Linda },
            new Customer { id = "todd", name = "Two-Beer Todd", prompt = "talk to Todd", file = "Todd", mostADay = 2, look = Todd },
            // And so are these three, in the park.
            new Customer { id = "doreen", name = "Duck-Pond Doreen", prompt = "talk to Doreen", file = "Doreen", mostADay = 2, look = Doreen },
            new Customer { id = "hank", name = "Hacky-Sack Hank", prompt = "talk to Hank", file = "Hank", mostADay = 2, look = Hank },
            new Customer { id = "marv", name = "Midnight Marv", prompt = "talk to Marv", file = "Marv", mostADay = 2, look = Marv },
        };

        public static Customer Find(string id) => Array.Find(Customers, customer => customer.id == id);

        // On the bench at the bus stop, on her way to work or on her way back.
        static PersonRecipe Linda()
        {
            var hair = new HairStyle { type = HairType.Curly, roots = new Color(0.48f, 0.47f, 0.47f), tips = new Color(0.78f, 0.74f, 0.70f) };
            hair.Set(null, 0.30f);
            hair.Set(d => d.z > 0.30f && d.y > 0.30f && Mathf.Abs(d.x) < 0.55f, 0.11f);
            return new PersonRecipe
            {
                name = "Night-Shift Linda",
                height = 1.0f, torso = 1.0f, shoulders = 0.98f, waist = 0.85f, hips = 1.3f, bust = 0.6f, belly = 0.2f, glutes = 0.3f, neck = 0.8f, arms = 0.95f, legs = 1.1f,
                skin = new Color(0.45f, 0.28f, 0.19f), eyeColour = new Color(0.30f, 0.17f, 0.08f),
                eyes = 2, brows = 2, nose = 2, mouth = 1, hair = hair,
                shirt = 5, jacket = 0, trousers = 1, cut = PersonRecipe.Cut.TShirt, shoes = PersonRecipe.Shoes.WhiteTrainers, earrings = true, bangles = 2,
            };
        }

        // Outside The Lion's Den, from before the doors open until long after.
        static PersonRecipe Todd()
        {
            var hair = new HairStyle { line = HairLines.BaldOnTop, type = HairType.Straight, beardLine = HairLines.Moustache, beardType = HairType.Straight, roots = new Color(0.72f, 0.54f, 0.28f), tips = new Color(0.86f, 0.70f, 0.42f) };
            hair.Set(null, 0.38f);
            hair.SetBeard(0f, 0.10f, 0.35f);
            return new PersonRecipe
            {
                name = "Two-Beer Todd",
                height = 1.12f, head = 1.12f, torso = 1.1f, shoulders = 1.05f, belly = 0.55f, arms = 0.9f, legs = 0.85f,
                skin = new Color(0.90f, 0.70f, 0.60f), eyeColour = new Color(0.25f, 0.47f, 0.70f),
                eyes = 5, brows = 4, nose = 4, mouth = 2, hair = hair,
                shirt = 2, trousers = 2, cut = PersonRecipe.Cut.Sleeveless, shoes = PersonRecipe.Shoes.RedTrainers,
            };
        }

        // On a bench at the pond. The ducks know her, and she knows things about the ducks.
        static PersonRecipe Doreen()
        {
            var hair = new HairStyle { type = HairType.Wavy, roots = new Color(0.80f, 0.79f, 0.80f), tips = new Color(0.72f, 0.60f, 0.78f) };
            hair.Set(null, 0.34f);
            hair.Set(d => d.z > 0.30f && d.y > 0.30f && Mathf.Abs(d.x) < 0.55f, 0.08f);
            return new PersonRecipe
            {
                name = "Duck-Pond Doreen",
                height = 0.94f, torso = 1.1f, shoulders = 0.95f, waist = 0.95f, hips = 1.25f, bust = 0.7f, belly = 0.4f, glutes = 0.35f, neck = 0.8f, arms = 1f, legs = 1.05f,
                skin = new Color(0.86f, 0.66f, 0.55f), eyeColour = new Color(0.33f, 0.50f, 0.42f),
                eyes = 3, brows = 1, nose = 3, mouth = 2, hair = hair,
                shirt = 4, jacket = 0, trousers = 1, cut = PersonRecipe.Cut.TShirt, shoes = PersonRecipe.Shoes.WhiteTrainers, earrings = true, bangles = 4,
            };
        }

        // Against his tree. There's nobody left who still plays with him.
        static PersonRecipe Hank()
        {
            var hair = new HairStyle { line = HairLines.Full, type = HairType.Straight, beardLine = HairLines.Moustache, beardType = HairType.Straight, roots = new Color(0.35f, 0.21f, 0.10f), tips = new Color(0.62f, 0.42f, 0.22f) };
            hair.Set(null, 0.52f);
            hair.SetBeard(0f, 0.05f, 0.35f);
            return new PersonRecipe
            {
                name = "Hacky-Sack Hank",
                height = 1.14f, torso = 0.88f, shoulders = 0.98f, waist = 0.9f, arms = 0.78f, legs = 0.95f, neck = 0.9f,
                skin = new Color(0.76f, 0.54f, 0.40f), eyeColour = new Color(0.36f, 0.24f, 0.12f),
                eyes = 4, brows = 3, nose = 1, mouth = 3, hair = hair,
                shirt = 1, trousers = 2, cut = PersonRecipe.Cut.Sleeveless, shoes = PersonRecipe.Shoes.WhiteTrainers, bangles = 1,
            };
        }

        // Across from the stone, when there's nobody else. He's waiting for the moon to get where it's going.
        static PersonRecipe Marv()
        {
            var hair = new HairStyle { line = HairLines.BaldOnTop, type = HairType.Straight, roots = new Color(0.07f, 0.06f, 0.07f), tips = new Color(0.16f, 0.14f, 0.16f) };
            hair.Set(null, 0.55f);
            return new PersonRecipe
            {
                name = "Midnight Marv",
                height = 1.08f, head = 1.08f, torso = 0.9f, shoulders = 0.9f, arms = 0.75f, legs = 0.8f, neck = 0.85f,
                skin = new Color(0.88f, 0.80f, 0.76f), eyeColour = new Color(0.62f, 0.66f, 0.70f),
                eyes = 1, brows = 0, nose = 2, mouth = 0, hair = hair,
                shirt = 0, jacket = 1, trousers = 0, cut = PersonRecipe.Cut.TShirt, shoes = PersonRecipe.Shoes.BlackBoots,
            };
        }
    }
}
