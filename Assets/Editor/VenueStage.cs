using Shredmancer.Characters;
using Shredmancer.Windmill;
using UnityEngine;
using UnityEngine.Rendering;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // The stage of The Lion's Den: boards, drum riser, amps, speakers, trusses, lights and smoke.
    // The lights and smoke run on the same StageShow as the windmill duel, with three sides instead of two.
    public static class VenueStage
    {
        public const float RiserHeight = 0.55f;
        public static readonly Vector3 Riser = new Vector3(0f, VenueSetup.StageHeight, -5.05f); // the middle of the drum riser's floor space
        // On the boards, one in front of each side of the band.
        public static readonly Vector3[] SetLists =
        {
            new Vector3(0.75f, VenueSetup.StageHeight, -1.0f), new Vector3(-1.9f, VenueSetup.StageHeight, -1.35f), new Vector3(2.5f, VenueSetup.StageHeight, -1.5f),
        };
        public static readonly Vector3 LadderFoot = new Vector3(-5.05f, 0f, -1.75f);

        const float Side = VenueSetup.StageSide, Front = VenueSetup.StageFront, Back = VenueSetup.Back, Deck = VenueSetup.StageHeight;
        const float TrussHeight = 4.1f, FrontTruss = 0.1f, BackTruss = -6.05f;

        static Material black, steel, iron, bone;
        static float ceiling; // what the trusses hang from

        public static StageShow Build(Transform venue, float ceilingHeight = VenueSetup.Height)
        {
            ceiling = ceilingHeight;
            black = Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f);
            steel = Plain("Steel", new Color(0.55f, 0.55f, 0.57f), 0.6f, 0.7f);
            iron = Surface("Stage Iron", "Enamel", new Color(0.16f, 0.15f, 0.17f), 0.4f, 0.3f);
            bone = Surface("Bone", "Enamel", new Color(0.86f, 0.78f, 0.6f), 0.25f);

            Transform stage = Group("Stage", venue, Vector3.zero);
            BuildDeck(stage);
            BuildHorns(stage);
            BuildFootlights(stage);
            BuildBackLine(stage);
            BuildMonitors(stage);
            BuildSpeakers(stage);
            BuildBackdrop(stage);
            BuildTruss(stage, "Front truss", FrontTruss, 1);
            BuildTruss(stage, "Back truss", BackTruss, -1);
            BuildLadder(stage);
            BuildPigeon(Group("Truss pigeon", stage, new Vector3(-3.55f, TrussHeight + 0.24f, FrontTruss), 28f));
            return BuildShow(stage);
        }

        static void BuildDeck(Transform stage)
        {
            Material boards = Painted("Deck", Color.white, 0.32f), dark = Surface("Dark Wood", "WoodDark", Color.white, 0.3f);
            float depth = Front - Back, middle = (Front + Back) / 2f;
            Put("Boards", stage, Sheet(Side * 2f, depth, 0f, new Rect(0f, 0f, Side * 2f / 2.44f, depth / 2.44f)), boards, new Vector3(0f, Deck, middle), new Vector3(90f, 0f, 0f));
            Block("Stage block", stage, new Vector3(0f, Deck / 2f, middle), new Vector3(Side * 2f, Deck, depth));
            Hang("StageFront", stage, Side * 2f, Deck - 0.05f, new Vector3(0f, (Deck - 0.05f) / 2f, Front), 180f, 0f, 0f);
            Put("Front edge", stage, Box(new Vector3(Side * 2f + 0.06f, 0.07f, 0.09f), 0.006f, 420, 0.8f), dark, new Vector3(0f, Deck - 0.06f, Front));
            for (int side = -1; side <= 1; side += 2)
                Put("Side boards", stage, Box(new Vector3(depth, Deck - 0.01f, 0.05f), 0.006f, 422 + side, 0.8f), dark, new Vector3(side * Side, 0f, middle), new Vector3(0f, 90f, 0f));

            // Five steps up from the left aisle.
            Transform steps = Group("Steps", stage, new Vector3(Side, 0f, -2.6f));
            for (int i = 0; i < 5; i++)
                Put("Step", steps, Box(new Vector3(0.27f, 0.16f * (5 - i), 1.1f), 0.006f, 425 + i, 0.8f), dark, new Vector3(0.14f + i * 0.26f, 0f, 0f), default, true);

            Transform riser = Group("Drum riser", stage, Riser);
            Put("Riser", riser, Box(new Vector3(2.8f, RiserHeight, 2.2f), 0f, 430, 1.1f), dark, Vector3.zero, default, true);
            Put("Rug", riser, Box(new Vector3(2.5f, 0.012f, 1.95f), 0.002f, 431, 0.8f), Surface("Stage Rug", "Flannel", new Color(0.75f, 0.35f, 0.32f), 0.05f), new Vector3(0f, RiserHeight, 0f), new Vector3(0f, 2f, 0f));

            float[] turns = { 172f, 196f, 165f };
            for (int i = 0; i < SetLists.Length; i++)
                Lay("SetList", stage, 0.24f, 0.32f, SetLists[i] + Vector3.up * 0.008f, turns[i]);

            // Nobody has coiled these either.
            for (int i = 0; i < 6; i++)
            {
                float x = -3.6f + i * 1.44f, bend = Random(43, i) - 0.5f;
                Put("Cable", stage, Cable(new[]
                {
                    new Vector3(x * 0.95f, Deck + 0.01f, -5.6f), new Vector3(x + bend, Deck + 0.01f, -4.2f + bend), new Vector3(x * 0.8f - bend, Deck + 0.01f, -3.3f),
                    new Vector3(x * 0.8f + bend * 1.4f, Deck + 0.01f, -2.4f), new Vector3(x * 0.9f, Deck + 0.01f, -1.2f),
                }, 0.009f), black, Vector3.zero);
            }
        }

        // An altar has a horn on each of its four corners. So does this.
        static void BuildHorns(Transform stage)
        {
            Mesh horn = OutfitMeshes.Horn();
            for (int side = -1; side <= 1; side += 2)
            for (int end = -1; end <= 1; end += 2)
            {
                Transform corner = Group("Corner horn", stage, new Vector3(side * (Side - 0.16f), Deck, end > 0 ? Front - 0.16f : Back + 0.3f));
                float post = end > 0 ? 0.16f : 1.7f;
                Put("Post", corner, Box(new Vector3(0.2f, post, 0.2f), 0.008f, 440 + side + end, 0.5f), iron, Vector3.zero, default, true);
                Transform part = Put("Horn", corner, horn, bone, new Vector3(0f, post - 0.03f, 0f), new Vector3(0f, side > 0 ? 0f : 180f, 0f));
                part.localScale = Vector3.one * 0.72f;
                Put("Band", corner, Turned(new[] { new Vector2(0.13f, 0f), new Vector2(0.135f, 0.05f), new Vector2(0.1f, 0.05f) }, 14, 0.02f, 3), steel, new Vector3(0f, post - 0.01f, 0f));
            }
        }

        // Seven lamps along the edge, the middle one tallest.
        static void BuildFootlights(Transform stage)
        {
            Material flame = Glowing("Footlight Glow", null, new Color(1f, 0.72f, 0.30f)), brass = Plain("Brass", new Color(0.7f, 0.52f, 0.22f), 0.6f, 0.7f);
            for (int i = -3; i <= 3; i++)
            {
                float tall = 0.05f + 0.025f * (3 - Mathf.Abs(i));
                Transform lamp = Group("Footlight", stage, new Vector3(i * 0.62f, Deck, Front - 0.1f));
                Put("Foot", lamp, Turned(new[] { new Vector2(0.06f, 0f), new Vector2(0.022f, 0.02f), new Vector2(0.018f, tall), new Vector2(0.05f, tall + 0.03f), new Vector2(0.04f, tall + 0.03f), new Vector2(0f, tall + 0.02f) }, 12, 0.03f, 450 + i), brass, Vector3.zero);
                NoShadow(Put("Glow", lamp, Turned(new[] { new Vector2(0f, 0f), new Vector2(0.026f, 0.02f), new Vector2(0.02f, 0.05f), new Vector2(0f, 0.09f) }, 10, 0.05f, 460 + i), flame, new Vector3(0f, tall + 0.02f, 0f)));
            }
            Flicker(Lamp("Footlight light", stage, new Vector3(0f, Deck + 0.35f, Front + 0.12f), new Color(1f, 0.58f, 0.24f), 0.9f, 4f), null, 0.25f, 4f);
        }

        static void BuildBackLine(Transform stage)
        {
            const float z = Back + 0.62f;
            Stack(stage, new Vector3(2.05f, Deck, z), 4f, 470);
            Stack(stage, new Vector3(2.92f, Deck, z), 7f, 474);
            Stack(stage, new Vector3(-2.05f, Deck, z), -4f, 478);
            Stack(stage, new Vector3(-2.92f, Deck, z), -7f, 482);

            // The rig that does the actual work: the starter amp, on a beer crate, with everything on 10.
            Transform main = Group("Main rig", stage, new Vector3(-1.98f, Deck, -4.5f), -10f);
            Put("Crate", main, Box(new Vector3(0.52f, 0.36f, 0.36f), 0.008f, 486, 0.6f), Surface("Stage Crate", "Enamel", new Color(0.55f, 0.12f, 0.08f), 0.4f), Vector3.zero, default, true);
            Transform amp = GearFactory.StarterAmp().transform;
            amp.SetParent(main, false);
            amp.localPosition = new Vector3(0f, 0.36f, 0f);
            Hang("Tape_MainRig", main, 0.3f, 0.058f, new Vector3(0f, 0.2f, 0.192f), 180f, 3f, 0f);
            Bar("Mic boom", main, black, new Vector3(-0.42f, 0f, 0.5f), new Vector3(-0.40f, 0.62f, 0.5f), 0.01f);
            Bar("Mic boom", main, black, new Vector3(-0.40f, 0.62f, 0.5f), new Vector3(-0.08f, 0.56f, 0.24f), 0.01f);
            Put("Mic", main, Cushion(new Vector3(0.05f, 0.05f, 0.09f), 1.5f, 0f, 1, 1f), steel, new Vector3(-0.08f, 0.535f, 0.21f));
        }

        // Two cabinets and a head. Doc has been here.
        static void Stack(Transform stage, Vector3 position, float turn, int seed)
        {
            Transform stack = Group("Amp stack", stage, position, turn);
            Material cloth = Print("Cab4x12", 0.05f), tolex = Surface("Stack Tolex", "Cloth", new Color(0.13f, 0.12f, 0.13f), 0.35f);
            for (int i = 0; i < 2; i++)
            {
                Transform cab = Group("Cabinet", stack, new Vector3((Random(seed, i) - 0.5f) * 0.03f, i * 0.76f, 0f), (Random(seed, i + 4) - 0.5f) * 4f);
                Put("Box", cab, Box(new Vector3(0.76f, 0.75f, 0.36f), 0.007f, seed + i, 0.6f), tolex, Vector3.zero, default, true);
                Put("Grille", cab, Sheet(0.68f, 0.67f, 0f, Whole), cloth, new Vector3(0f, 0.375f, 0.19f), new Vector3(0f, 180f, 0f));
            }
            Transform head = Group("Head", stack, new Vector3(0f, 1.52f, 0f), (Random(seed, 9) - 0.5f) * 6f);
            Put("Box", head, Box(new Vector3(0.72f, 0.27f, 0.27f), 0.006f, seed + 2, 0.6f), tolex, Vector3.zero);
            Put("Panel", head, Box(new Vector3(0.62f, 0.075f, 0.01f), 0.002f, seed + 3, 0.5f), Plain("Brass", new Color(0.7f, 0.52f, 0.22f), 0.6f, 0.7f), new Vector3(0f, 0.045f, 0.137f));
            for (int k = 0; k < 7; k++) // on 10, all of them
                Put("Knob", head, Turned(new[] { new Vector2(0.017f, 0f), new Vector2(0.014f, 0.022f), new Vector2(0f, 0.022f) }, 9, 0f, 1), black, new Vector3(-0.24f + k * 0.075f, 0.084f, 0.143f), new Vector3(90f, 0f, 0f));
            NoShadow(Put("Power light", head, Cushion(Vector3.one * 0.022f, 1f, 0f, 1, 1f), Glowing("Amp Jewel", null, new Color(1f, 0.10f, 0.06f)), new Vector3(0.285f, 0.07f, 0.148f)));
            Hang("Tag_Doc", head, 0.09f, 0.14f, new Vector3(0.24f - 0.5f * Random(seed, 12), 0.185f, 0.143f), 180f, 9f - 18f * Random(seed, 13), 0.012f);
        }

        static void BuildMonitors(Transform stage)
        {
            Material box = Surface("Monitor Box", "Cloth", new Color(0.09f, 0.09f, 0.1f), 0.3f);
            float[] places = { -3.1f, -1.35f, 1.5f, 3.1f };
            for (int i = 0; i < places.Length; i++)
            {
                // A wedge: a box tipped back towards the band.
                Transform wedge = Group("Monitor", stage, new Vector3(places[i], Deck, Front - 0.42f), 180f - places[i] * 5f);
                Transform tipped = Group("Tipped", wedge, new Vector3(0f, 0.05f, 0f));
                tipped.localRotation = Quaternion.Euler(-38f, 0f, 0f);
                Put("Box", tipped, Box(new Vector3(0.56f, 0.34f, 0.24f), 0.006f, 490 + i, 0.6f), box, new Vector3(0f, -0.02f, 0f));
                Put("Grille", tipped, Sheet(0.50f, 0.29f, 0f, new Rect(0f, 0.2f, 1f, 0.4f)), Print("PaBox", 0.3f), new Vector3(0f, 0.15f, 0.128f), new Vector3(0f, 180f, 0f));
                Put("Base", wedge, Box(new Vector3(0.55f, 0.1f, 0.3f), 0.006f, 495 + i, 0.6f), box, new Vector3(0f, 0f, 0.0f));
                Block("Monitor block", wedge, new Vector3(0f, 0.17f, 0f), new Vector3(0.56f, 0.34f, 0.36f));
                if (i == 2) Hang("Tape_Dead", tipped, 0.24f, 0.056f, new Vector3(0.02f, 0.16f, 0.134f), 180f, -6f, 0f);
            }
        }

        static void BuildSpeakers(Transform stage)
        {
            Material box = Surface("Speaker Box", "Cloth", new Color(0.08f, 0.08f, 0.09f), 0.3f);
            for (int side = -1; side <= 1; side += 2)
            {
                Transform tower = Group("Speakers", stage, new Vector3(side * 4.95f, 0f, Front + 0.3f), -side * 9f);
                for (int i = 0; i < 3; i++)
                {
                    float tall = i < 2 ? 0.72f : 1.05f, low = i * 0.73f;
                    Transform part = Group("Speaker", tower, new Vector3(0f, low, 0f), (Random(50, i + side) - 0.5f) * 3f);
                    Put("Box", part, Box(new Vector3(0.78f, tall, 0.62f), 0.007f, 500 + i + side, 0.7f), box, Vector3.zero, default, true);
                    Put("Grille", part, Sheet(0.7f, tall - 0.08f, 0f, i < 2 ? new Rect(0f, 0f, 1f, 0.68f) : Whole), Print("PaBox", 0.3f), new Vector3(0f, tall / 2f, 0.322f), new Vector3(0f, 180f, 0f));
                }
            }
        }

        static void BuildBackdrop(Transform stage)
        {
            Transform wall = Group("Backdrop", stage, Vector3.zero);
            Transform sheet = Put("Bed sheet", wall, Sheet(3.6f, 2.1f, 0.16f, Whole), Painted("Backdrop", Color.white, 0.05f), new Vector3(0f, 3.02f, Back + 0.12f), new Vector3(0f, 180f, -1.4f));
            sheet.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            for (int side = -1; side <= 1; side += 2)
                Bar("Rope", wall, Surface("Rope", "Cloth", new Color(0.6f, 0.5f, 0.35f), 0.05f), new Vector3(side * 1.78f, 4.04f + side * 0.04f, Back + 0.1f), new Vector3(side * 2.3f, ceiling, Back + 0.1f), 0.01f);
            Material velvet = Painted("Velvet", new Color(0.38f, 0.035f, 0.055f), 0.25f);
            Curtain("Curtain", wall, velvet, new Vector3(3.25f, 4.45f, Back + 0.16f), 2.2f, 3.6f, 510);
            Curtain("Curtain", wall, velvet, new Vector3(-3.25f, 4.45f, Back + 0.16f), 2.2f, 3.6f, 530);
        }

        // facing: which way its lamps look, 1 = towards the band from the front, -1 = from behind.
        static void BuildTruss(Transform stage, string name, float z, int facing)
        {
            Transform truss = Group(name, stage, new Vector3(0f, TrussHeight, z));
            const float half = 5.3f, gap = 0.15f;
            var corners = new[] { new Vector3(0f, gap, 0f), new Vector3(0f, -gap * 0.6f, gap), new Vector3(0f, -gap * 0.6f, -gap) };
            foreach (Vector3 corner in corners) Bar("Tube", truss, steel, corner - Vector3.right * half, corner + Vector3.right * half, 0.022f);
            const int bays = 26;
            var lacing = new Vector3[bays + 1];
            for (int c = 0; c < 3; c++)
            {
                for (int i = 0; i <= bays; i++) lacing[i] = corners[(c + i % 2) % 3] + Vector3.right * (-half + i * 2f * half / bays);
                Put("Lacing", truss, Cable(lacing, 0.009f), steel, Vector3.zero);
            }
            for (int side = -1; side <= 1; side++)
                Bar("Chain", truss, iron, new Vector3(side * 4.6f, gap, 0f), new Vector3(side * 4.6f, ceiling - TrussHeight, 0f), 0.014f);

            Color[] gels = { new Color(1f, 0.25f, 0.1f), new Color(0.25f, 0.4f, 1f), new Color(1f, 0.7f, 0.25f), new Color(0.6f, 0.2f, 1f) };
            for (int i = 0; i < 7; i++)
            {
                Transform can = Group("Stage lamp", truss, new Vector3(-3.9f + i * 1.3f, -0.32f, 0f));
                // The open end is +Y in the mesh. Tip it down towards the band.
                can.localRotation = Quaternion.LookRotation(new Vector3((3 - i) * 0.13f, -1f, -facing * 1.05f)) * Quaternion.Euler(90f, 0f, 0f);
                Put("Can", can, Turned(new[] { new Vector2(0f, -0.15f), new Vector2(0.06f, -0.15f), new Vector2(0.085f, -0.08f), new Vector2(0.095f, 0.15f), new Vector2(0.085f, 0.15f), new Vector2(0.08f, 0.08f) }, 14, 0.02f, 540 + i), black, Vector3.zero);
                NoShadow(Put("Lens", can, Turned(new[] { new Vector2(0.082f, 0f), new Vector2(0f, 0.012f) }, 14, 0f, 1), Glowing("Lamp Gel " + i % 4, null, gels[i % 4]), new Vector3(0f, 0.08f, 0f)));
                Bar("Hook", truss, black, new Vector3(-3.9f + i * 1.3f, -0.08f, 0f), new Vector3(-3.9f + i * 1.3f, -0.26f, 0f), 0.012f);
            }
        }

        // Twelve rungs, up to where the pigeon lives.
        static void BuildLadder(Transform stage)
        {
            Vector3 foot = LadderFoot, top = new Vector3(-5.05f, TrussHeight + 0.35f, FrontTruss - 0.2f), wide = Vector3.right * 0.21f;
            Material wood = Surface("Pale Wood", "WoodPale", Color.white, 0.15f);
            Bar("Ladder rail", stage, wood, foot - wide, top - wide, 0.028f);
            Bar("Ladder rail", stage, wood, foot + wide, top + wide, 0.028f);
            for (int i = 1; i <= 12; i++)
            {
                Vector3 middle = Vector3.Lerp(foot, top, i / 13f);
                Bar("Rung", stage, wood, middle - wide, middle + wide, 0.019f);
            }
            Block("Ladder block", stage, new Vector3(-5.05f, 1f, -1.4f), new Vector3(0.5f, 2f, 0.7f));
            Hang("Sign_Ladder", stage, 0.36f, 0.26f, Vector3.Lerp(foot, top, 0.40f) + new Vector3(0f, 0f, 0.07f), 180f, -4f);
        }

        static void BuildPigeon(Transform pigeon)
        {
            Material feathers = Surface("Pigeon", "Cloth", new Color(0.42f, 0.44f, 0.52f), 0.2f);
            Material straw = Surface("Nest", "WoodPale", new Color(0.7f, 0.6f, 0.4f), 0.05f);
            for (int i = 0; i < 14; i++)
            {
                float angle = i * 1.37f;
                var out_ = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var along = new Vector3(-out_.z, 0.25f * (Random(60, i) - 0.3f), out_.x);
                Bar("Straw", pigeon, straw, out_ * 0.13f - along * 0.13f + Vector3.up * (0.004f * i), out_ * 0.13f + along * 0.13f + Vector3.up * (0.004f * i), 0.006f);
            }
            Put("Body", pigeon, Cushion(new Vector3(0.13f, 0.13f, 0.22f), 1.1f, 0.03f, 41, 0.3f), feathers, new Vector3(0f, 0.03f, 0f), new Vector3(-14f, 0f, 0f));
            Put("Neck", pigeon, Cushion(new Vector3(0.075f, 0.13f, 0.075f), 1.1f, 0f, 42, 0.3f), Plain("Pigeon Neck", new Color(0.16f, 0.34f, 0.28f), 0.7f, 0.3f), new Vector3(0f, 0.09f, 0.075f));
            Put("Head", pigeon, Cushion(new Vector3(0.068f, 0.066f, 0.078f), 1f, 0f, 43, 0.3f), feathers, new Vector3(0f, 0.195f, 0.085f));
            Put("Beak", pigeon, Turned(new[] { new Vector2(0.009f, 0f), new Vector2(0f, 0.035f) }, 6, 0f, 1), black, new Vector3(0f, 0.222f, 0.12f), new Vector3(100f, 0f, 0f));
            foreach (float side in new[] { -1f, 1f })
                Put("Eye", pigeon, Cushion(Vector3.one * 0.014f, 1f, 0f, 1, 1f), Glowing("Pigeon Eye", null, new Color(1f, 0.35f, 0.05f)), new Vector3(side * 0.03f, 0.225f, 0.10f));
        }

        // ---- the light show

        static StageShow BuildShow(Transform stage)
        {
            var show = stage.gameObject.AddComponent<StageShow>();
            var band = new Vector3(0f, Deck + 1f, -3f);
            show.keyLight = Spotlight("Key light", stage, new Vector3(0f, 4.3f, 3.2f), band, new Color(1f, 0.93f, 0.82f), 4.4f, 16f, 72f, true);
            show.leftLight = Spotlight("Left light", stage, new Vector3(4.9f, 3.9f, -0.2f), new Vector3(-0.8f, Deck + 0.6f, -4f), LightLooks.All[0].left, 3.3f, 15f, 78f);
            show.rightLight = Spotlight("Right light", stage, new Vector3(-4.9f, 3.9f, -0.2f), new Vector3(0.8f, Deck + 0.6f, -4f), LightLooks.All[0].right, 3.3f, 15f, 78f);
            show.beamLength = 7.5f;
            show.washIntensity = 6f;

            Material smoke = CharacterFactory.Glow("Smoke", "Assets/Stage/SmokePuff.png", false);
            Material beam = CharacterFactory.Glow("Light Beam", "Assets/Stage/LightBeam.png", true);
            show.sides = new StageShow.Side[3];
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 2.7f;
                var side = show.sides[i] = new StageShow.Side { smoke = new ParticleSystem[2], beams = new LineRenderer[5] };
                for (int m = 0; m < 2; m++)
                {
                    // Behind the drums, and at both sides of the riser and the stage.
                    Vector3 place = i == 1 ? new Vector3(m == 0 ? -1.1f : 1.1f, Deck + RiserHeight, Riser.z - 0.95f)
                                           : new Vector3((i - 1) * (m == 0 ? 2.5f : 4.1f), Deck, m == 0 ? -5.35f : -4.2f);
                    Put("Smoke machine", stage, Box(new Vector3(0.24f, 0.16f, 0.24f), 0.005f, 560 + i * 2 + m, 0.5f), iron, place);
                    side.smoke[m] = WindmillSceneSetup.BuildSmoke(stage, place + Vector3.up * 0.18f, smoke);
                }
                for (int b = 0; b < 5; b++) side.beams[b] = Beam(stage, new Vector3(x + (b - 2) * 0.55f, TrussHeight - 0.3f, BackTruss + 0.1f), beam);
                side.wash = Spotlight("Wash light", stage, new Vector3(x, TrussHeight - 0.2f, BackTruss + 0.2f), new Vector3(x * 0.9f, Deck, -2.4f), Color.white, 0f, 11f, 62f);
            }
            return show;
        }

        static LineRenderer Beam(Transform stage, Vector3 position, Material material)
        {
            var beam = new GameObject("Light beam").AddComponent<LineRenderer>();
            beam.transform.SetParent(stage, false);
            beam.transform.localPosition = position;
            beam.sharedMaterial = material;
            beam.positionCount = 24; // plenty of points keep the widening beam smooth
            for (int i = 0; i < beam.positionCount; i++) beam.SetPosition(i, position);
            beam.startWidth = 0.08f;
            beam.endWidth = 0.95f;
            beam.shadowCastingMode = ShadowCastingMode.Off;
            beam.receiveShadows = false;
            beam.enabled = false; // StageShow switches it on
            return beam;
        }
    }
}
