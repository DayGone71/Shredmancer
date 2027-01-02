using Shredmancer.Room;
using UnityEngine;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.StreetSetup;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // What joins the pieces of CityMap: Bethel Avenue, which goes north from 28th Street, and 29th Street at the end of it.
    // This is the part to change when the map does.
    public static class CityStreets
    {
        // Metres. Bethel's road is between BethelWest and BethelEast, 29th's between South and North.
        public const float BethelWest = -16.2f, BethelEast = -9.8f, South = 25f, North = 31.4f;
        const float Walls = 22.6f, Lots = 33.8f, EastEnd = 27f, ShopSide = -7.6f, LaundrySide = -6.5f, AlleySouth = 13.6f, AlleyNorth = 14.6f, AlleyEast = 3.1f;
        const float AlleyWest = -6.5f, AlleyEnd = HomeX - 6f; // between the music store and your building

        public static void Build(Transform open, Transform spots)
        {
            Transform ground = Group("New streets", open, Vector3.zero);
            Road(ground, BethelWest, BethelEast, Curb, South, false);
            Road(ground, West, EastEnd, South, North, true);
            Pave(ground, West, BethelWest, Front, South);
            Pave(ground, BethelEast, ShopSide, Front, Walls);
            Pave(ground, ShopSide, LaundrySide, Front, AlleyNorth);      // along the laundromat
            Pave(ground, LaundrySide, AlleyEast, AlleySouth, AlleyNorth); // behind it
            Pave(ground, BethelEast, EastEnd, Walls, South);
            Pave(ground, West, EastEnd, North, Lots);
            Pave(ground, AlleyWest, AlleyEnd, -13.6f, -Front); // to the bowling lot
            KerbZ(ground, BethelWest - 0.05f, Curb, South, 840);
            KerbZ(ground, BethelEast + 0.05f, Curb, South, 850);
            KerbX(ground, West, BethelWest, South - 0.05f, 860);
            KerbX(ground, BethelEast, EastEnd, South - 0.05f, 864);
            KerbX(ground, West, EastEnd, North + 0.05f, 880);

            Material white = Surface("Street Paint", "Enamel", new Color(0.66f, 0.64f, 0.58f), 0.15f);
            float middle = (BethelWest + BethelEast) / 2f, across = (South + North) / 2f;
            for (int i = 0; i < 6; i++) Put("Line", ground, Sheet(1.7f, 0.11f, 0f, Whole), white, new Vector3(middle + 0.05f * Random(890, i), 0.006f, 6.6f + i * 3.1f), new Vector3(90f, 90f + 1.5f * (Random(891, i) - 0.5f), 0f));
            for (int i = 0; i < 11; i++) Put("Line", ground, Sheet(1.7f, 0.11f, 0f, Whole), white, new Vector3(-6.5f + i * 3.1f, 0.006f, across + 0.05f * Random(892, i)), new Vector3(90f, 1.5f * (Random(893, i) - 0.5f), 0f));
            for (int i = 0; i < 7; i++) // over to The Lion's Den
                Put("Crossing", ground, Sheet(1.9f, 0.42f, 0f, Whole), white, new Vector3(middle, 0.008f, across - 2.7f + i * 0.9f), new Vector3(90f, 2f * (Random(894, i) - 0.5f), 0f));

            // The ground past what the field covers, so the far side of the fences isn't a hole.
            NoShadow(Put("Waste ground", ground, Sheet(50f, 76f, 0f, VenueSetup.Tiles(50f, 76f, 3.2f)), HouseKit.Paint("Grass", 0.04f), new Vector3(45.5f, -0.1f, 51.6f), new Vector3(90f, 0f, 0f)));
            NoShadow(Put("Waste ground", ground, Sheet(50f, 76f, 0f, VenueSetup.Tiles(50f, 76f, 3.2f)), HouseKit.Paint("Grass", 0.04f), new Vector3(45.5f, -0.1f, -51.6f), new Vector3(90f, 0f, 0f)));

            Transform things = Group("On the new pavement", open, Vector3.zero);
            Streetlight(things, new Vector3(BethelEast + 0.45f, Step, 12.4f), 1f, 720, -90f, false);
            Streetlight(things, new Vector3(-4.6f, Step, North + 0.45f), -1f, 725, 0f, false);
            Streetlight(things, new Vector3(14f, Step, South - 0.45f), 1f, 730, 0f, false);
            SignPost(things, new Vector3(BethelEast + 0.4f, Step, Curb + 0.4f), "Sign_28th");
            SignPost(things, new Vector3(BethelEast + 0.4f, Step, South - 0.4f), "Sign_29th");

            // The alley. One bulb, and bins nobody has ever seen being emptied.
            const float AlleyMiddle = (AlleyWest + AlleyEnd) / 2f;
            NoShadow(Put("Bulb", things, Cushion(Vector3.one * 0.1f, 1f, 0f, 1, 1f), Glowing("Bulb Glow", null, new Color(1f, 0.86f, 0.58f)), new Vector3(AlleyMiddle, 3.3f, -10.4f)));
            Put("Wire", things, Cable(new[] { new Vector3(AlleyWest, 3.9f, -10.4f), new Vector3(AlleyMiddle, 3.42f, -10.4f), new Vector3(AlleyEnd, 3.9f, -10.4f) }, 0.01f), Black, Vector3.zero);
            Lamp("Door light", things, new Vector3(AlleyMiddle, 3.1f, -10.4f), new Color(1f, 0.76f, 0.48f), 1.5f, 8f);
            for (int i = 0; i < 2; i++)
                Put("Bin", things, Turned(new[] { new Vector2(0f, 0.01f), new Vector2(0.23f, 0f), new Vector2(0.29f, 0.8f), new Vector2(0.31f, 0.8f), new Vector2(0.31f, 0.84f), new Vector2(0.2f, 0.93f), new Vector2(0f, 0.95f) }, 20, 0.03f, 910 + i), Steel, new Vector3(AlleyWest + 0.4f, Step, -8.1f - i * 0.72f), default, true);

            // Boards along the field, and where 29th isn't finished.
            Transform fences = Group("Fences", open, Vector3.zero);
            HouseYard.FenceLine(fences, new Vector3(West + 0.12f, Step, Front + 0.3f), new Vector3(West + 0.12f, Step, 18f), 1900); // from there on it's the front of the storage units
            HouseYard.FenceLine(fences, new Vector3(EastEnd - 0.1f, Step, Lots), new Vector3(EastEnd - 0.1f, Step, Walls), 2100);
            HouseYard.FenceLine(fences, new Vector3(EastEnd - 0.1f, Step, Walls + 0.1f), new Vector3(20.5f, Step, Walls + 0.1f), 2200);
            for (int i = 0; i < 3; i++)
                Put("Barrier", things, Box(new Vector3(0.55f, 0.85f, 1.9f), 0.03f, 900 + i, 0.9f), Surface("Kerb", "Concrete", new Color(0.62f, 0.58f, 0.62f), 0.2f), new Vector3(EastEnd - 1.1f, 0f, South + 1.1f + i * 2.1f), new Vector3(0f, 6f * (Random(903, i) - 0.5f), 0f), true);
            Put("Closed", things, Sheet(1.8f, 0.6f, 0f, Whole), StreetSetup.Print("Sign_RoadClosed"), new Vector3(EastEnd - 1.42f, 0.5f, across), new Vector3(0f, 90f, 0f));
            Read(spots, things, new Vector3(EastEnd - 1.3f, 0.7f, across), new Vector3(0.8f, 1f, 2.4f), "read the sign", "Behind it there are only trees. Give it time."); // CLAUDE WROTE THIS: a placeholder
            Park.TreesAt(things, new Vector3(31.5f, 0f, 26f), new Vector3(33.8f, 0f, 31.2f), new Vector3(36.4f, 0f, 27.6f), new Vector3(30.8f, 0f, 36.5f), new Vector3(34.5f, 0f, 41f), new Vector3(31f, 0f, 47f), new Vector3(33f, 0f, 20f), new Vector3(36f, 0f, 53f));

            foreach (Transform part in new[] { ground, things, fences }) SceneMerger.Merge(part);
        }

        static void Road(Transform ground, float west, float east, float south, float north, bool alongX)
        {
            float wide = east - west, deep = north - south, run = alongX ? wide : deep, across = alongX ? deep : wide;
            var middle = new Vector3((west + east) / 2f, 0f, (south + north) / 2f);
            Put("Road", ground, Sheet(run, across, 0f, VenueSetup.Tiles(run, across, 3.2f)), Painted("Asphalt", Color.white, 0.42f), middle, new Vector3(90f, alongX ? 0f : 90f, 0f));
            Block("Road block", ground, middle + Vector3.down * 0.25f, new Vector3(wide, 0.5f, deep));
        }

        public static void Pave(Transform ground, float west, float east, float south, float north)
        {
            float wide = east - west, deep = north - south;
            var middle = new Vector3((west + east) / 2f, Step, (south + north) / 2f);
            Put("Pavement", ground, Sheet(wide, deep, 0f, VenueSetup.Tiles(wide, deep, 2.4f)), Painted("Pavement", Color.white, 0.3f), middle, new Vector3(90f, 0f, 0f));
            Block("Pavement block", ground, middle + Vector3.down * 0.25f, new Vector3(wide, 0.5f, deep));
        }

        // Kerb stones, none of them quite straight.
        public static void KerbX(Transform ground, float west, float east, float z, int seed) => Kerb(ground, new Vector3(west, 0f, z), east - west, 0f, seed);

        static void KerbZ(Transform ground, float x, float south, float north, int seed) => Kerb(ground, new Vector3(x, 0f, south), north - south, -90f, seed);

        static void Kerb(Transform ground, Vector3 from, float length, float turn, int seed)
        {
            Transform row = Group("Kerb row", ground, from, turn);
            int count = Mathf.Max(1, Mathf.RoundToInt(length / 2.6f));
            float each = length / count;
            for (int i = 0; i < count; i++)
                Put("Kerb", row, Box(new Vector3(each - 0.05f, Step + 0.015f, 0.16f), 0.012f, seed + i % 9, 0.8f), Surface("Kerb", "Concrete", new Color(0.62f, 0.58f, 0.62f), 0.2f), new Vector3((i + 0.5f) * each, 0f, 0f));
        }

        // A corner of Bethel Avenue and the other street.
        static void SignPost(Transform things, Vector3 foot, string other)
        {
            Bar("Pole", things, Steel, foot, foot + Vector3.up * 2.95f, 0.035f);
            StreetSign(things, other, foot + Vector3.up * 2.55f, 0f);
            StreetSign(things, "Sign_Bethel", foot + Vector3.up * 2.8f, 90f);
        }
    }
}
