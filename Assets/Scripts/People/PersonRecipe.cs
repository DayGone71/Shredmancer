using System;
using UnityEngine;

namespace Shredmancer.Characters
{
    // Everything the character creator can change about a person, as plain numbers, so a person can be
    // saved, sent around or rolled at random. PersonBuilder turns it into a body.
    [Serializable]
    public class PersonRecipe
    {
        public string name = "Nobody";

        // Body. 1 = Chad for the first group, 0 = none for the second. The limits are in BodyShape.
        public float height = 1.1f, head = 1f, torso = 1f, shoulders = 1f, waist = 1f, hips = 1f, arms = 1f, legs = 1f, legLength = 1f, neck = 1f;
        public float belly, abs, chest, glutes, bust;

        // Face. The numbers are places in the lists of PersonParts.
        public Color skin = new Color(0.78f, 0.57f, 0.43f);
        public Color eyeColour = new Color(0.35f, 0.22f, 0.12f);
        public int eyes, brows, nose, mouth;
        public int paint = -1; // -1 = none

        public HairStyle hair = new HairStyle();

        // Clothes. -1 = none.
        public int shirt, jacket = -1, trousers;
        public Cut cut = Cut.TShirt;
        public Legwear legwear = Legwear.Trousers;
        public Shoes shoes = Shoes.BlackBoots;
        public bool bulletBelt, gauntlets, earrings, choker;
        public int bangles;

        public enum Cut { TShirt, LongSleeves, Sleeveless, CropTop, Shirtless }
        public enum Legwear { Trousers, Shorts, Skirt }
        public enum Shoes { BlackBoots, BrownBoots, WhiteTrainers, RedTrainers, Platforms }

        // A bust always gets a top.
        public Cut WornCut => cut == Cut.Shirtless && bust > 0f ? Cut.CropTop : cut;

        // Everyone in this game is a grown-up, and has the height to match.
        float WornHeight => bust > 0f ? Mathf.Max(height, 0.92f) : height;

        public BodyShape Shape => new BodyShape(WornHeight, head, torso, shoulders, waist, hips, arms, legs, belly, abs, chest, glutes, bust, legLength, neck);

        public PersonRecipe Copy() => JsonUtility.FromJson<PersonRecipe>(JsonUtility.ToJson(this));

        // The same number always gives the same person.
        public static PersonRecipe Random(int seed) => new PersonDice(seed).Roll();
    }
}
