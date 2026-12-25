using System;
using UnityEngine;

namespace Shredmancer.Characters
{
    // Rolls random metalheads. Bodies, faces, hair and clothes are rolled separately, so the
    // creator can reroll just one of them.
    public class PersonDice
    {
        readonly System.Random dice;

        public PersonDice(int seed) => dice = new System.Random(seed);

        public PersonRecipe Roll()
        {
            var person = new PersonRecipe();
            RollBody(person);
            RollFace(person);
            RollHair(person);
            RollClothes(person);
            person.name = RollName();
            return person;
        }

        // ---------- Body ----------

        public void RollBody(PersonRecipe p)
        {
            bool woman = Chance(0.42f);
            p.belly = p.abs = p.chest = p.glutes = p.bust = 0f;
            p.waist = p.hips = p.torso = p.legLength = p.neck = 1f;
            p.height = Bell(0.84f, 1.26f);
            p.head = Bell(0.82f, 1.28f);
            p.arms = Bell(0.7f, 1.35f);
            p.legs = Bell(0.75f, 1.35f);
            if (woman)
            {
                p.height = Bell(0.95f, 1.26f);
                p.head = Bell(0.82f, 1.1f);
                p.torso = Bell(0.74f, 1.02f);
                p.shoulders = p.torso * Bell(0.95f, 1.15f);
                p.waist = Between(0.60f, 0.90f);
                p.hips = Between(1.05f, 1.55f);
                p.bust = Between(0.12f, 1f);
                p.glutes = Between(0.1f, 1f);
                p.legLength = Between(0.95f, 1.25f);
                p.neck = Between(0.65f, 0.9f);
                p.arms *= 0.85f;
            }
            else
            {
                p.shoulders = Bell(0.85f, 1.35f);
                p.chest = Chance(0.4f) ? Between(0.1f, 0.6f) : 0f;
                p.glutes = Chance(0.25f) ? Between(0.2f, 0.8f) : 0f;
            }

            // And then some people are built for the pit.
            switch (Pick(woman ? 9 : 7))
            {
                case 0: // a beanpole
                    p.height = Between(1.18f, 1.33f);
                    p.torso *= 0.85f;
                    p.arms = p.legs = Between(0.62f, 0.8f);
                    p.legLength = Between(1.1f, 1.3f);
                    break;
                case 1: // a wall
                    p.torso = Between(1.2f, 1.5f);
                    p.shoulders = Between(1.4f, 1.7f);
                    p.arms = Between(1.4f, 2f);
                    p.legs = Between(1.2f, 1.6f);
                    p.waist = Between(0.7f, 0.95f);
                    p.chest = woman ? 0.2f : Between(0.6f, 1f);
                    p.abs = Between(0.5f, 1f);
                    break;
                case 2: // a barrel
                    p.belly = Between(0.45f, 1f);
                    p.torso = Between(1.05f, 1.45f);
                    p.shoulders = p.torso;
                    p.hips = Between(1.1f, 1.4f);
                    p.waist = 1f;
                    p.legs = Between(1.0f, 1.5f);
                    p.arms = Between(1.0f, 1.5f);
                    break;
                case 3 when !woman: // a dwarf, and RollHair sees to the beard
                    p.height = Between(0.74f, 0.86f);
                    p.head = Between(1.0f, 1.25f);
                    p.torso = Between(1.1f, 1.4f);
                    p.shoulders = Between(1.2f, 1.5f);
                    p.arms = Between(1.1f, 1.6f);
                    break;
                default:
                    if (!woman && Chance(0.35f)) p.belly = Between(0.1f, 0.5f);
                    if (Chance(0.2f)) p.abs = Between(0.3f, 0.8f);
                    break;
            }
        }

        // ---------- Face ----------

        public void RollFace(PersonRecipe p)
        {
            PersonParts parts = PersonParts.Loaded;
            p.skin = Color.Lerp(PersonColours.Skin[Pick(PersonColours.Skin.Length)], PersonColours.Skin[Pick(PersonColours.Skin.Length)], Between(0f, 0.35f));
            p.eyeColour = PersonColours.Eyes[Pick(PersonColours.Eyes.Length)];
            p.eyes = p.bust > 0f && Chance(0.5f) ? Find(parts.eyes, "Lashes") : Pick(parts.eyes.Length);
            p.brows = Pick(parts.brows.Length);
            if (p.bust > 0f && Chance(0.6f)) p.brows = Find(parts.brows, "Arched");
            p.nose = Pick(parts.noses.Length);
            if (p.bust > 0f && Chance(0.6f)) p.nose = Find(parts.noses, "Small");
            p.mouth = Pick(parts.mouths.Length);
            p.paint = Chance(0.38f) ? Pick(parts.paints.Length) : -1;
        }

        // ---------- Hair ----------

        public void RollHair(PersonRecipe p)
        {
            bool woman = p.bust > 0f;
            var hair = new HairStyle { type = Pick(3) == 0 ? HairType.Curly : Pick(2) };
            if (Chance(0.12f)) hair.type = HairType.Coily;
            if (!woman) hair.line = Chance(0.55f) ? HairLines.Full : Chance(0.5f) ? HairLines.WidowsPeak : Chance(0.5f) ? HairLines.Receding : HairLines.ThinOnTop;
            else if (Chance(0.25f)) hair.line = HairLines.WidowsPeak;
            RollHairColour(hair);
            switch (Pick(woman ? 11 : 15))
            {
                default: // long all over, which is what most of the crowd came with
                    hair.SetDensity(HairRegion.Head, Between(0.6f, 1f));
                    hair.Set(null, Between(0.32f, 0.72f));
                    if (Chance(0.35f)) hair.Set(IsFront, Between(0.08f, 0.12f)); // bangs
                    break;
                case 0: // a mohawk
                    float sides = Chance(0.5f) ? 0f : HairStyle.Stubble;
                    hair.type = Pick(2);
                    hair.line = HairLines.Full;
                    hair.Set(null, sides);
                    hair.Set(d => Mathf.Abs(d.x) < 0.19f && d.y > 0.2f, Between(0.12f, 0.34f), Between(0.8f, 1f));
                    if (Chance(0.4f)) hair.Set(d => d.y < 0f && d.z < -0.5f, Between(0.15f, 0.4f));
                    if (Chance(0.7f)) hair.roots = hair.tips = Loud();
                    break;
                case 1: // shaved sides, everything else long
                    bool both = Chance(0.6f);
                    hair.Set(null, Between(0.35f, 0.65f));
                    hair.Set(d => d.y < 0.62f && (d.x < -0.42f || both && d.x > 0.42f), HairStyle.Stubble);
                    break;
                case 2: // an afro
                    hair.type = HairType.Coily;
                    hair.SetDensity(HairRegion.Head, Between(0.8f, 1f));
                    hair.Set(null, Between(0.15f, 0.55f));
                    break;
                case 3: // short and spiky
                    hair.type = Pick(2);
                    hair.SetDensity(HairRegion.Head, 0.9f);
                    hair.Set(null, Between(0.06f, 0.15f), Between(0.7f, 1f));
                    break;
                case 4: // a bob with bangs
                    hair.type = Pick(2);
                    hair.line = HairLines.Full;
                    hair.Set(d => true, 0f);
                    float bob = Between(0.17f, 0.25f);
                    // Hair from higher up has further to go to the same line.
                    foreach (float height in new[] { -1f, 0f, 0.25f, 0.5f, 0.7f, 0.85f, 0.95f })
                        hair.Set(d => d.y >= height, bob + 0.16f * Mathf.Max(0f, height));
                    hair.Set(IsFront, Between(0.09f, 0.12f));
                    break;
                case 5: // a mullet
                    hair.type = Pick(3);
                    hair.Set(null, Between(0.05f, 0.09f), 0.5f);
                    hair.Set(d => d.z < -0.35f && d.y < 0.75f, Between(0.25f, 0.5f));
                    break;
                case 6: // layers: short on top, longer further down
                    float top = Between(0.10f, 0.16f), bottom = Between(0.35f, 0.6f);
                    hair.SetDensity(HairRegion.Head, 1f);
                    foreach (float height in new[] { 1f, 0.85f, 0.65f, 0.4f, 0.1f })
                        hair.Set(d => d.y < height, Mathf.Lerp(bottom, top, height));
                    break;
                case 11: // a buzz cut, or nothing at all
                    if (Chance(0.5f)) hair.line = HairLines.None;
                    hair.type = HairType.Flat;
                    hair.Set(null, Between(0.004f, 0.012f));
                    break;
                case 12: // bald on top, and not letting go of the rest
                    hair.line = HairLines.BaldOnTop;
                    hair.SetDensity(HairRegion.Head, Between(0.4f, 0.8f));
                    hair.Set(null, Between(0.25f, 0.6f));
                    break;
                case 13: // short and tidy, came straight from work
                    hair.type = HairType.Flat;
                    hair.Set(null, Between(0.008f, 0.015f));
                    hair.Set(d => d.y > 0.55f, Between(0.02f, 0.07f));
                    break;
            }

            hair.back = HairLines.CombedBack(hair.line);

            bool dwarf = p.height < 0.88f;
            bool shortish = p.height < 1f; // a beard says how old they are
            if (!woman && (dwarf || shortish || Chance(0.55f)))
            {
                float length = dwarf || Chance(0.45f) ? Between(0.10f, 0.34f) : Between(0.005f, 0.03f);
                hair.beardLine = dwarf || Chance(0.45f) ? HairLines.FullBeard : Pick(4) switch
                {
                    0 => HairLines.HighCheeks,
                    1 => HairLines.Patchy,
                    _ => HairLines.Goatee,
                };
                hair.SetDensity(HairRegion.Beard, Between(0.6f, 1f));
                hair.SetBeard(length, Mathf.Min(length, 0.03f));
                hair.beardType = length < 0.05f ? HairType.Flat : hair.type == HairType.Flat ? Pick(2) : hair.type;
            }
            else if (!woman && Chance(0.3f))
            {
                hair.beardLine = HairLines.Moustache;
                bool trimmed = Chance(0.5f);
                hair.beardType = trimmed ? HairType.Flat : Pick(2);
                hair.SetBeard(0f, trimmed ? 0.02f : Between(0.07f, 0.14f), Between(0f, 1f));
            }
            p.hair = hair;
        }

        static bool IsFront(Vector3 d) => d.z > 0.30f && d.y > 0.30f && Mathf.Abs(d.x) < 0.55f;

        void RollHairColour(HairStyle hair)
        {
            hair.roots = PersonColours.Hair[Pick(PersonColours.NaturalHair)];
            hair.tips = hair.roots * 1.5f;
            hair.tips.a = 1f;
            float luck = Between(0f, 1f);
            if (luck < 0.14f) hair.roots = hair.tips = Loud();
            else if (luck < 0.28f) hair.tips = Loud();
        }

        Color Loud() => PersonColours.Hair[PersonColours.NaturalHair + Pick(PersonColours.Hair.Length - PersonColours.NaturalHair)];

        // ---------- Clothes ----------

        public void RollClothes(PersonRecipe p)
        {
            PersonParts parts = PersonParts.Loaded;
            bool woman = p.bust > 0f;
            p.shirt = Pick(parts.shirts.Length);
            p.trousers = Pick(parts.trousers.Length);
            if (Chance(0.45f)) p.trousers = Pick(2); // mostly just denim

            float luck = Between(0f, 1f);
            p.cut = luck < 0.5f ? PersonRecipe.Cut.TShirt : luck < 0.68f ? PersonRecipe.Cut.Sleeveless : luck < 0.84f ? PersonRecipe.Cut.LongSleeves : PersonRecipe.Cut.TShirt;
            if (woman && Chance(0.4f)) p.cut = PersonRecipe.Cut.CropTop;
            if (!woman && (p.abs > 0.4f ? Chance(0.7f) : Chance(0.12f))) p.cut = PersonRecipe.Cut.Shirtless;

            p.jacket = Chance(0.42f) ? Pick(parts.jackets.Length) : -1;
            p.legwear = woman && Chance(0.35f) ? PersonRecipe.Legwear.Skirt : Chance(0.22f) ? PersonRecipe.Legwear.Shorts : PersonRecipe.Legwear.Trousers;
            p.shoes = Chance(0.5f) ? PersonRecipe.Shoes.BlackBoots : (PersonRecipe.Shoes)Pick(woman ? 5 : 4);
            p.bulletBelt = Chance(0.22f);
            p.gauntlets = Chance(0.16f);
            p.earrings = Chance(woman ? 0.6f : 0.2f);
            p.choker = Chance(woman ? 0.35f : 0.08f);
            p.bangles = Chance(woman ? 0.35f : 0.1f) ? 1 + Pick(4) : 0;
        }

        // ---------- Name ----------

        static readonly string[] First =
        {
            "Gutter", "Big", "Little", "Mad", "Reverend", "Auntie", "Doctor", "Sister", "Uncle", "Wet", "Loud", "Sad", "Iron", "Night-Shift", "Cousin", "Baron", "Captain", "Old", "Two-Beer", "Quiet",
        };
        static readonly string[] Last =
        {
            "Dave", "Morag", "Kevin", "Lilith", "Gary", "Brenda", "Thor", "Agnes", "Steve", "Ruth", "Balthazar", "Denise", "Nigel", "Hilda", "Todd", "Esmeralda", "Pete", "Gudrun", "Linda", "Mordecai", "Barb", "Ozwald",
        };

        public string RollName() => First[Pick(First.Length)] + " " + Last[Pick(Last.Length)];

        // ---------- Dice ----------

        bool Chance(float share) => dice.NextDouble() < share;
        int Pick(int count) => dice.Next(count);
        float Between(float low, float high) => Mathf.Lerp(low, high, (float)dice.NextDouble());
        // Mostly the middle, sometimes the ends.
        float Bell(float low, float high) => Mathf.Lerp(low, high, (float)(dice.NextDouble() + dice.NextDouble()) * 0.5f);

        static int Find(PersonParts.Choice[] choices, string name) => Mathf.Max(0, Array.FindIndex(choices, choice => choice.name == name));
    }
}
