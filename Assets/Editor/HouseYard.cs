using Shredmancer.House;
using UnityEngine;
using static Shredmancer.EditorTools.HouseKit;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.UncleJaysHouse;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // Everything around Uncle Jay's house: the porch, the yard, the fence, and the field behind it that goes on for ever.
    public static class HouseYard
    {
        // The lot. Its front is the end of the street.
        public const float LotFront = StreetSetup.West, LotBack = -55f, LotSide = 12f;
        const float PorchFront = FrontX + 2.5f, PorchSide = 5.7f;

        public static void Build(Transform yard, Transform spots)
        {
            BuildField(Group("Field", yard, Vector3.zero));
            BuildGrass(Group("Tall grass", yard, Vector3.zero));
            BuildFence(Group("Fence", yard, Vector3.zero), spots);
            BuildPorch(Group("Porch", yard, Vector3.zero), spots);
            BuildBackDoor(Group("Back steps", yard, Vector3.zero));
            BuildCar(Group("Car", yard, new Vector3(-23.6f, 0f, -3.9f), 94f), spots);
            BuildShed(Group("Shed", yard, new Vector3(-51.6f, 0f, 8.6f), 135f), spots);
            BuildTree(Group("Tree", yard, new Vector3(-23.4f, 0f, 8.6f)), spots);
            BuildBackYard(Group("Back yard", yard, Vector3.zero), spots);
            BuildLight(Group("Lights", yard, Vector3.zero));
        }

        // ---------- The field ----------

        // Flat in the yard, then it starts to roll.
        static float Ground(float x, float z)
        {
            if (x > LotFront + 0.5f) return -0.08f; // under the streets and the lots of the city
            float outside = Mathf.Max(0f, Mathf.Max(LotBack - 1f - x, Mathf.Abs(z) - LotSide - 1f));
            float hills = 1.5f * Mathf.Sin(x * 0.071f + 1.3f) + 1.3f * Mathf.Sin(z * 0.083f + x * 0.023f) + 0.5f * Mathf.Sin(z * 0.19f - x * 0.13f);
            float share = Mathf.Clamp01(outside / 22f);
            float city = Mathf.Clamp01((LotFront - x) / 20f); // flat where the city begins
            float rolling = share * share * (3f - 2f * share) * (hills - 0.4f + outside * 0.012f) * city * city * (3f - 2f * city);
            float away = Mathf.Clamp01((CityMap.AwayInField(x, z) - 2f) / 12f); // flat around the storage units
            return Mathf.Lerp(-0.08f * Mathf.Clamp01(outside / 3f), rolling, away * away * (3f - 2f * away));
        }

        // A radio tower far out in the field. From inside the house it isn't there: you find it by going out back.
        public static void BuildTower(Transform far)
        {
            const float x = -142.5f, z = -25.7f, top = 13.2f, wide = 2.4f;
            float foot = Ground(x, z) - 0.5f;
            NoShadow(Put("Tower", far, Sheet(wide, top - foot, 0f, Whole), FarAway("FarTower", Color.white), new Vector3(x, (top + foot) / 2f, z), new Vector3(0f, -90f, 0f)));
            Transform lamp = Put("Red light", far, Sheet(3.4f, 3.4f, 0f, Whole), FarAway("FarLight", new Color(1f, 0.17f, 0.15f)), new Vector3(x + 0.5f, top, z), new Vector3(0f, -90f, 0f));
            NoShadow(lamp);
            lamp.gameObject.isStatic = false;
            lamp.gameObject.AddComponent<FarLight>();
        }

        static void BuildField(Transform field)
        {
            Material grass = Paint("Grass", 0.04f);
            Patch(LotFront - 130f, LotFront, -90f, 90f);
            Patch(LotFront, LotFront + 40f, 4f, 90f); // behind the street's buildings
            Patch(LotFront, LotFront + 40f, -90f, -4f);
            Block("Yard block", field, new Vector3((LotFront + LotBack) / 2f, -0.25f, 0f), new Vector3(LotFront - LotBack + 2f, 0.5f, LotSide * 2f + 2f));

            Material gravel = Paint("Gravel", 0.1f);
            const float Drive = 9.2f; // from the gate to the porch steps, and a place for the car
            Put("Drive", field, Sheet(Drive, 3.4f, 0f, VenueSetup.Tiles(Drive, 3.4f, 2.2f)), gravel, new Vector3(LotFront - Drive / 2f + 0.2f, 0.012f, 0f), new Vector3(90f, 0f, 0f));
            Put("Parking", field, Sheet(6.4f, 4.2f, 0f, VenueSetup.Tiles(6.4f, 4.2f, 2.2f)), gravel, new Vector3(-23.6f, 0.008f, -3.7f), new Vector3(90f, 0f, 0f));

            // Poles that carry the power to somewhere you can't see.
            for (int i = 0; i < 6; i++)
            {
                float x = -66f - i * 15f, z = 21f + i * 2.2f, lean = 3f * (Random(400, i) - 0.5f);
                Transform pole = Group("Power pole", field, new Vector3(x, Ground(x, z) - 0.2f, z));
                pole.localRotation = Quaternion.Euler(lean, -8f, lean);
                Bar("Pole", pole, Dark, Vector3.zero, Vector3.up * 8.4f, 0.13f);
                Put("Arm", pole, Box(new Vector3(0.12f, 0.12f, 2.4f), 0.01f, 401, 0.9f), Dark, new Vector3(0f, 7.5f, 0f));
                if (i == 5) continue;
                foreach (float side in new[] { -1.05f, 0f, 1.05f }) // the wires sag
                {
                    float nx = x - 15f, nz = z + 2.2f;
                    Vector3 from = new Vector3(x, Ground(x, z) + 7.45f, z + side), to = new Vector3(nx, Ground(nx, nz) + 7.45f, nz + side);
                    Put("Wire", field, Cable(new[] { from, Vector3.Lerp(from, to, 0.25f) + Vector3.down * 0.6f, Vector3.Lerp(from, to, 0.5f) + Vector3.down * 0.8f, Vector3.Lerp(from, to, 0.75f) + Vector3.down * 0.6f, to }, 0.018f), Black, Vector3.zero);
                }
            }

            void Patch(float west, float east, float south, float north)
            {
                const float Cell = 2f, Tile = 3.2f;
                int columns = Mathf.RoundToInt((east - west) / Cell), rows = Mathf.RoundToInt((north - south) / Cell);
                var shape = new Shape();
                for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= columns; c++)
                {
                    float x = west + c * Cell, z = south + r * Cell;
                    shape.Point(new Vector3(x, Ground(x, z), z), new Vector2(x, z) / Tile);
                }
                shape.Grid(columns, rows, 0);
                NoShadow(Put("Grass", field, shape.ToMesh("Field"), grass, Vector3.zero));
            }
        }

        // Tufts: many in the field near the fence, some along the walls where nobody mows.
        static void BuildGrass(Transform grass)
        {
            var shape = new Shape();
            for (int i = 0; i < 1500; i++) // outside the fence, thinner further away
            {
                float away = 0.25f + 26f * Mathf.Pow(Random(410, i), 1.7f), along = Random(411, i);
                float round = 2f * (LotBack * -1f + LotFront) + 2f * LotSide, at = along * round;
                float length = LotFront - LotBack;
                Vector2 p = at < length ? new Vector2(LotFront - at, LotSide + away)
                          : at < length + 2f * LotSide ? new Vector2(LotBack - away, LotSide * 1.6f - (at - length) * 1.6f)
                          : new Vector2(LotBack + (at - length - 2f * LotSide), -LotSide - away);
                Tuft(p.x, p.y, 0.5f + 0.75f * Random(412, i), i);
            }
            for (int i = 0; i < 260; i++) // inside, along the fence
            {
                float s = Random(413, i), near = 0.15f + 0.8f * Random(414, i) * Random(415, i);
                Vector2 p = i % 3 == 0 ? new Vector2(LotBack + near, Mathf.Lerp(-LotSide, LotSide, s)) : new Vector2(Mathf.Lerp(LotBack, LotFront - 0.6f, s), (i % 3 == 1 ? 1f : -1f) * (LotSide - near));
                Tuft(p.x, p.y, 0.25f + 0.4f * Random(416, i), 2000 + i);
            }
            for (int i = 0; i < 90; i++) // against the house
            {
                float s = Random(417, i), side = i % 2 == 0 ? 1f : -1f;
                Tuft(Mathf.Lerp(BackX, FrontX, s), side * (Side + 0.12f + 0.2f * Random(418, i)), 0.18f + 0.3f * Random(419, i), 3000 + i);
            }
            NoShadow(Put("Tufts", grass, shape.ToMesh("Tufts"), Cutout("GrassBlades"), Vector3.zero));

            void Tuft(float x, float z, float height, int seed)
            {
                if (CityMap.AwayInField(x, z) < 0.15f) return; // somebody built there
                var foot = new Vector3(x, Ground(x, z) - 0.04f, z);
                float turn = Random(420, seed) * 180f, from = Random(421, seed) < 0.5f ? 0f : 0.35f;
                for (int side = 0; side < 4; side++) // two crossed pictures, each seen from both sides
                {
                    Vector3 along = Quaternion.Euler(0f, turn + side * 90f, 0f) * Vector3.right * height * 0.75f;
                    shape.Quad(foot - along, foot - along + Vector3.up * height, foot + along + Vector3.up * height, foot + along,
                        new Vector2(from, 0f), new Vector2(from, 1f), new Vector2(from + 0.65f, 1f), new Vector2(from + 0.65f, 0f));
                }
            }
        }

        // ---------- The fence ----------

        static void BuildFence(Transform fence, Transform spots)
        {
            // Pickets towards the street, between the last two buildings.
            foreach (float side in new[] { -1f, 1f })
            {
                const float Gate = 1.75f, Corner = 5.6f;
                float middle = side * (Gate + Corner) / 2f, wide = Corner - Gate;
                for (int i = 0; i < 24; i++)
                {
                    if (Random(430, i + (side > 0f ? 40 : 0)) > 0.94f) continue; // a gap, like a tooth
                    Put("Picket", fence, Box(new Vector3(0.025f, 1.02f + 0.06f * Random(431, i), 0.1f), 0.008f, 432 + i, 0.8f), Trim, new Vector3(LotFront - 0.05f, 0.06f, side * (Gate + 0.12f + i * 0.158f)), new Vector3(4f * (Random(433, i) - 0.5f), 0f, 2f * (Random(434, i) - 0.5f)));
                }
                foreach (float y in new[] { 0.3f, 0.85f }) Put("Rail", fence, Box(new Vector3(0.05f, 0.08f, wide), 0.006f, 460, 0.8f), Trim, new Vector3(LotFront - 0.09f, y, middle));
                foreach (float z in new[] { Gate, Corner - 0.08f }) Put("Post", fence, Box(new Vector3(0.14f, 1.35f, 0.14f), 0.008f, 461, 0.8f), Trim, new Vector3(LotFront - 0.08f, 0f, side * z));
                Block("Picket block", fence, new Vector3(LotFront - 0.08f, 1.5f, middle), new Vector3(0.22f, 3f, wide + 0.3f));

                // The gates stand open. One of them can't do anything else any more.
                Transform gate = Group("Gate", fence, new Vector3(LotFront - 0.16f, side < 0f ? -0.03f : 0.03f, side * (Gate - 0.05f)));
                gate.localRotation = Quaternion.Euler(side < 0f ? 2.5f : 0f, side * 14f, side < 0f ? -2f : 0f);
                for (int i = 0; i < 9; i++) Put("Picket", gate, Box(new Vector3(0.1f, 1.0f, 0.025f), 0.006f, 465 + i, 0.8f), Trim, new Vector3(-0.1f - i * 0.18f, 0.08f, 0f));
                foreach (float y in new[] { 0.28f, 0.8f }) Put("Rail", gate, Box(new Vector3(1.65f, 0.08f, 0.04f), 0.004f, 475, 0.8f), Trim, new Vector3(-0.82f, y, side * 0.03f));
                Block("Gate block", gate, new Vector3(-0.82f, 0.6f, 0f), new Vector3(1.65f, 1.2f, 0.12f));
                // From the end of the pickets to the wall of the building.
                Block("Corner block", fence, new Vector3(LotFront + 0.2f, 1.5f, side * (Corner + 0.2f)), new Vector3(1.2f, 3f, 0.4f));
            }

            Transform box = Group("Mailbox", fence, new Vector3(LotFront - 0.1f, 1.32f, 2.0f), 90f);
            Put("Box", box, Cushion(new Vector3(0.22f, 0.24f, 0.44f), 4f, 0.01f, 480, 0.6f), Plain("Mailbox Green", new Color(0.14f, 0.21f, 0.17f), 0.4f), Vector3.zero);
            foreach (float side in new[] { -1f, 1f }) Pin("Mailbox", box, 0.26f, 0.13f, new Vector3(side * 0.113f, 0.125f, 0f), side * -90f);
            Words(spots, "mailbox", "check the mail", new Vector3(LotFront - 0.05f, 1.42f, 2.0f), new Vector3(0.7f, 0.5f, 0.5f));
            Pin("Sign_DeadEnd", fence, 0.62f, 0.62f, new Vector3(LotFront + 0.02f, 1.62f, -2.05f), -90f, 45f);
            Put("Sign back", fence, Box(new Vector3(0.02f, 1.5f, 0.05f), 0.002f, 482, 0.6f), Steel, new Vector3(LotFront - 0.01f, 0.4f, -2.05f));

            // Boards and rails around the rest. You can see over it. You can't get over it.
            FenceLine(fence, new Vector3(LotFront + 0.4f, 0f, LotSide), new Vector3(LotBack, 0f, LotSide), 500);
            FenceLine(fence, new Vector3(LotFront + 0.4f, 0f, -LotSide), new Vector3(LotBack, 0f, -LotSide), 600);
            FenceLine(fence, new Vector3(LotBack, 0f, LotSide), new Vector3(LotBack, 0f, -LotSide), 700);

            // Where something once got in, or out, it has been fixed with whatever there was.
            Transform patch = Group("Patch", fence, new Vector3(LotBack + 0.1f, 0f, -5.4f), -90f);
            Put("Old door", patch, Sheet(0.95f, 2.0f, 0f, Whole), Surface("House Door", "Door", new Color(0.95f, 0.88f, 0.76f), 0.3f), new Vector3(0f, 0.62f, -0.05f), new Vector3(0f, 0f, 87f));
            Put("Old door back", patch, Box(new Vector3(2.0f, 0.95f, 0.04f), 0f, 484, 0.8f), Dark, new Vector3(0f, 0.145f, -0.02f), new Vector3(0f, 0f, -3f));
            for (int i = 0; i < 3; i++) Put("Board", patch, Box(new Vector3(2.1f, 0.15f, 0.03f), 0.01f, 485 + i, 0.8f), Fence, new Vector3(1.2f - i * 0.5f, 0.5f + i * 0.32f, -0.09f), new Vector3(0f, 0f, 24f - 31f * i));
            Words(spots, "patched fence", "look at the fence", new Vector3(LotBack + 0.2f, 0.8f, -5.4f), new Vector3(0.6f, 1.3f, 2f));
            Words(spots, "field", "look at the field", new Vector3(LotBack + 0.1f, 1.45f, 1f), new Vector3(0.4f, 0.9f, 5f));
        }

        // Boards between posts, with barbed wire on top. Too high to get over.
        internal static void FenceLine(Transform fence, Vector3 from, Vector3 to, int seed)
        {
            Vector3 way = to - from;
            float length = way.magnitude;
            Transform line = Group("Line", fence, from);
            line.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, -90f, 0f); // along local X
            int count = Mathf.RoundToInt(length / 2.3f);
            float each = length / count;
            for (int i = 0; i <= count; i++)
                Put("Post", line, Box(new Vector3(0.13f, 1.42f + 0.1f * Random(seed, i), 0.13f), 0.012f, seed + i, 0.8f), Fence, new Vector3(i * each, 0f, 0f), new Vector3(4f * (Random(seed + 1, i) - 0.5f), 0f, 4f * (Random(seed + 2, i) - 0.5f)));
            for (int i = 0; i < count; i++)
            for (int row = 0; row < 4; row++)
            {
                int n = i * 4 + row;
                if (row < 3 && Random(seed + 3, n) > 0.95f) continue; // fell off
                Put("Board", line, Box(new Vector3(each + 0.08f, 0.16f + 0.04f * Random(seed + 4, n), 0.028f), 0.01f, seed + 40 + n, 0.9f), Fence, new Vector3((i + 0.5f) * each, 0.16f + row * 0.3f, (n % 2 == 0 ? 0.075f : 0.082f)), new Vector3(0f, 0f, 2.6f * (Random(seed + 5, n) - 0.5f)));
            }
            foreach (float y in new[] { 1.5f, 1.66f }) // barbed wire, on top
            {
                var points = new Vector3[count * 2 + 1];
                for (int i = 0; i < points.Length; i++) points[i] = new Vector3(i * each / 2f, y - (i % 2 == 1 ? 0.07f : 0f), 0f);
                Put("Wire", line, Cable(points, 0.006f), Steel, Vector3.zero);
            }
            Block("Fence block", line, new Vector3(length / 2f, 2f, 0f), new Vector3(length + 0.4f, 4f, 0.3f));
        }

        // ---------- The porch ----------

        static void BuildPorch(Transform porch, Transform spots)
        {
            Material deck = Surface("Porch Boards", "WoodPale", new Color(0.58f, 0.52f, 0.50f), 0.15f);
            float deep = PorchFront - FrontX, middle = (PorchFront + FrontX) / 2f;
            for (int i = 0; i < 18; i++)
                Put("Deck board", porch, Box(new Vector3(0.132f, 0.05f, PorchSide * 2f), 0.005f, 800 + i, 1.1f), deck, new Vector3(FrontX + 0.07f + i * deep / 18f, Floor - 0.05f, 0f));
            Block("Deck block", porch, new Vector3(middle, Floor - 0.25f, 0f), new Vector3(deep, 0.5f, PorchSide * 2f));
            Put("Skirt", porch, Box(new Vector3(0.04f, Floor - 0.05f, PorchSide * 2f), 0.004f, 820, 0.9f), Trim, new Vector3(PorchFront - 0.05f, 0f, 0f));
            foreach (float side in new[] { -1f, 1f }) Put("Skirt", porch, Box(new Vector3(deep, Floor - 0.05f, 0.04f), 0.004f, 821, 0.9f), Trim, new Vector3(middle, 0f, side * PorchSide));

            // The steps, three of them. The middle one talks.
            Transform steps = Group("Steps", porch, new Vector3(PorchFront + 0.9f, 0f, 0f), -90f);
            BuildingKit.Stairs(steps, Vector3.zero, 2.2f, 3, Floor, 0.9f, deck);

            float[] posts = { -PorchSide + 0.1f, -1.2f, 1.2f, PorchSide - 0.1f };
            foreach (float z in posts)
            {
                Put("Post", porch, Box(new Vector3(0.13f, 2.42f, 0.13f), 0.006f, 825, 0.8f), Trim, new Vector3(PorchFront - 0.12f, Floor, z));
                Block("Post block", porch, new Vector3(PorchFront - 0.12f, Floor + 1f, z), new Vector3(0.13f, 2f, 0.13f));
            }
            Put("Beam", porch, Box(new Vector3(0.14f, 0.2f, PorchSide * 2f), 0.006f, 826, 0.8f), Trim, new Vector3(PorchFront - 0.12f, Floor + 2.4f, 0f));
            Rail(new Vector3(PorchFront - 0.12f, Floor, -PorchSide + 0.1f), new Vector3(PorchFront - 0.12f, Floor, -1.2f), 830);
            Rail(new Vector3(PorchFront - 0.12f, Floor, 1.2f), new Vector3(PorchFront - 0.12f, Floor, PorchSide - 0.1f), 840);
            foreach (float side in new[] { -1f, 1f }) Rail(new Vector3(FrontX, Floor, side * (PorchSide - 0.1f)), new Vector3(PorchFront - 0.12f, Floor, side * (PorchSide - 0.1f)), 850);

            // Its roof leans against the front, under the gable.
            Transform roof = Group("Porch roof", porch, new Vector3(middle + 0.1f, Floor + 2.72f, 0f), 90f);
            roof.localRotation *= Quaternion.Euler(7f, 0f, 0f);
            float down = deep + 0.6f, wide = PorchSide * 2f + 0.5f;
            Put("Boards", roof, Box(new Vector3(wide, 0.06f, down), 0f, 860, 0.9f), Trim, Vector3.zero);
            Put("Shingles", roof, Sheet(wide, down, 0f, VenueSetup.Tiles(wide, down, 2.4f)), Paint("Shingles", 0.12f), new Vector3(0f, 0.07f, 0f), new Vector3(90f, 180f, 0f));

            Transform mat = Pin("Doormat", porch, 0.85f, 0.53f, new Vector3(FrontX + 0.45f, Floor + 0.012f, 0f), 0f);
            mat.localRotation = Quaternion.Euler(90f, -90f, 0f);

            // Somebody sits here at night. The couch has his shape.
            Transform couch = Group("Porch couch", porch, new Vector3(FrontX + 0.1f, Floor, 3.6f), 90f);
            Material cloth = Surface("Porch Couch", "Cloth", new Color(0.44f, 0.36f, 0.22f), 0.05f);
            Put("Base", couch, Box(new Vector3(1.7f, 0.3f, 0.75f), 0.02f, 865, 0.7f), cloth, new Vector3(0f, 0.05f, 0.4f));
            foreach (float x in new[] { -0.37f, 0.37f })
            {
                Put("Seat", couch, Cushion(new Vector3(0.74f, 0.17f, 0.64f), 4f, 0.08f, 866, 0.7f), cloth, new Vector3(x, 0.32f, 0.45f));
                Put("Back", couch, Cushion(new Vector3(0.74f, 0.48f, 0.2f), 4f, 0.08f, 867, 0.7f), cloth, new Vector3(x, 0.4f, 0.13f), new Vector3(-10f, 0f, 0f));
            }
            foreach (float side in new[] { -0.84f, 0.84f }) Put("Arm", couch, Cushion(new Vector3(0.18f, 0.56f, 0.78f), 4f, 0.05f, 868, 0.7f), cloth, new Vector3(side, 0.03f, 0.4f));
            Block("Couch block", couch, new Vector3(0f, 0.35f, 0.4f), new Vector3(1.85f, 0.7f, 0.8f));
            Group("Jay Porch Spot", spots, new Vector3(FrontX + 0.55f, Floor + 0.48f, 3.25f), 90f);

            Put("Bucket", porch, Turned(new[] { new Vector2(0.12f, 0f), new Vector2(0.155f, 0.3f), new Vector2(0.145f, 0.3f), new Vector2(0.12f, 0.06f), new Vector2(0f, 0.06f) }, 16, 0.03f, 870), Steel, new Vector3(FrontX + 0.35f, Floor, 2.35f));
            Put("Lantern", porch, Box(new Vector3(0.12f, 0.2f, 0.12f), 0.004f, 871, 0.4f), Black, new Vector3(FrontX + 0.08f, Floor + 1.95f, 0.85f));
            NoShadow(Put("Lantern glow", porch, Cushion(new Vector3(0.1f, 0.15f, 0.1f), 1.5f, 0f, 1, 1f), Glowing("Bulb Glow", null, new Color(1f, 0.86f, 0.58f)), new Vector3(FrontX + 0.17f, Floor + 1.97f, 0.85f)));

            void Rail(Vector3 from, Vector3 to, int seed)
            {
                Transform rail = Group("Railing", porch, from);
                rail.localRotation = Quaternion.LookRotation(to - from) * Quaternion.Euler(0f, -90f, 0f);
                float length = (to - from).magnitude;
                foreach (float y in new[] { 0.1f, 0.85f }) Put("Rail", rail, Box(new Vector3(length, 0.07f, 0.06f), 0.004f, seed, 0.8f), Trim, new Vector3(length / 2f, y, 0f));
                int count = Mathf.RoundToInt(length / 0.19f);
                for (int i = 1; i < count; i++)
                    if (Random(seed, i) < 0.93f) Put("Baluster", rail, Box(new Vector3(0.04f, 0.72f, 0.03f), 0.003f, seed + i % 5, 0.8f), Trim, new Vector3(i * length / count, 0.15f, 0f));
                Block("Railing block", rail, new Vector3(length / 2f, 0.9f, 0f), new Vector3(length, 1.8f, 0.1f));
            }
        }

        static void BuildBackDoor(Transform back)
        {
            Material stone = Surface("House Foundation", "Concrete", new Color(0.44f, 0.40f, 0.42f), 0.12f);
            Put("Landing", back, Box(new Vector3(1.2f, Floor, 1.7f), 0.005f, 875, 1.2f), stone, new Vector3(BackX - 0.6f, 0f, 0f), default, true);
            Transform steps = Group("Steps", back, new Vector3(BackX - 2.1f, 0f, 0f), 90f);
            BuildingKit.Stairs(steps, Vector3.zero, 1.7f, 3, Floor, 0.9f, stone);
            Put("Lid", back, Box(new Vector3(0.95f, 0.06f, 1.7f), 0.01f, 876, 0.8f), Trim, new Vector3(BackX - 0.45f, Floor + 2.4f, 0f), new Vector3(0f, 0f, 8f));
            NoShadow(Put("Bulb", back, Cushion(Vector3.one * 0.1f, 1f, 0f, 1, 1f), Glowing("Bulb Glow", null, new Color(1f, 0.86f, 0.58f)), new Vector3(BackX - 0.12f, Floor + 2.2f, 0.75f)));
        }

        // ---------- In the yard ----------

        // Under the sheet is the car from the photo. It hasn't moved in a while.
        static void BuildCar(Transform car, Transform spots)
        {
            Material sheet = Surface("Car Cover", "Cloth", new Color(0.52f, 0.55f, 0.60f), 0.12f);
            Put("Body", car, Cushion(new Vector3(1.85f, 1.0f, 4.5f), 4.2f, 0.035f, 880, 1.1f), sheet, new Vector3(0f, 0.12f, 0f));
            Put("Roof", car, Cushion(new Vector3(1.55f, 0.95f, 2.3f), 2.8f, 0.04f, 881, 1.1f), sheet, new Vector3(0f, 0.62f, -0.25f));
            foreach (float x in new[] { -0.78f, 0.78f })
            foreach (float z in new[] { -1.4f, 1.4f }) Put("Wheel", car, Turned(new[] { new Vector2(0f, -0.1f), new Vector2(0.31f, -0.1f), new Vector2(0.33f, 0f), new Vector2(0.31f, 0.1f), new Vector2(0f, 0.1f) }, 18, 0f, 882), Black, new Vector3(x, z < 0f && x < 0f ? 0.24f : 0.32f, z), new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 4; i++) Put("Brick", car, Box(new Vector3(0.2f, 0.09f, 0.1f), 0.006f, 884 + i, 0.5f), Plain("Clay", new Color(0.52f, 0.25f, 0.15f), 0.1f), new Vector3(i % 2 == 0 ? 1.05f : -1.05f, 0f, i < 2 ? 1.9f : -1.9f), new Vector3(0f, 60f * Random(884, i), 0f));
            Block("Car block", car, new Vector3(0f, 0.7f, 0f), new Vector3(1.9f, 1.4f, 4.5f));
            Words(spots, "car", "lift the sheet", new Vector3(-23.6f, 0.8f, -3.9f), new Vector3(4.6f, 1.3f, 2.2f));
        }

        // Locked, and there's a violet light on inside. The lamp in it never goes out.
        static void BuildShed(Transform shed, Transform spots)
        {
            const float W = 2.8f, D = 2.4f, H = 2.1f;
            Material wood = Surface("Shed Wood", "WoodPale", new Color(0.46f, 0.38f, 0.38f), 0.08f), violet = Glowing("Shed Glow", null, new Color(0.72f, 0.22f, 1f));
            NoShadow(Put("Glow inside", shed, Box(new Vector3(W - 0.08f, H - 0.06f, D - 0.08f), 0f, 1, 1f), violet, new Vector3(0f, 0.02f, 0f)));
            int count = Mathf.RoundToInt(W / 0.2f);
            for (int i = 0; i < count; i++) // boards with light between them
            foreach (float side in new[] { -1f, 1f })
            {
                float x = (i + 0.5f) * W / count - W / 2f;
                if (side > 0f && Mathf.Abs(x) < 0.45f) continue; // the door
                Put("Board", shed, Box(new Vector3(0.15f + 0.03f * Random(890, i), H, 0.03f), 0.004f, 891 + i, 0.8f), wood, new Vector3(x, 0f, side * D / 2f));
            }
            count = Mathf.RoundToInt(D / 0.2f);
            for (int i = 0; i < count; i++)
            foreach (float side in new[] { -1f, 1f })
                Put("Board", shed, Box(new Vector3(0.03f, H, 0.15f + 0.03f * Random(892, i)), 0.004f, 893 + i, 0.8f), wood, new Vector3(side * W / 2f, 0f, (i + 0.5f) * D / count - D / 2f));
            Put("Door", shed, Box(new Vector3(0.86f, H - 0.1f, 0.04f), 0.004f, 910, 0.8f), wood, new Vector3(0f, 0.05f, D / 2f + 0.01f));
            Put("Chain", shed, Cable(new[] { new Vector3(0.3f, 1.05f, D / 2f + 0.07f), new Vector3(0.45f, 0.93f, D / 2f + 0.1f), new Vector3(0.6f, 1.05f, D / 2f + 0.05f) }, 0.014f), Steel, Vector3.zero);
            Put("Padlock", shed, Box(new Vector3(0.09f, 0.1f, 0.04f), 0.002f, 911, 0.3f), Brass, new Vector3(0.45f, 0.83f, D / 2f + 0.1f));
            Put("Tin roof", shed, Box(new Vector3(W + 0.4f, 0.05f, D + 0.5f), 0.03f, 912, 0.8f), Surface("Tin", "Enamel", new Color(0.45f, 0.42f, 0.46f), 0.4f, 0.3f), new Vector3(0f, H + 0.06f, 0f), new Vector3(5f, 0f, 1f));
            Block("Shed block", shed, new Vector3(0f, H / 2f, 0f), new Vector3(W + 0.05f, H, D + 0.08f));
            Flicker(Lamp("Shed light", shed, new Vector3(0.2f, 0.5f, D / 2f + 0.7f), new Color(0.72f, 0.28f, 1f), 1.3f, 4.5f), null, 0.12f, 5f);
            Vector3 door = shed.TransformPoint(new Vector3(0f, 1.05f, D / 2f));
            Words(spots, "shed", "try the shed", door, new Vector3(1.2f, 1.8f, 1.2f));
            Group("Shed Door", spots, door + Vector3.down * 1.05f + shed.forward * 0.4f, 135f);
        }

        static void BuildTree(Transform tree, Transform spots)
        {
            Material bark = Surface("Bark", "WoodDark", new Color(0.72f, 0.66f, 0.66f), 0.05f);
            Put("Trunk", tree, Turned(new[] { new Vector2(0.42f, 0f), new Vector2(0.27f, 0.45f), new Vector2(0.22f, 1.8f), new Vector2(0.2f, 3.1f), new Vector2(0f, 3.4f) }, 14, 0.14f, 920), bark, Vector3.zero);
            Block("Trunk block", tree, new Vector3(0f, 1.2f, 0f), new Vector3(0.5f, 2.4f, 0.5f));
            Vector3[] ends = { new Vector3(-2.3f, 3.5f, -0.9f), new Vector3(1.4f, 4.6f, 0.9f), new Vector3(-0.7f, 5.2f, 1.2f), new Vector3(0.6f, 5.0f, -1.5f), new Vector3(-1.6f, 4.9f, -0.1f) };
            foreach (Vector3 end in ends)
            {
                Put("Branch", tree, Cable(new[] { new Vector3(0f, 2.4f, 0f), Vector3.Lerp(new Vector3(0f, 3f, 0f), end, 0.5f), end }, 0.075f), bark, Vector3.zero);
            }
            Material leaves = Cutout("Leaves");
            for (int i = 0; i < 16; i++)
            {
                Vector3 at = ends[i % ends.Length] * (0.82f + 0.25f * Random(921, i)) + new Vector3(Random(922, i) - 0.5f, 0.5f * Random(923, i), Random(924, i) - 0.5f) * 1.3f;
                var turn = new Vector3(34f * (Random(925, i) - 0.5f), 360f * Random(926, i), 0f);
                float size = 1.8f + 0.9f * Random(927, i);
                Put("Leaves", tree, Sheet(size, size, 0f, Whole), leaves, at, turn);
                Put("Leaves", tree, Sheet(size, size, 0f, Whole), leaves, at, new Vector3(-turn.x, turn.y + 180f, 0f));
            }
            // A tyre on a rope, from when you were small enough.
            var hang = new Vector3(-1.75f, 0f, -0.68f);
            Bar("Rope", tree, Pale, hang + Vector3.up * 1.05f, hang + Vector3.up * 3.3f, 0.015f);
            var ring = new Vector3[16]; // made lying down, one step past the full round so the ends overlap
            for (int i = 0; i < ring.Length; i++) ring[i] = new Vector3(Mathf.Cos(i * Mathf.PI / 7f), 0f, Mathf.Sin(i * Mathf.PI / 7f)) * 0.3f;
            Put("Tyre", tree, Cable(ring, 0.095f), Black, hang + Vector3.up * 0.75f, new Vector3(90f, 35f, 0f));
            Block("Tyre block", tree, hang + Vector3.up * 0.75f, new Vector3(0.5f, 0.8f, 0.5f));
            Words(spots, "tyre swing", "push the swing", new Vector3(-23.4f, 0.85f, 8.6f) + new Vector3(hang.x, 0f, hang.z), new Vector3(0.9f, 1.1f, 0.9f));
        }

        static void BuildBackYard(Transform back, Transform spots)
        {
            // Washing. The same three black socks, they get around.
            Vector3 a = new Vector3(-47.5f, 0f, -9.6f), b = new Vector3(-47.5f, 0f, -4.4f);
            foreach (Vector3 foot in new[] { a, b })
            {
                Bar("Post", back, Steel, foot, foot + Vector3.up * 2.0f, 0.035f);
                Bar("Cross", back, Steel, foot + new Vector3(-0.45f, 1.95f, 0f), foot + new Vector3(0.45f, 1.95f, 0f), 0.025f);
                Block("Post block", back, foot + Vector3.up, new Vector3(0.12f, 2f, 0.12f));
            }
            foreach (float x in new[] { -0.4f, 0.4f }) Put("Line", back, Cable(new[] { a + new Vector3(x, 1.95f, 0f), (a + b) / 2f + new Vector3(x, 1.86f, 0f), b + new Vector3(x, 1.95f, 0f) }, 0.006f), White, Vector3.zero);
            Material linen = Surface("Washing", "Cloth", new Color(0.80f, 0.77f, 0.72f), 0.05f);
            Curtain("Sheet", Group("Washing", back, a + new Vector3(0.4f, 1.9f, 1.5f), 90f), linen, Vector3.zero, 1.7f, 1.45f, 930);
            for (int i = 0; i < 3; i++)
                Put("Sock", back, Cushion(new Vector3(0.05f, 0.34f, 0.12f), 2f, 0.12f, 940 + i, 0.4f), Black, new Vector3(-47.9f, 1.54f, -7.4f + i * 0.34f));

            // The barbecue, and two chairs that agree about the view.
            Transform grill = Group("Barbecue", back, new Vector3(-46.6f, 0f, 3.4f));
            Put("Kettle", grill, Turned(new[] { new Vector2(0f, 0.55f), new Vector2(0.2f, 0.6f), new Vector2(0.29f, 0.8f), new Vector2(0.28f, 0.86f), new Vector2(0.2f, 1.04f), new Vector2(0f, 1.1f) }, 20, 0.01f, 950), Plain("Safe", new Color(0.16f, 0.19f, 0.18f), 0.45f, 0.5f), Vector3.zero);
            for (int i = 0; i < 3; i++) Bar("Leg", grill, Steel, new Vector3(Mathf.Cos(i * 2.1f) * 0.3f, 0f, Mathf.Sin(i * 2.1f) * 0.3f), new Vector3(Mathf.Cos(i * 2.1f) * 0.16f, 0.62f, Mathf.Sin(i * 2.1f) * 0.16f), 0.012f);
            Block("Barbecue block", grill, new Vector3(0f, 0.55f, 0f), new Vector3(0.58f, 1.1f, 0.58f));
            for (int i = 0; i < 2; i++)
            {
                Transform chair = Group("Lawn chair", back, new Vector3(-50.2f, 0f, 1.6f + i * 1.15f), -90f + 12f * (i - 0.5f));
                Material web = i == 0 ? Plain("Lawn Green", new Color(0.18f, 0.40f, 0.26f), 0.3f) : Plain("Lawn Orange", new Color(0.62f, 0.28f, 0.08f), 0.3f);
                for (int s = 0; s < 5; s++)
                {
                    Put("Strap", chair, Box(new Vector3(0.52f, 0.008f, 0.075f), 0.003f, 955 + s, 0.4f), web, new Vector3(0f, 0.38f - 0.012f * s, 0.2f - s * 0.095f));
                    Put("Strap", chair, Box(new Vector3(0.52f, 0.075f, 0.008f), 0.003f, 960 + s, 0.4f), web, new Vector3(0f, 0.42f + s * 0.1f, -0.26f - s * 0.03f));
                }
                foreach (float x in new[] { -0.28f, 0.28f })
                {
                    Put("Frame", chair, Cable(new[] { new Vector3(x, 0f, 0.24f), new Vector3(x, 0.39f, 0.24f), new Vector3(x, 0.33f, -0.24f), new Vector3(x, 0.95f, -0.42f) }, 0.013f), Steel, Vector3.zero);
                    Bar("Leg", chair, Steel, new Vector3(x, 0f, -0.34f), new Vector3(x, 0.58f, 0.2f), 0.013f);
                    Put("Arm", chair, Box(new Vector3(0.05f, 0.02f, 0.5f), 0.002f, 965, 0.4f), web, new Vector3(x, 0.58f, -0.05f));
                }
                Block("Chair block", chair, new Vector3(0f, 0.4f, -0.05f), new Vector3(0.6f, 0.8f, 0.6f));
            }
            Words(spots, "lawn chairs", "sit down for a minute", new Vector3(-50.2f, 0.5f, 2.2f), new Vector3(0.9f, 0.9f, 2f));

            foreach (float z in new[] { -8.0f, -8.8f })
            {
                Put("Bin", back, Turned(new[] { new Vector2(0f, 0.01f), new Vector2(0.23f, 0f), new Vector2(0.29f, 0.72f), new Vector2(0.31f, 0.74f), new Vector2(0.12f, 0.84f), new Vector2(0f, 0.85f) }, 20, 0.03f, 970), Plain("Trash Can", new Color(0.32f, 0.34f, 0.35f), 0.5f, 0.6f), new Vector3(-30.7f, 0f, z), default, true);
            }
        }

        // ---------- Light ----------

        static void BuildLight(Transform lights)
        {
            Lamp("Porch light", lights, new Vector3(FrontX + 0.7f, Floor + 2.05f, 0.85f), new Color(1f, 0.76f, 0.46f), 1.5f, 7f);
            Lamp("Back light", lights, new Vector3(BackX - 0.5f, Floor + 2.1f, 0.75f), new Color(1f, 0.74f, 0.46f), 1.25f, 8f);

            // A lamp under the gable that shines down the drive. It's the one with shadows.
            var head = new Vector3(FrontX + 0.55f, Floor + 5.2f, 0f);
            Put("Yard lamp", lights, Turned(new[] { new Vector2(0.16f, 0f), new Vector2(0.05f, 0.16f), new Vector2(0f, 0.18f) }, 14, 0f, 980), Black, head);
            Bar("Yard lamp arm", lights, Black, new Vector3(FrontX, head.y + 0.25f, 0f), head + Vector3.up * 0.17f, 0.02f);
            NoShadow(Put("Yard lamp glow", lights, Cushion(new Vector3(0.18f, 0.1f, 0.18f), 1.5f, 0f, 1, 1f), Glowing("Streetlight Glow", null, new Color(1f, 0.74f, 0.42f)), head + Vector3.down * 0.05f));
            Spotlight("Yard light", lights, head + Vector3.down * 0.15f, new Vector3(-22.5f, 0f, 0f), new Color(1f, 0.74f, 0.45f), 3.8f, 18f, 120f, true).shadowStrength = 0.8f;

            // What falls out of the windows onto the grass. It comes from inside, so the wall around it stays dark.
            var warm = new Color(1f, 0.70f, 0.40f);
            Spill(new Vector3(LivingSide.middle, 0f, -Side), Vector3.back, warm, 1.6f);
            Spill(new Vector3(KitchenSide.middle, 0f, -Side), Vector3.back, warm, 1.6f);
            Spill(new Vector3(BackX, 0f, KitchenBack.middle), Vector3.left, warm, 1.7f);
            Spill(new Vector3(BackX, 0f, JaysBack.middle), Vector3.left, new Color(1f, 0.50f, 0.34f), 1.3f);
            Spill(new Vector3(YourSide.middle, 0f, Side), Vector3.forward, new Color(0.86f, 0.76f, 1f), 1.2f);

            void Spill(Vector3 window, Vector3 way, Color color, float brightness)
            {
                Vector3 from = window - way * 0.5f + Vector3.up * (Floor + 1.9f);
                Spotlight("Window light", lights, from, window + way * 2.3f, color, brightness, 7.5f, 62f);
            }
        }
    }
}
