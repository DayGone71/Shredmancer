using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Shredmancer.Characters
{
    // The list of everything on the creator's screen. To add a control, add a line here;
    // the screen builds itself from this.
    public static class CreatorControls
    {
        public abstract class Control
        {
            public string label;
        }

        public class SliderControl : Control
        {
            public float low, high;
            public Func<PersonRecipe, float> get;
            public Action<PersonRecipe, float> set;
        }

        // One of a list, picked with arrows.
        public class PickControl : Control
        {
            public string[] names;
            public Func<PersonRecipe, int> get;
            public Action<PersonRecipe, int> set;
        }

        // One of a row of colours.
        public class ColourControl : Control
        {
            public Color[] colours;
            public Func<PersonRecipe, Color> get;
            public Action<PersonRecipe, Color> set;
        }

        public static readonly string[] Tabs = { "1 Body", "2 Face", "3 Hair", "4 Clothes" };
        public const int BodyStep = 0, FaceStep = 1, HairStep = 2, ClothesStep = 3;

        public static List<Control> Body() => new List<Control>
        {
            Slide("Height", 0.7f, 1.35f, p => p.height, (p, v) => p.height = v),
            Slide("Head", 0.75f, 1.4f, p => p.head, (p, v) => p.head = v),
            Slide("Neck", 0.6f, 1.6f, p => p.neck, (p, v) => p.neck = v),
            Slide("Torso", 0.75f, 1.6f, p => p.torso, (p, v) => p.torso = v),
            Slide("Shoulders", 0.7f, 1.7f, p => p.shoulders, (p, v) => p.shoulders = v),
            Slide("Waist", 0.55f, 1f, p => p.waist, (p, v) => p.waist = v),
            Slide("Hips", 0.8f, 1.6f, p => p.hips, (p, v) => p.hips = v),
            Slide("Arms", 0.6f, 2f, p => p.arms, (p, v) => p.arms = v),
            Slide("Legs", 0.6f, 1.7f, p => p.legs, (p, v) => p.legs = v),
            Slide("Leg length", 0.8f, 1.35f, p => p.legLength, (p, v) => p.legLength = v),
            Slide("Belly", 0f, 1f, p => p.belly, (p, v) => p.belly = v),
            Slide("Abs", 0f, 1f, p => p.abs, (p, v) => p.abs = v),
            Slide("Chest", 0f, 1f, p => p.chest, (p, v) => p.chest = v),
            Slide("Bust", 0f, 1f, p => p.bust, (p, v) => p.bust = v),
            Slide("Glutes", 0f, 1f, p => p.glutes, (p, v) => p.glutes = v),
        };

        public static List<Control> Face(PersonParts parts) => new List<Control>
        {
            Colour("Skin", PersonColours.Skin, p => p.skin, (p, v) => p.skin = v),
            Colour("Eye colour", PersonColours.Eyes, p => p.eyeColour, (p, v) => p.eyeColour = v),
            Pick("Eyes", Names(parts.eyes), p => p.eyes, (p, v) => p.eyes = v),
            Pick("Brows", Names(parts.brows), p => p.brows, (p, v) => p.brows = v),
            Pick("Nose", Names(parts.noses), p => p.nose, (p, v) => p.nose = v),
            Pick("Mouth", parts.mouthNames, p => p.mouth, (p, v) => p.mouth = v),
            Pick("Paint", OrNone(parts.paints), p => p.paint + 1, (p, v) => p.paint = v - 1),
        };

        // How long the hair is isn't here: that's what the barber's tools on this step are for.
        // Thickness belongs to the zone you're working on, and so does the type: with Beard chosen, it's the beard's.
        public static List<Control> Hair(Func<HairRegion> region) => new List<Control>
        {
            Pick("Hair line", HairLines.Names, p => p.hair.line, (p, v) => { p.hair.line = v; p.hair.back = !p.hair.forward && HairLines.CombedBack(v); }),
            Pick("Beard line", HairLines.BeardNames, p => p.hair.beardLine, (p, v) => p.hair.beardLine = v),
            Pick("Hair type", HairType.All.Select(type => type.name).ToArray(), p => region() == HairRegion.Beard ? p.hair.beardType : p.hair.type, (p, v) => p.hair.ChangeType(region(), v)),
            Pick("In front", new[] { "Parted", "Over the face", "Combed back" }, p => p.hair.forward ? 1 : p.hair.back ? 2 : 0,
                (p, v) => { p.hair.forward = v == 1; p.hair.back = v == 2; }),
            Slide("Thickness", 0f, 1f, p => p.hair.GetDensity(region()), (p, v) => p.hair.SetDensity(region(), v)),
            Slide("Beard", 0f, 1f, p => p.hair.GetDensity(HairRegion.Beard), (p, v) => p.hair.SetDensity(HairRegion.Beard, v)),
            Colour("Colour", PersonColours.Hair, p => p.hair.roots, (p, v) => p.hair.roots = v),
            Colour("Tips", PersonColours.Hair, p => p.hair.tips, (p, v) => p.hair.tips = v),
        };

        public static List<Control> Clothes(PersonParts parts) => new List<Control>
        {
            Pick("Top", new[] { "T-shirt", "Long sleeves", "Sleeveless", "Crop top", "No shirt" }, p => (int)p.WornCut, (p, v) => p.cut = (PersonRecipe.Cut)v),
            Pick("Print", Names(parts.shirts), p => p.shirt, (p, v) => p.shirt = v),
            Pick("Jacket", OrNone(parts.jackets), p => p.jacket + 1, (p, v) => p.jacket = v - 1),
            Pick("Bottoms", new[] { "Trousers", "Shorts", "Skirt" }, p => (int)p.legwear, (p, v) => p.legwear = (PersonRecipe.Legwear)v),
            Pick("Fabric", Names(parts.trousers), p => p.trousers, (p, v) => p.trousers = v),
            Pick("Shoes", new[] { "Black boots", "Brown boots", "White trainers", "Red trainers", "Platforms" }, p => (int)p.shoes, (p, v) => p.shoes = (PersonRecipe.Shoes)v),
            YesNo("Bullet belt", p => p.bulletBelt, (p, v) => p.bulletBelt = v),
            YesNo("Spikes", p => p.gauntlets, (p, v) => p.gauntlets = v),
            YesNo("Earrings", p => p.earrings, (p, v) => p.earrings = v),
            YesNo("Choker", p => p.choker, (p, v) => p.choker = v),
            Pick("Bangles", new[] { "None", "1", "2", "3", "4", "5" }, p => p.bangles, (p, v) => p.bangles = v),
        };

        static Control Slide(string label, float low, float high, Func<PersonRecipe, float> get, Action<PersonRecipe, float> set) =>
            new SliderControl { label = label, low = low, high = high, get = get, set = set };

        static Control Pick(string label, string[] names, Func<PersonRecipe, int> get, Action<PersonRecipe, int> set) =>
            new PickControl { label = label, names = names, get = get, set = set };

        static Control YesNo(string label, Func<PersonRecipe, bool> get, Action<PersonRecipe, bool> set) =>
            Pick(label, new[] { "No", "Yes" }, p => get(p) ? 1 : 0, (p, v) => set(p, v == 1));

        static Control Colour(string label, Color[] colours, Func<PersonRecipe, Color> get, Action<PersonRecipe, Color> set) =>
            new ColourControl { label = label, colours = colours, get = get, set = set };

        static string[] Names(PersonParts.Choice[] choices) => choices.Select(choice => choice.name).ToArray();
        static string[] OrNone(PersonParts.Choice[] choices) => new[] { "None" }.Concat(Names(choices)).ToArray();
    }
}
