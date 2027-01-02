using Shredmancer.Gear;
using Shredmancer.Characters;
using Shredmancer.Gig;
using Shredmancer.Room;
using Shredmancer.Story;
using Shredmancer.Tab;
using UnityEngine;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.StorageYard;
using static Shredmancer.EditorTools.StreetSetup;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // Units 7 and 8 of The Ark. There was a wall between them. Sledge has rented both since, and been the whole band in them.
    // Metres from the middle of the front, +Z goes in, X is right as you walk in.
    //
    // Under Spots, for whoever turns up (they look at the middle of the room):
    //   "Unit: Sledge", "Unit: Drums", "Unit: Bass", "Unit: Singer", "Unit: You", "Unit: Couch" (the top of the seat)
    //
    // dDd, 2027-01-02: everything a band needs to practise. A vocal PA with a small mixer, amps for the strings, a drum kit, carpet,
    // maybe some decor. Guitars come and go in cases, so there are no stands.
    // THE DECOR IS CLAUDE'S GUESS. Every prop is a function of its own: to swap one, change its line in Props.
    public static class SledgesUnit
    {
        public const float Wide = 6.4f;
        const float Side = 3.1f, Deep = 6.4f;

        static Material Pale => Surface("Pale Wood", "WoodPale", Color.white, 0.15f);
        static Material Blocks => Surface("Cinder Block", "Concrete", new Color(0.66f, 0.64f, 0.62f), 0.1f);

        public static void Build(Transform unit, Transform spots)
        {
            Material ply = Surface("Unit Plywood", "WoodPale", new Color(0.72f, 0.60f, 0.46f), 0.1f), foam = Surface("Unit Egg Cartons", "EggCarton", new Color(0.62f, 0.58f, 0.60f), 0.05f);
            Hollow(unit, Wide, Deep, 6.65f, ply, foam, ply);
            BuildDoors(Group("Doors", unit, Vector3.zero));
            Props(Group("Things", unit, Vector3.zero), spots);
            Places(unit, spots);
            Practice(unit, spots);
        }

        static void Props(Transform unit, Transform spots)
        {
            Rugs(unit);
            BedSheet(unit);
            Drums(unit);
            Amps(unit);
            GuitarCases(unit);
            SingersPa(unit);
            Microphone(unit);
            Board(unit, spots);
            PunchingBag(unit, spots);
            Tuesday(unit, spots);
            Darts(unit, spots);
            Couch(unit);
            Table(unit);
            Fridge(unit);
            Flannels(unit);
            OldWall(unit, spots);
            BorrowedPower(unit, spots);
            FairyLights(unit);
            Lamp("Unit light", unit, new Vector3(0.1f, 2.15f, 2.9f), new Color(1f, 0.72f, 0.42f), 2.4f, 10f);
            Lamp("Unit light outside", unit, new Vector3(0f, 1.7f, -1.3f), new Color(1f, 0.62f, 0.34f), 1.7f, 8f); // so you see from the street that somebody's in
        }

        // Tape on the carpet, where he thinks everybody goes. The markers are for the game.
        static void Places(Transform unit, Transform spots)
        {
            Place("Unit: Sledge", 17, -1.75f, 4.1f);
            Place("Unit: Drums", 0, 0f, KitZ + 0.68f); // the stool. No tape needed: the kit is there
            Place("Unit: Bass", 19, 1.75f, 4.4f);
            Place("Unit: Singer", 20, 0.35f, 2.75f);
            Place("Unit: You", 21, -1.25f, 2.1f);
            Group("Unit: Couch", spots, unit.TransformPoint(new Vector3(2.5f, 0.5f, 2.35f)), unit.eulerAngles.y - 90f);

            void Place(string name, int tape, float x, float z)
            {
                if (tape > 0) Tape(unit, tape, new Vector3(x, 0.022f, z), 0.62f, new Vector3(90f, 8f * (Random(4200, tape) - 0.5f), 0f));
                float turn = Mathf.Atan2(0f - x, 3.6f - z) * Mathf.Rad2Deg;
                Group(name, spots, unit.TransformPoint(new Vector3(x, 0.02f, z)), unit.eulerAngles.y + turn);
            }
        }

        // Playing together (see Gig/BandPractice). The guitars are in their cases until then, so you don't see these.
        static void Practice(Transform unit, Transform spots)
        {
            var practice = Group("Band practice", unit, Vector3.zero).gameObject.AddComponent<BandPractice>();
            practice.you = spots.Find("Unit: You");
            practice.yourGuitar = InItsCase(GuitarPresets.All[0]);
            var mic = unit.GetComponentInChildren<Singer>();
            practice.places = new[]
            {
                new BandPractice.Place { instrument = Instruments.Guitar, spot = spots.Find("Unit: Sledge"), guitar = InItsCase(GuitarPresets.All[1]) },
                new BandPractice.Place { instrument = Instruments.Bass, spot = spots.Find("Unit: Bass"), guitar = InItsCase(GuitarPresets.Bass) },
                new BandPractice.Place { instrument = Instruments.Drums, spot = spots.Find("Unit: Drums"), kit = unit.GetComponentInChildren<Drummer>() },
                new BandPractice.Place { instrument = Bandmate.Vocals, spot = spots.Find("Unit: Singer"), mic = mic, stand = mic.transform.Find("Broom stand") },
            };
            practice.strap = Plain("Guitar Strap", new Color(0.16f, 0.13f, 0.12f), 0.3f);
            practice.pick = Plain("Guitar Pick", new Color(0.95f, 0.75f, 0.2f), 0.6f);

            // Your amp, under the whiteboard.
            VenueSetup.Spot<PracticeSpot>(spots, "Your amp", unit.TransformPoint(new Vector3(-2.7f, 0.45f, 2.45f)), Turn(unit, new Vector3(0.8f, 0.9f, 1f))).practice = practice;

            practice.metronome = Metronome(unit, spots);

            GuitarModel InItsCase(GuitarPreset preset)
            {
                GuitarModel guitar = GearFactory.Guitar(preset);
                guitar.transform.SetParent(practice.transform, false);
                guitar.gameObject.SetActive(false);
                return guitar;
            }
        }

        // The box of a spot doesn't turn with the unit, so this does it. Only right for quarter turns.
        static Vector3 Turn(Transform unit, Vector3 size)
        {
            Vector3 turned = unit.rotation * size;
            return new Vector3(Mathf.Abs(turned.x), Mathf.Abs(turned.y), Mathf.Abs(turned.z));
        }

        // The old wooden kind, on top of your amp.
        static MetronomeSpot Metronome(Transform unit, Transform spots)
        {
            Transform box = Group("Metronome", unit, new Vector3(-2.78f, 0.95f, 2.28f), 90f);
            Put("Box", box, Turned(new[] { new Vector2(0f, 0f), new Vector2(0.075f, 0f), new Vector2(0.075f, 0.02f), new Vector2(0.034f, 0.2f), new Vector2(0f, 0.215f) }, 4, 0f, 1), Surface("Metronome Wood", "WoodPale", new Color(0.50f, 0.25f, 0.13f), 0.45f), Vector3.zero, new Vector3(0f, 45f, 0f));
            Transform arm = Group("Arm", box, new Vector3(0f, 0.035f, 0.06f));
            Bar("Rod", arm, Steel, Vector3.zero, Vector3.up * 0.18f, 0.0025f);
            Put("Weight", arm, Box(new Vector3(0.024f, 0.022f, 0.01f), 0f, 1, 0.2f), HouseKit.Brass, new Vector3(0f, 0.11f, 0f));
            foreach (Transform part in arm.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = false; // it swings
            var spot = VenueSetup.Spot<MetronomeSpot>(spots, "Unit metronome", unit.TransformPoint(new Vector3(-2.72f, 1.07f, 2.28f)), Turn(unit, new Vector3(0.55f, 0.3f, 0.3f)));
            spot.arm = arm;
            return spot;
        }

        // ---------- The room ----------

        static void BuildDoors(Transform front)
        {
            foreach (float x in new[] { -Wide / 2f + 0.08f, Wide / 2f - 0.08f }) // the one in the middle went with the wall
                 Put("Post", front, Box(new Vector3(0.16f, 2.5f, 0.2f), 0.005f, 4220, 0.9f), Steel, new Vector3(x, 0f, 0.05f), default, true);
            Put("Header", front, Box(new Vector3(Wide, 0.18f, 0.16f), 0.006f, 4221, 0.9f), Steel, new Vector3(0f, 2.38f, -0.03f));
            RollerDoor(front, "Unit 7 door", -1.52f, 3.03f, 0.05f);
            RollerDoor(front, "Unit 8 door", 1.52f, 3.03f, 0.16f); // this one never goes all the way up
            Number(front, 7, new Vector3(-2.75f, 2.77f, -0.012f));
            Number(front, 8, new Vector3(2.75f, 2.77f, -0.012f));
            Tape(front, 16, new Vector3(0.1f, 2.78f, -0.012f), 0.52f, new Vector3(0f, 0f, 3f));
        }

        // ---------- The things ----------

        static void Rugs(Transform unit)
        {
            Material carpet = Surface("Unit Carpet", "Carpet", new Color(0.62f, 0.34f, 0.34f), 0.03f), other = Surface("Unit Carpet 2", "Carpet", new Color(0.36f, 0.42f, 0.52f), 0.03f);
            Put("Carpet", unit, Box(new Vector3(4.3f, 0.012f, 3.1f), 0.03f, 4230, 1.6f), carpet, new Vector3(-0.55f, 0.002f, 2.9f), new Vector3(0f, 2f, 0f));
            Put("Carpet", unit, Box(new Vector3(4.9f, 0.015f, 2.5f), 0.03f, 4231, 1.6f), other, new Vector3(0.1f, 0.002f, 4.95f), new Vector3(0f, -1.5f, 0f));
        }

        static void BedSheet(Transform unit)
        {
            Sign(unit, 6, new Vector3(0.1f, 1.95f, Deep - 0.06f), 2.3f, 0f, -1.5f, 0.05f);
            foreach (float x in new[] { -1.04f, 1.24f }) Put("Nail", unit, Cushion(Vector3.one * 0.05f, 1f, 0f, 1, 0.3f), Steel, new Vector3(x, 2.6f, Deep - 0.08f));
        }

        const float KitZ = 5.05f; // the middle of the drum kit. The drummer sits behind it and looks at the door

        // Came with the unit, or so he says. Same size as Vargoth's, so a Drummer can sit down at it (see BandFactory).
        static void Drums(Transform unit)
        {
            DrumKitModel kit = GearFactory.PlainDrumKit();
            StoreGoods.Still(kit, unit);
            kit.transform.localPosition = new Vector3(0f, 0.017f, KitZ);
            kit.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            foreach (DrumKitModel.Pedal pedal in kit.pedals) // these move, so they can't be glued to the rest
                foreach (Transform part in pedal.beater.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = false;
            var seat = kit.gameObject.AddComponent<Drummer>(); // for whoever sits down: see Gig/BandPractice
            seat.kit = kit;
            seat.sticks = new[] { GearFactory.DrumStick(kit.transform), GearFactory.DrumStick(kit.transform) };
            foreach (Transform stick in seat.sticks) stick.gameObject.SetActive(false);
            Block("Drum block", unit, new Vector3(0f, 0.55f, KitZ - 0.1f), new Vector3(1.9f, 1.1f, 1.15f));
        }

        // A full stack for Sledge, half of one for the other guitar, and one for the bass.
        static void Amps(Transform unit)
        {
            StoreGoods.Stack(unit, new Vector3(-2.55f, 0.76f, 5.95f), 170f, 4240);
            Transform low = Group("Cabinet", unit, new Vector3(-2.55f, 0f, 5.95f), 172f);
            Put("Box", low, Box(new Vector3(0.76f, 0.75f, 0.36f), 0.006f, 4241, 0.6f), Surface("Stack Tolex", "Cloth", new Color(0.13f, 0.12f, 0.13f), 0.35f), Vector3.zero, default, true);
            Put("Grille", low, Sheet(0.68f, 0.67f, 0f, Whole), VenueKit.Print("Cab4x12", 0.05f), new Vector3(0f, 0.375f, 0.19f), new Vector3(0f, 180f, 0f));
            StoreGoods.Stack(unit, new Vector3(-2.82f, 0f, 2.45f), 90f, 4243); // for whoever "you" is
            StoreGoods.Stack(unit, new Vector3(2.55f, 0f, 5.95f), 190f, 4245);
            StoreGoods.CableCoil(Group("Cable", unit, new Vector3(-1.95f, 0.02f, 4.9f)), 1, true);
            StoreGoods.CableCoil(Group("Cable", unit, new Vector3(2.0f, 0.02f, 5.35f)), 0, true);
        }

        // Against the back wall, out of everybody's way.
        static void GuitarCases(Transform unit)
        {
            Material black = Surface("Guitar Case", "Cloth", new Color(0.10f, 0.10f, 0.11f), 0.35f), brown = Surface("Guitar Case Brown", "Cloth", new Color(0.36f, 0.22f, 0.13f), 0.35f);
            for (int i = 0; i < 2; i++)
            {
                Transform guitarCase = Group("Guitar case", unit, new Vector3(-1.72f + i * 0.44f, 0f, 6.1f - i * 0.03f), i * 7f - 3f);
                guitarCase.localRotation *= Quaternion.Euler(9f, 0f, i * 2f);
                Material skin = i == 0 ? black : brown;
                Put("Body", guitarCase, Cushion(new Vector3(0.40f, 0.52f, 0.13f), 4.5f, 0.01f, 4247, 0.5f), skin, Vector3.zero);
                Put("Neck", guitarCase, Cushion(new Vector3(0.21f, 0.72f, 0.11f), 6f, 0.01f, 4248, 0.5f), skin, new Vector3(0f, 0.38f, 0f));
                foreach (float y in new[] { 0.14f, 0.34f }) Put("Latch", guitarCase, Box(new Vector3(0.03f, 0.05f, 0.02f), 0f, 1, 0.3f), HouseKit.Brass, new Vector3(0.198f, y, 0f));
                Block("Case block", guitarCase, new Vector3(0f, 0.55f, 0f), new Vector3(0.4f, 1.1f, 0.14f));
            }
        }

        // The singer's: two boxes on poles and a mixer small enough to lose.
        static void SingersPa(Transform unit)
        {
            Material box = Surface("Monitor Box", "Cloth", new Color(0.09f, 0.09f, 0.1f), 0.3f);
            foreach (float side in new[] { -1f, 1f })
            {
                Transform pa = Group("Speaker on a pole", unit, new Vector3(side * 2.66f, 0f, 4.75f), side < 0f ? 125f : 235f);
                for (int i = 0; i < 3; i++) Bar("Leg", pa, Black, Quaternion.Euler(0f, 60f + i * 120f, 0f) * new Vector3(0f, 0.01f, 0.3f), new Vector3(0f, 0.5f, 0f), 0.012f);
                Bar("Pole", pa, Black, new Vector3(0f, 0.3f, 0f), new Vector3(0f, 1.35f, 0f), 0.018f);
                Put("Box", pa, Box(new Vector3(0.38f, 0.6f, 0.32f), 0.004f, 4252, 0.5f), box, new Vector3(0f, 1.32f, 0f));
                Put("Grille", pa, Sheet(0.34f, 0.56f, 0f, Whole), VenueKit.Print("PaBox", 0.3f), new Vector3(0f, 1.62f, 0.166f), new Vector3(0f, 180f, 0f));
                Block("Speaker block", pa, new Vector3(0f, 1f, 0f), new Vector3(0.38f, 2f, 0.34f));
            }
            // On a crate, by the couch, so whoever isn't playing can have an opinion.
            Transform mixer = Group("Mixer", unit, new Vector3(2.76f, 0f, 3.78f), -90f);
            Put("Crate", mixer, Box(new Vector3(0.62f, 0.66f, 0.46f), 0.008f, 4253, 0.6f), Pale, Vector3.zero, default, true);
            Transform desk = Group("Desk", mixer, new Vector3(0f, 0.67f, 0f));
            desk.localRotation = Quaternion.Euler(9f, 0f, 0f);
            Put("Case", desk, Box(new Vector3(0.52f, 0.06f, 0.36f), 0.003f, 4254, 0.5f), Black, Vector3.zero);
            Put("Knobs", desk, Sheet(0.5f, 0.34f, 0f, new Rect(0f, 0f, 0.5f, 1f)), VenueKit.Print("MixingDesk", 0.3f), new Vector3(0f, 0.063f, 0f), new Vector3(90f, 180f, 0f));

            // Who's plugged in to what.
            Cord(new Vector3(-0.1f, 0.022f, 2.9f), new Vector3(0.25f, 0.022f, 3.3f), new Vector3(0.9f, 0.022f, 3.75f), new Vector3(1.9f, 0.022f, 3.55f), new Vector3(2.5f, 0.022f, 3.85f));
            Cord(new Vector3(2.6f, 0.022f, 4.05f), new Vector3(2.35f, 0.022f, 4.4f), new Vector3(2.66f, 0.022f, 4.75f));
            Cord(new Vector3(2.5f, 0.022f, 4.02f), new Vector3(1.3f, 0.022f, 4.1f), new Vector3(-0.6f, 0.022f, 4.02f), new Vector3(-2.0f, 0.022f, 4.55f), new Vector3(-2.66f, 0.022f, 4.75f));

            void Cord(params Vector3[] points) => Put("Cord", unit, Cable(points, 0.008f), Black, Vector3.zero);
        }

        // A broom, a bucket of cement, and a good microphone.
        static void Microphone(Transform unit)
        {
            // The singer stands behind it, on their tape, and looks at you and a bit at everybody else. The mic points back at them.
            Transform place = Group("Microphone", unit, new Vector3(-0.14f, 0.02f, 2.75f), -90f);
            Transform stand = Group("Broom stand", place, Vector3.zero, 180f);
            Put("Bucket", stand, Turned(new[] { new Vector2(0f, 0f), new Vector2(0.13f, 0f), new Vector2(0.16f, 0.24f), new Vector2(0.145f, 0.24f), new Vector2(0.14f, 0.2f), new Vector2(0f, 0.2f) }, 18, 0.02f, 4250), Plain("Plastic Cup", new Color(0.70f, 0.10f, 0.09f), 0.5f), Vector3.zero);
            var top = new Vector3(0.04f, 1.5f, 0.03f);
            Bar("Broom", stand, Pale, new Vector3(0f, 0.15f, 0f), top, 0.014f);
            Put("Tape", stand, Cushion(new Vector3(0.05f, 0.09f, 0.05f), 2f, 0.1f, 4251, 0.3f), Steel, top + Vector3.down * 0.07f);
            Bar("Microphone", stand, Black, top, top + new Vector3(0f, 0.05f, 0.13f), 0.016f);
            Put("Head", stand, Cushion(Vector3.one * 0.06f, 1f, 0f, 1, 0.3f), Steel, top + new Vector3(0f, 0.03f, 0.15f));
            Block("Stand block", stand, new Vector3(0f, 0.7f, 0f), new Vector3(0.28f, 1.4f, 0.28f));
            foreach (Transform part in stand.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = false; // it gets longer for a tall singer
            var model = place.gameObject.AddComponent<MicStandModel>();
            model.mouth = new Vector3(-top.x, top.y + 0.03f, -top.z - 0.19f);
            model.grip = new Vector3(-0.03f, 1.3f, -0.022f);
            place.gameObject.AddComponent<Singer>().stand = model;
        }

        static void Board(Transform unit, Transform spots)
        {
            Transform board = Group("Whiteboard", unit, new Vector3(-Side + 0.03f, 1.55f, 2.45f), -90f);
            Put("Frame", board, Box(new Vector3(1.38f, 0.94f, 0.02f), 0.003f, 4260, 0.6f), Steel, new Vector3(0f, -0.47f, 0.005f));
            Sign(board, 7, new Vector3(0f, 0f, -0.018f), 1.32f, 0f, 0f);
            Put("Ledge", board, Box(new Vector3(0.9f, 0.02f, 0.07f), 0.002f, 4261, 0.6f), Steel, new Vector3(0f, -0.48f, -0.04f));
            Read(spots, board, new Vector3(0f, 0f, -0.1f), new Vector3(1.4f, 1.2f, 0.8f), "read the board", "Number 6 has been underlined so hard it went through.");
        }

        static void PunchingBag(Transform unit, Transform spots)
        {
            Transform bag = Group("Punching bag", unit, new Vector3(-2.35f, 0f, 0.95f));
            Put("Bag", bag, Turned(new[] { new Vector2(0f, 0.62f), new Vector2(0.16f, 0.63f), new Vector2(0.2f, 0.72f), new Vector2(0.19f, 1.2f), new Vector2(0.17f, 1.72f), new Vector2(0.12f, 1.8f), new Vector2(0f, 1.81f) }, 18, 0.08f, 4270), Surface("Punching Bag", "Cloth", new Color(0.42f, 0.11f, 0.10f), 0.35f), Vector3.zero);
            for (int i = 0; i < 3; i++) // duct tape, where it gave up
                Put("Duct tape", bag, Turned(new[] { new Vector2(0.2f, 0f), new Vector2(0.212f, 0.01f), new Vector2(0.212f, 0.09f), new Vector2(0.2f, 0.1f) }, 18, 0.06f, 4271 + i), Steel, new Vector3(0f, 0.95f + i * 0.17f, 0f), new Vector3(5f * (Random(4272, i) - 0.5f), 0f, 8f * (Random(4273, i) - 0.5f)));
            for (int i = 0; i < 3; i++) Bar("Chain", bag, Steel, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0.11f, 1.8f, 0f), new Vector3(0f, 2.15f, 0f), 0.008f);
            Bar("Chain", bag, Steel, new Vector3(0f, 2.15f, 0f), new Vector3(0f, Ceiling, 0f), 0.01f);
            Block("Bag block", bag, new Vector3(0f, 1.2f, 0f), new Vector3(0.36f, 1.3f, 0.36f));
            Read(spots, bag, new Vector3(0f, 1.2f, 0f), new Vector3(0.7f, 1.4f, 0.7f), "hit the bag", "It's mostly duct tape by now. It doesn't flinch any more.");
        }

        // The holes he made himself. One of them he's proud of.
        static void Tuesday(Transform unit, Transform spots)
        {
            Transform wall = Group("Holes", unit, new Vector3(Side - 0.012f, 1.62f, 2.35f), 90f);
            Tape(wall, 22, Vector3.zero, 0.42f);
            foreach (float s in new[] { -1f, 1f })
            {
                Put("Frame", wall, Box(new Vector3(0.06f, 0.62f, 0.035f), 0.003f, 4280, 0.4f), HouseKit.Brass, new Vector3(s * 0.28f, -0.31f, -0.015f));
                Put("Frame", wall, Box(new Vector3(0.62f, 0.06f, 0.035f), 0.003f, 4281, 0.4f), HouseKit.Brass, new Vector3(0f, s * 0.28f - 0.03f, -0.015f));
            }
            Sign(wall, 8, new Vector3(0f, -0.42f, -0.006f), 0.24f, 0f, 1.5f);
            Tape(wall, 22, new Vector3(-0.95f, 0.16f, 0f), 0.34f, new Vector3(0f, 0f, 130f));
            Tape(wall, 22, new Vector3(0.9f, -0.22f, 0f), 0.3f, new Vector3(0f, 0f, 250f));
            Sign(wall, 5, new Vector3(1.05f, 0.35f, -0.01f), 0.62f, 0f, -2f);
            Read(spots, wall, new Vector3(0f, -0.05f, -0.1f), new Vector3(0.9f, 1f, 0.9f), "look at the frame", "A hole about the size of a fist. Good frame, though. Real brass.");
        }

        // A band that isn't his any more, going by the darts.
        static void Darts(Transform unit, Transform spots)
        {
            Transform wall = Group("Poster", unit, new Vector3(-1.72f, 1.62f, Deep - 0.012f));
            Hang("Poster_FourfoldFury", wall, 0.62f, 0.87f, Vector3.zero, 0f, 2f, 0.02f);
            Material red = Plain("Dart Red", new Color(0.75f, 0.08f, 0.08f), 0.4f);
            for (int i = 0; i < 9; i++)
            {
                var point = new Vector3(0.06f + 0.11f * (Random(4290, i) - 0.5f), 0.1f + 0.13f * (Random(4291, i) - 0.5f), -0.01f);
                Vector3 tail = point + new Vector3(0.03f * (Random(4292, i) - 0.5f), 0.03f * Random(4293, i), -0.13f);
                Bar("Dart", wall, Steel, point, tail, 0.004f);
                Put("Flight", wall, Cushion(new Vector3(0.026f, 0.026f, 0.04f), 1f, 0f, 1, 0.2f), red, tail + Vector3.down * 0.013f);
            }
            Read(spots, wall, new Vector3(0f, 0f, -0.1f), new Vector3(0.9f, 1.1f, 0.9f), "look at the poster", "Nine darts. He hasn't missed once.");
        }

        static void Couch(Transform unit)
        {
            Transform couch = Group("Couch", unit, new Vector3(Side - 0.03f, 0f, 2.35f), -90f);
            HouseRooms.Couch(couch, Surface("Unit Couch", "Cloth", new Color(0.46f, 0.38f, 0.20f), 0.05f), 2.1f, 4300);
            Put("Tape", couch, Box(new Vector3(0.3f, 0.01f, 0.07f), 0.002f, 4309, 0.5f), Steel, new Vector3(0.5f, 0.512f, 0.6f), new Vector3(0f, 24f, 0f));
        }

        // The old wall holds it up.
        static void Table(Transform unit)
        {
            Transform table = Group("Table", unit, new Vector3(1.72f, 0f, 2.35f), 92f);
            foreach (float x in new[] { -0.45f, 0.45f }) Cinder(table, new Vector3(x, 0f, 0f), 90f, 4310);
            Put("Top", table, Box(new Vector3(1.25f, 0.035f, 0.42f), 0.008f, 4311, 0.8f), Pale, new Vector3(0f, 0.2f, 0f));
            Block("Table block", table, new Vector3(0f, 0.12f, 0f), new Vector3(1.25f, 0.24f, 0.42f));
            for (int i = 0; i < 5; i++) Can(table, new Vector3(-0.5f + i * 0.14f + 0.05f * Random(4312, i), 0.235f, 0.1f * (Random(4313, i) - 0.5f) - 0.08f), i);
            Put("Ashtray", table, Turned(new[] { new Vector2(0f, 0f), new Vector2(0.07f, 0f), new Vector2(0.085f, 0.035f), new Vector2(0.07f, 0.035f), new Vector2(0f, 0.012f) }, 16, 0.03f, 4314), HouseKit.Brass, new Vector3(0.36f, 0.235f, 0.04f));
        }

        static void Fridge(Transform unit)
        {
            Transform fridge = Group("Little fridge", unit, new Vector3(2.72f, 0f, 0.78f), -90f);
            Put("Box", fridge, Box(new Vector3(0.54f, 0.84f, 0.5f), 0.008f, 4320, 0.8f), HouseKit.White, new Vector3(0f, 0.02f, 0f), default, true);
            Put("Door", fridge, Box(new Vector3(0.52f, 0.78f, 0.04f), 0.006f, 4321, 0.8f), HouseKit.White, new Vector3(0f, 0.05f, 0.27f));
            Bar("Handle", fridge, Steel, new Vector3(0.2f, 0.5f, 0.31f), new Vector3(0.2f, 0.74f, 0.31f), 0.012f);
            VenueKit.Hang("Sign_Ladder", fridge, 0.16f, 0.16f, new Vector3(-0.08f, 0.5f, 0.293f), 180f, 9f, 0f);
            for (int i = 0; i < 6; i++) Can(fridge, new Vector3(-0.15f + i % 3 * 0.075f, 0.865f + i / 3 * 0.121f, 0.05f), i + 1);
        }

        // One flannel, several times.
        static void Flannels(Transform unit)
        {
            var sledges = new PictureFolder("Assets/Characters/SledgeJackson/");
            Transform line = Group("Washing line", unit, new Vector3(-Side + 0.24f, 2.28f, 3.75f), 90f);
            Put("Rope", line, Cable(new[] { new Vector3(-0.72f, 0.05f, 0f), new Vector3(0f, -0.02f, 0f), new Vector3(0.72f, 0.06f, 0f) }, 0.006f), Pale, Vector3.zero);
            Material cloth = sledges.Print("Flannel", 0.05f);
            for (int i = 0; i < 2; i++)
            {
                Transform shirt = Group("Flannel", line, new Vector3(-0.32f + i * 0.64f, 0f, 0f), 8f * (Random(4330, i) - 0.5f));
                Put("Body", shirt, Cushion(new Vector3(0.42f, 0.66f, 0.07f), 4f, 0.06f, 4331 + i, 0.5f), cloth, Vector3.down * 0.67f);
                foreach (float s in new[] { -1f, 1f }) Put("Sleeve", shirt, Cushion(new Vector3(0.12f, 0.56f, 0.06f), 3f, 0.06f, 4335 + i, 0.5f), cloth, new Vector3(s * 0.25f, -0.58f, 0f), new Vector3(0f, 0f, s * 7f));
            }
            Material checks = sledges.Print("Checkers", 0.2f), rubber = Plain("Sledge Rubber", new Color(0.86f, 0.83f, 0.76f), 0.3f);
            for (int i = 0; i < 4; i++) // two pairs, as far as anybody can tell
            {
                Transform shoe = Group("Shoe", unit, new Vector3(-2.82f, 0.02f, 3.3f + i * 0.17f + i / 2 * 0.12f), 82f + 14f * Random(4340, i));
                Put("Sole", shoe, Cushion(new Vector3(0.105f, 0.03f, 0.3f), 2.4f, 0f, 1, 0.3f), rubber, Vector3.zero);
                Put("Top", shoe, Cushion(new Vector3(0.095f, 0.09f, 0.28f), 1.8f, 0.03f, 4341 + i, 0.3f), checks, Vector3.up * 0.018f);
            }
        }

        // What's left of the wall between 7 and 8, and what he took it down with.
        static void OldWall(Transform unit, Transform spots)
        {
            Transform wall = Group("Old wall", unit, new Vector3(0f, 0f, 0.36f));
            int[] tall = { 3, 2, 1 };
            for (int i = 0; i < tall.Length; i++)
            for (int row = 0; row < tall[i]; row++)
                Cinder(wall, new Vector3(0f, row * 0.2f, i * 0.4f + (row % 2) * 0.05f), 90f + 5f * (Random(4350 + i, row) - 0.5f), 4351 + row);
            Block("Old wall block", wall, new Vector3(0f, 0.3f, 0.02f), new Vector3(0.2f, 0.6f, 0.46f));
            Block("Old wall block", wall, new Vector3(0f, 0.2f, 0.42f), new Vector3(0.2f, 0.4f, 0.4f));
            for (int i = 0; i < 7; i++) Put("Rubble", wall, Box(new Vector3(0.05f + 0.07f * Random(4360, i), 0.04f, 0.06f), 0.015f, 4361 + i, 0.5f), Blocks, new Vector3(0.5f * (Random(4362, i) - 0.5f), 0f, 0.7f + 0.5f * Random(4363, i)), new Vector3(0f, 360f * Random(4364, i), 0f));

            Transform hammer = Group("Sledgehammer", wall, new Vector3(0.38f, 0.07f, 0.1f));
            hammer.localRotation = Quaternion.Euler(0f, 0f, 16f);
            Bar("Handle", hammer, Pale, Vector3.zero, Vector3.up * 0.95f, 0.018f);
            Put("Head", hammer, Box(new Vector3(0.1f, 0.1f, 0.26f), 0.006f, 4370, 0.3f), Steel, Vector3.down * 0.05f);
            Read(spots, wall, new Vector3(0.3f, 0.6f, 0.1f), new Vector3(0.8f, 1.2f, 0.8f), "look at the sledgehammer", "The handle is worn to the shape of two hands. There's a sticker on it: HELLO, MY NAME IS.");
        }

        static void BorrowedPower(Transform unit, Transform spots)
        {
            Material orange = Plain("Extension Cord", new Color(0.95f, 0.42f, 0.05f), 0.4f);
            Put("Cord", unit, Cable(new[] { new Vector3(2.9f, 0.03f, 4.9f), new Vector3(2.85f, 0.03f, 3.7f), new Vector3(2.2f, 0.03f, 1.2f), new Vector3(2.5f, 0.03f, 0.2f), new Vector3(2.9f, 0.02f, -0.5f), new Vector3(3.8f, 0.02f, -0.75f), new Vector3(4.6f, 0.02f, -0.5f), new Vector3(4.9f, 0.02f, -0.02f) }, 0.011f), orange, Vector3.zero);
            Read(spots, unit, new Vector3(4.2f, 0.4f, -0.6f), new Vector3(1.3f, 0.9f, 0.8f), "follow the cord", "It goes into unit 9. Nobody rents unit 9. Somebody pays its power bill.");
        }

        static void FairyLights(Transform unit)
        {
            Color[] colours = { new Color(1f, 0.16f, 0.1f), new Color(1f, 0.55f, 0.1f), new Color(0.5f, 0.2f, 1f), new Color(0.15f, 0.8f, 0.35f) };
            var nails = new[] { new Vector3(-3f, 2.6f, 0.6f), new Vector3(3f, 2.62f, 1.9f), new Vector3(-3f, 2.62f, 3.3f), new Vector3(3f, 2.6f, 4.6f), new Vector3(-3f, 2.64f, 5.9f) };
            const int Span = 12;
            var points = new Vector3[(nails.Length - 1) * Span + 1];
            for (int i = 0; i < points.Length; i++)
            {
                int span = Mathf.Min(i / Span, nails.Length - 2);
                float t = (i - span * Span) / (float)Span;
                points[i] = Vector3.Lerp(nails[span], nails[span + 1], t) + Vector3.down * (0.9f * t * (1f - t));
                if (i % 2 == 0) continue;
                NoShadow(Put("Light", unit, Turned(new[] { new Vector2(0f, -0.06f), new Vector2(0.018f, -0.035f), new Vector2(0.014f, -0.01f), new Vector2(0f, 0f) }, 7, 0f, 1), Glowing("Fairy Light " + i / 2 % 4, null, colours[i / 2 % 4]), points[i]));
            }
            NoShadow(Put("Wire", unit, Cable(points, 0.005f), Black, Vector3.zero));
        }

        // ---------- Small parts ----------

        static void Cinder(Transform parent, Vector3 place, float turn, int seed) => Put("Cinder block", parent, Box(new Vector3(0.39f, 0.195f, 0.19f), 0.008f, seed, 0.6f), Blocks, place, new Vector3(0f, turn, 0f));

        static void Can(Transform parent, Vector3 place, int seed)
        {
            Color[] brands = { new Color(0.62f, 0.12f, 0.1f), new Color(0.75f, 0.72f, 0.66f), new Color(0.15f, 0.3f, 0.2f) };
            Put("Can", parent, Turned(new[] { new Vector2(0f, 0.004f), new Vector2(0.026f, 0f), new Vector2(0.033f, 0.01f), new Vector2(0.033f, 0.108f), new Vector2(0.026f, 0.12f), new Vector2(0f, 0.116f) }, 12, 0.03f, seed), Plain("Can " + seed % 3, brands[seed % 3], 0.65f, 0.5f), place);
        }
    }
}
