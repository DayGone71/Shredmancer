using Shredmancer.House;
using Shredmancer.Room;
using UnityEngine;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.StreetSetup;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // The Ark, self storage: a gate, two rows of orange doors, and one at the end with the light on.
    // A piece of CityMap, so its rules are there: metres from the middle of its front edge, the front is at -Z.
    // Ways in and places to stand, all under Spots: "Storage Gate" (+Z goes in), "Storage Start",
    // "Office: Clerk", "Office: Counter", "Unit 9: Middle", and the ones SledgesUnit makes.
    // The name, the signs and every line you can read are CLAUDE'S placeholders.
    public static class StorageYard
    {
        internal const float Middle = -1.8f; // the gate and Sledge's unit, in line with the road, so you see his light from Bethel Avenue
        const float Half = 12f, Aisle = 6.5f, Height = 3.4f, RowEnd = 20.9f, Back = 21.2f, Deep = 27.85f, GateHalf = 3.2f;

        static readonly PictureFolder Pictures = new PictureFolder("Assets/Storage/"); // made by tools/storage-preview/storagetex.py
        internal static Material Metal => Pictures.Paint("Metal", 0.25f);
        internal static Material Roller => Pictures.Paint("RollDoor", 0.3f);
        static Material Link => Pictures.Cutout("ChainLink");
        static Material Kerb => Surface("Kerb", "Concrete", new Color(0.62f, 0.58f, 0.62f), 0.2f);

        public static void Build(Transform yard, Transform spots)
        {
            BuildGround(Group("Ground", yard, Vector3.zero));
            BuildFront(Group("Front", yard, Vector3.zero), spots);

            // The numbers go round: up the left side, along the back, and down the right.
            // Number 1 is the office.
            const float Slot = (RowEnd - 0.3f) / 6f, LeftLong = Slot * 5f;
            ArkOffice.Build(Group("Office", yard, new Vector3(-Aisle, 0f, 0.3f + Slot / 2f), 270f), spots, Slot, Half - Aisle - 0.15f);
            Transform left = Row(yard, "Left row", new Vector3(-Aisle, 0f, RowEnd - LeftLong / 2f), 270f, LeftLong, Half - Aisle - 0.15f, 2, 5);
            Transform right = Row(yard, "Right row", new Vector3(Aisle, 0f, (0.3f + RowEnd) / 2f), 90f, RowEnd - 0.3f, Half - Aisle - 0.15f, 10, 6);
            const float West = Middle - SledgesUnit.Wide / 2f, East = Middle + SledgesUnit.Wide / 2f;
            Row(yard, "Back row, left", new Vector3((West - Half + 0.15f) / 2f, 0f, Back), 0f, West + Half - 0.15f, Deep - Back, 0, 0);
            const float NineEnd = Aisle - 0.1f;
            Row(yard, "Back row, right", new Vector3((NineEnd + Half - 0.15f) / 2f, 0f, Back), 0f, Half - 0.15f - NineEnd, Deep - Back, 0, 0); // you can't see this one
            EmptyUnit(Group("Unit 9", yard, new Vector3((East + NineEnd) / 2f, 0f, Back)), spots, NineEnd - East);
            SledgesUnit.Build(Group("Sledge's unit", yard, new Vector3(Middle, 0f, Back)), spots);

            // Doors with something about them.
            Sign(left, 3, new Vector3(DoorX(2, 5, LeftLong), 1.45f, -0.07f), 0.64f, 0f, 3f);
            Read(spots, left, new Vector3(DoorX(2, 5, LeftLong), 1.3f, -0.2f), new Vector3(1.4f, 1.6f, 0.8f), "read the notice", "Somebody wrote \"finally\" underneath. From the inside, by the look of it.");
            NoShadow(Put("Light under the door", left, Sheet(2.3f, 0.05f, 0f, Whole), Glowing("Unit Glow", null, new Color(0.45f, 0.9f, 0.5f)), new Vector3(DoorX(0, 5, LeftLong), 0.03f, -0.07f)));
            Read(spots, right, new Vector3(DoorX(2, 6, RowEnd - 0.3f), 1.2f, -0.2f), new Vector3(2f, 1.8f, 0.8f), "knock", "Two knocks back. Then two more, from something taller.");

            Streetlight(yard, new Vector3(Aisle - 0.3f, 0f, 10.6f), 1f, 4100, 270f, false);
        }

        // ---------- The ground, the gate and the signs ----------

        static void BuildGround(Transform ground)
        {
            const float Slope = 1.2f;
            Floor(-Aisle, Aisle, Slope, Back + 0.1f);
            Floor(-Half, Middle - GateHalf, 0f, Slope);
            Floor(Middle + GateHalf, Half, 0f, Slope);

            // From the road up to the yard.
            Transform ramp = Group("Ramp", ground, new Vector3(Middle, -Step, 0f));
            ramp.localRotation = Quaternion.Euler(-Mathf.Atan2(Step, Slope) * Mathf.Rad2Deg, 0f, 0f);
            float length = Mathf.Sqrt(Slope * Slope + Step * Step);
            Put("Asphalt", ramp, Sheet(GateHalf * 2f, length, 0f, VenueSetup.Tiles(GateHalf * 2f, length, 3.2f)), Painted("Asphalt", Color.white, 0.42f), new Vector3(0f, 0f, length / 2f), new Vector3(90f, 0f, 0f));
            Block("Ramp block", ramp, new Vector3(0f, -0.15f, length / 2f), new Vector3(GateHalf * 2f, 0.3f, length));
            foreach (float side in new[] { -1f, 1f }) Put("Ramp kerb", ground, Box(new Vector3(0.14f, Step + 0.02f, Slope), 0.01f, 4000, 0.8f), Kerb, new Vector3(Middle + side * (GateHalf + 0.07f), -Step, Slope / 2f));

            // Arrows, two by two.
            Material paint = Surface("Street Paint", "Enamel", new Color(0.66f, 0.64f, 0.58f), 0.15f);
            foreach (float x in new[] { Middle - 0.6f, Middle + 0.6f })
            {
                Transform arrow = Group("Arrow", ground, new Vector3(x, 0.007f, 4.4f));
                Put("Shaft", arrow, Sheet(0.16f, 1.2f, 0f, Whole), paint, Vector3.zero, new Vector3(90f, 0f, 0f));
                foreach (float s in new[] { -1f, 1f }) Put("Head", arrow, Sheet(0.16f, 0.6f, 0f, Whole), paint, new Vector3(s * 0.17f, 0.001f, 0.44f), new Vector3(90f, s * -42f, 0f));
            }

            void Floor(float west, float east, float south, float north)
            {
                float wide = east - west, deep = north - south;
                var middle = new Vector3((west + east) / 2f, 0f, (south + north) / 2f);
                Put("Asphalt", ground, Sheet(wide, deep, 0f, VenueSetup.Tiles(wide, deep, 3.2f)), Painted("Asphalt", Color.white, 0.42f), middle, new Vector3(90f, 0f, 0f));
                Block("Yard block", ground, middle + Vector3.down * 0.25f, new Vector3(wide, 0.5f, deep));
            }
        }

        static void BuildFront(Transform front, Transform spots)
        {
            const float West = Middle - GateHalf, East = Middle + GateHalf;
            ChainFence(front, -Aisle, West - 0.1f, 0.25f);
            ChainFence(front, East + 0.1f, Half - 0.1f, 0.25f);

            // The gate rolls, or did once. It's been open since they lost the key.
            Transform gate = Group("Gate", front, new Vector3(East + 0.15f, 0.1f, 0.5f));
            gate.localRotation = Quaternion.Euler(0f, 0f, -1.2f);
            const float Long = 4.9f;
            Put("Mesh", gate, Sheet(Long, 1.9f, 0f, VenueSetup.Tiles(Long, 1.9f, 0.4f)), Link, new Vector3(Long / 2f, 1f, 0f));
            foreach (float y in new[] { 0.05f, 1.95f }) Bar("Rail", gate, Steel, new Vector3(0f, y, 0f), new Vector3(Long, y, 0f), 0.03f);
            foreach (float x in new[] { 0f, Long / 2f, Long }) Bar("Upright", gate, Steel, new Vector3(x, 0.05f, 0f), new Vector3(x, 1.95f, 0f), 0.03f);
            Block("Gate block", gate, new Vector3(Long / 2f, 1f, 0f), new Vector3(Long, 2f, 0.1f));

            // The name, over the way in.
            foreach (float x in new[] { West - 0.1f, East + 0.1f }) Put("Post", front, Box(new Vector3(0.2f, 5.3f, 0.2f), 0.01f, 4010, 0.9f), Steel, new Vector3(x, 0f, 0.25f), default, true);
            Put("Sign back", front, Box(new Vector3(6.3f, 1.62f, 0.12f), 0.01f, 4011, 0.9f), Black, new Vector3(Middle, 3.66f, 0.3f), new Vector3(0f, 0f, 0.8f));
            Sign(front, 0, new Vector3(Middle, 4.47f, 0.225f), 6.1f, 0f, 0.8f);
            Sign(front, 2, new Vector3(Middle, 3.3f, 0.2f), 2.5f, 0f, -1.5f);
            foreach (float x in new[] { -1.15f, 1.15f }) Bar("Banner string", front, Steel, new Vector3(Middle + x, 3.55f, 0.22f), new Vector3(Middle + x, 3.72f, 0.26f), 0.008f);
            Lamp("Yard light", front, new Vector3(Middle, 3.7f, 0.05f), new Color(1f, 0.82f, 0.55f), 2f, 9f);

            // The end of the left row faces the street.
            Sign(front, 1, new Vector3(-9.2f, 1.72f, 0.26f), 4.4f, 0f, 0f);
            Transform rules = Group("Rules", front, new Vector3(West - 0.75f, 0f, 0.16f));
            Put("Board", rules, Box(new Vector3(0.84f, 1.14f, 0.03f), 0.004f, 4012, 0.6f), HouseKit.Dark, new Vector3(0f, 0.92f, 0.02f));
            Sign(rules, 4, new Vector3(0f, 1.49f, -0.005f), 0.78f, 0f, 0f);
            Read(spots, rules, new Vector3(0f, 1.4f, 0f), new Vector3(1f, 1.4f, 0.8f), "read the rules", "Rule 2 has been added in different handwriting, in a hurry.");

            Group("Storage Gate", spots, front.TransformPoint(new Vector3(Middle, 0f, 1.3f)), front.eulerAngles.y);
            Group("Storage Start", spots, front.TransformPoint(new Vector3(Middle, 0.02f, 2.2f)), front.eulerAngles.y);
        }

        static void ChainFence(Transform front, float west, float east, float z)
        {
            const float Tall = 2.1f;
            float wide = east - west;
            Put("Mesh", front, Sheet(wide, Tall, 0f, VenueSetup.Tiles(wide, Tall, 0.4f)), Link, new Vector3((west + east) / 2f, Tall / 2f + 0.02f, z));
            Put("Mesh", front, Sheet(wide, Tall, 0f, VenueSetup.Tiles(wide, Tall, 0.4f)), Link, new Vector3((west + east) / 2f, Tall / 2f + 0.02f, z + 0.01f), new Vector3(0f, 180f, 0f));
            Bar("Rail", front, Steel, new Vector3(west, Tall, z), new Vector3(east, Tall, z), 0.025f);
            int count = Mathf.Max(1, Mathf.RoundToInt(wide / 2.5f));
            for (int i = 0; i <= count; i++) Bar("Post", front, Steel, new Vector3(west + wide * i / count, 0f, z), new Vector3(west + wide * i / count, Tall + 0.08f, z), 0.035f);
            Block("Fence block", front, new Vector3((west + east) / 2f, 2f, z), new Vector3(wide, 4f, 0.14f));
        }

        // ---------- The units ----------

        // Solid: what's behind the doors is nobody's business. middle: of the front. first: the number on the door at the left end.
        static Transform Row(Transform yard, string name, Vector3 middle, float turn, float wide, float deep, int first, int count)
        {
            Transform row = Group(name, yard, middle, turn);
            House4.Walls(row, 0f, wide, deep, Height, Metal, 2.4f, 4020);
            for (int i = 0; i < count; i++) UnitDoor(row, DoorX(i, count, wide), first + i);
            return row;
        }

        // Kept for a player who wants a unit of their own, so there's room for a whole band. Renting it isn't built.
        static void EmptyUnit(Transform unit, Transform spots, float wide)
        {
            const float Inside = 6.4f;
            Material bare = Surface("Unit Plywood", "WoodPale", new Color(0.72f, 0.60f, 0.46f), 0.1f);
            Hollow(unit, wide, Inside, Deep - Back, bare, bare, bare);
            float door = wide - 0.5f;
            DoorFrame(unit, 0f, door, 2.35f, 4031);
            foreach (float side in new[] { -1f, 1f }) Front(unit, side * (wide / 2f - 0.12f), 0.24f, 0f, 2.45f);
            RollerDoor(unit, "Unit 9 door", 0f, door, 0.05f);
            Number(unit, 9, new Vector3(-wide / 2f + 0.5f, 2.77f, -0.012f));
            Transform sign = Group("For rent", unit, new Vector3(wide / 2f - 0.36f, 0f, 1.25f), 72f);
            sign.localRotation *= Quaternion.Euler(14f, 0f, 0f);
            Put("Back", sign, Box(new Vector3(0.94f, 0.68f, 0.03f), 0.005f, 4070, 0.6f), HouseKit.Dark, Vector3.zero);
            Put("Sign", sign, Sheet(0.9f, 0.63f, 0f, Whole), StreetSetup.Print("Sign_ForLease"), new Vector3(0f, 0.34f, -0.018f));
            Put("Where something stood", unit, Sheet(1.5f, 1.1f, 0f, Whole), Plain("Unit Ghost", new Color(0.36f, 0.34f, 0.34f), 0.1f), new Vector3(-0.8f, 0.005f, 5.2f), new Vector3(90f, 7f, 0f));
            NoShadow(Put("Bulb", unit, Cushion(Vector3.one * 0.09f, 1f, 0f, 1, 1f), Glowing("Bulb Glow", null, new Color(1f, 0.86f, 0.58f)), new Vector3(0f, 2.34f, 2.6f)));
            Bar("Wire", unit, Black, new Vector3(0f, 2.42f, 2.6f), new Vector3(0f, Ceiling, 2.6f), 0.008f);
            Lamp("Empty unit light", unit, new Vector3(0f, 2.1f, 2.6f), new Color(1f, 0.84f, 0.62f), 0.9f, 6.5f);
            Read(spots, sign, new Vector3(0f, 0.5f, 0f), new Vector3(1.2f, 1.2f, 0.8f), "look around unit 9", "Empty. It echoes in a way that sounds expensive.");
            Group("Unit 9: Middle", spots, unit.TransformPoint(new Vector3(0f, 0.02f, 3.2f)), unit.eulerAngles.y + 180f);
        }

        // ---------- Parts for units you can walk into ----------

        internal const float Ceiling = 2.75f, Top = Height - Step;

        // Floor, walls and roof, open at the front. inside: how deep the room is. outside: how deep the building is.
        internal static void Hollow(Transform unit, float wide, float inside, float outside, Material back, Material left, Material right)
        {
            Transform shell = Group("Shell", unit, Vector3.zero);
            float side = wide / 2f - 0.1f;
            Put("Floor", shell, Sheet(side * 2f, inside, 0f, VenueSetup.Tiles(side * 2f, inside, 2.4f)), Surface("Unit Floor", "Concrete", new Color(0.52f, 0.50f, 0.50f), 0.25f), new Vector3(0f, 0.002f, inside / 2f), new Vector3(90f, 0f, 0f));
            Block("Floor block", shell, new Vector3(0f, -0.25f, inside / 2f), new Vector3(wide, 0.5f, inside + 0.2f));
            Put("Ceiling", shell, Sheet(side * 2f, inside, 0f, VenueSetup.Tiles(side * 2f, inside, 2.4f)), Metal, new Vector3(0f, Ceiling, inside / 2f), new Vector3(-90f, 0f, 0f));
            Inner(new Vector3(0f, 0f, inside), side * 2f, 0f, back);
            Inner(new Vector3(-side, 0f, inside / 2f), inside, -90f, left);
            Inner(new Vector3(side, 0f, inside / 2f), inside, 90f, right);

            // From outside. The front is up to the unit, except what's over the door.
            Outer(new Vector3(0f, 0f, outside), wide, 180f);
            Outer(new Vector3(-wide / 2f, 0f, outside / 2f), outside, 90f);
            Outer(new Vector3(wide / 2f, 0f, outside / 2f), outside, -90f);
            VenueSetup.Closed(Put("Roof", shell, Sheet(wide, outside, 0f, VenueSetup.Tiles(wide, outside, 2.4f)), Surface("Cornice", "Concrete", new Color(0.40f, 0.36f, 0.42f), 0.15f), new Vector3(0f, 2.9f, outside / 2f), new Vector3(90f, 0f, 0f)));
            Block("Building block", shell, new Vector3(0f, 1.5f, (inside + outside) / 2f + 0.1f), new Vector3(wide, 3.4f, outside - inside + 0.1f));
            House4.Rim(shell, 0f, wide, outside, Height - 0.35f, 0.3f, 0.2f, Surface("Cornice", "Concrete", new Color(0.40f, 0.36f, 0.42f), 0.15f), 4020);
            Front(unit, 0f, wide, 2.45f, Top);

            void Inner(Vector3 foot, float length, float turn, Material material)
            {
                Transform wall = Group("Wall", shell, foot, turn);
                VenueSetup.Closed(Put("Inside", wall, Sheet(length, Ceiling, 0f, VenueSetup.Tiles(length, Ceiling, 1.6f)), material, new Vector3(0f, Ceiling / 2f, 0f)));
                Block("Wall block", wall, new Vector3(0f, Ceiling / 2f, 0.05f), new Vector3(length, Ceiling, 0.1f));
            }

            void Outer(Vector3 foot, float length, float turn) =>
                VenueSetup.Closed(Put("Outside", shell, Sheet(length, Height, 0f, VenueSetup.Tiles(length, Height, 2.4f)), Metal, foot + Vector3.up * (Height / 2f - Step), new Vector3(0f, turn, 0f)));
        }

        // A piece of the front wall, seen from both sides.
        internal static void Front(Transform unit, float x, float wide, float bottom, float top) =>
            Put("Front wall", unit, Box(new Vector3(wide, top - bottom, 0.14f), 0f, 4080, 2.4f), Metal, new Vector3(x, bottom, 0.07f), default, true);

        // A door that rolls up and down when you press E, from both sides. It starts up; hangs: how much of it you still see then.
        internal static void RollerDoor(Transform unit, string name, float x, float wide, float hangs)
        {
            const float Tall = 2.44f;
            Transform door = Group(name, unit, new Vector3(x, 0f, 0.07f));
            Put("Roll", door, Turned(new[] { new Vector2(0f, -wide / 2f), new Vector2(0.17f, -wide / 2f), new Vector2(0.17f, wide / 2f), new Vector2(0f, wide / 2f) }, 14, 0.02f, 4222), Roller, new Vector3(0f, 2.5f, 0.29f), new Vector3(0f, 0f, 90f));

            Transform curtain = Group("Curtain", door, new Vector3(0f, Tall, 0f)); // hangs from its top edge
            var sheets = new[]
            {
                Put("Outside", curtain, Sheet(wide, Tall, 0f, Whole), Roller, new Vector3(0f, -Tall / 2f, -0.012f)),
                Put("Inside", curtain, Sheet(wide, Tall, 0f, Whole), Roller, new Vector3(0f, -Tall / 2f, 0.012f), new Vector3(0f, 180f, 0f)),
            };
            foreach (Transform sheet in sheets) sheet.gameObject.isStatic = false; // they move, so they can't be glued to the unit
            Transform bar = Put("Bottom bar", door, Box(new Vector3(wide, 0.05f, 0.05f), 0.004f, 4223, 0.6f), Steel, Vector3.zero);
            Transform handle = Put("Handle", bar, Box(new Vector3(0.2f, 0.03f, 0.1f), 0.004f, 4224, 0.4f), Black, new Vector3(0f, 0.05f, 0f));
            bar.gameObject.isStatic = handle.gameObject.isStatic = false;

            var block = Group("Door block", door, new Vector3(0f, Tall / 2f, 0f)).gameObject.AddComponent<BoxCollider>();
            block.size = new Vector3(wide, Tall, 0.1f);
            block.enabled = false;

            var spot = door.gameObject.AddComponent<RollDoor>();
            spot.curtain = curtain;
            spot.bar = bar;
            spot.sheets = System.Array.ConvertAll(sheets, sheet => sheet.GetComponent<MeshRenderer>());
            spot.block = block;
            spot.tall = Tall;
            spot.hangs = hangs;
            spot.Hang(hangs);
        }

        static float DoorX(int i, int count, float wide) => (i + 0.5f) * wide / count - wide / 2f;

        static void UnitDoor(Transform row, float x, int number)
        {
            const float Wide = 2.5f, Tall = 2.35f;
            Put("Door", row, Sheet(Wide, Tall, 0f, Whole), Roller, new Vector3(x, Tall / 2f + 0.01f, -0.05f), new Vector3(0f, 0f, 0.5f * (Random(4030, number) - 0.5f)));
            DoorFrame(row, x, Wide, Tall, 4031);
            Number(row, number, new Vector3(x - 0.7f, 1.75f, -0.062f));
            Put("Lock", row, Box(new Vector3(0.09f, 0.11f, 0.05f), 0.002f, 4035, 0.3f), HouseKit.Brass, new Vector3(x + 0.1f + 0.1f * Random(4036, number), 0.3f, -0.1f), new Vector3(0f, 0f, 14f * (Random(4037, number) - 0.5f)));
        }

        internal static void DoorFrame(Transform row, float x, float wide, float tall, int seed)
        {
            foreach (float side in new[] { -1f, 1f }) Put("Frame", row, Box(new Vector3(0.14f, tall + 0.1f, 0.1f), 0.006f, seed, 0.9f), Steel, new Vector3(x + side * (wide / 2f + 0.05f), 0f, -0.04f));
            Put("Frame", row, Box(new Vector3(wide + 0.24f, 0.2f, 0.14f), 0.006f, seed + 1, 0.9f), Steel, new Vector3(x, tall, -0.05f));
        }

        internal static void Number(Transform on, int number, Vector3 place) => Tape(on, number - 1, place, 0.62f);

        // ---------- Pictures ----------

        // Ark_Signs.png in pixels from its top left corner: 0 over the gate, 1 mural, 2 banner, 3 auction, 4 rules, 5 days since, 6 bed sheet, 7 whiteboard, 8 frame title, 9 office.
        static readonly Vector4[] signs =
        {
            new Vector4(0, 0, 2048, 512), new Vector4(0, 512, 1024, 560), new Vector4(1024, 512, 1024, 256), new Vector4(1536, 768, 512, 384), new Vector4(1024, 768, 512, 704),
            new Vector4(1536, 1152, 512, 320), new Vector4(0, 1088, 1024, 640), new Vector4(1024, 1472, 768, 512), new Vector4(1792, 1472, 256, 96), new Vector4(1792, 1584, 256, 128),
        };

        internal static Transform Sign(Transform on, int which, Vector3 place, float wide, float turn, float tilt, float curl = 0f)
        {
            Vector4 s = signs[which];
            return Put("Sign", on, Sheet(wide, wide * s.w / s.z, curl, Cut(s, 2048f)), Pictures.Print("Ark_Signs"), place, new Vector3(0f, turn, tilt));
        }

        // Ark_Tape.png, which has see-through parts: 0 to 15 numbers, 16 spray paint, 17 to 21 tape on the floor, 22 a hole.
        internal static Transform Tape(Transform on, int which, Vector3 place, float wide, Vector3 turn = default)
        {
            Vector4 s = which < 16 ? new Vector4(which % 4 * 128, which / 4 * 128, 128, 128)
                : which == 16 ? new Vector4(512, 0, 512, 512)
                : which < 21 ? new Vector4((which - 17) * 256, 512, 256, 256)
                : new Vector4((which - 21) * 256, 768, 256, 256);
            Transform tape = Put("Painted on", on, Sheet(wide, wide * s.w / s.z, 0f, Cut(s, 1024f)), Pictures.Cutout("Ark_Tape"), place, turn);
            NoShadow(tape);
            return tape;
        }

        static Rect Cut(Vector4 s, float size) => new Rect((s.x + 1f) / size, 1f - (s.y + s.w - 1f) / size, (s.z - 2f) / size, (s.w - 2f) / size);
    }
}
