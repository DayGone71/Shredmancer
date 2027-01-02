using Shredmancer.Room;
using UnityEngine;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.StreetSetup;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // The buildings that stand by themselves, from outside. Each one is a piece of CityMap, and its rules are there:
    // metres from the middle of its front edge, the front is at -Z, and nothing sticks out of its footprint.

    // Walls you can walk around.
    static class House4
    {
        static Material Stone => Surface("Cornice", "Concrete", new Color(0.40f, 0.36f, 0.42f), 0.15f);

        // front: how far back from the anchor the front wall is.
        public static void Walls(Transform piece, float front, float wide, float deep, float height, Material wall, float tile, int seed)
        {
            float middle = height / 2f - Step, back = front + deep;
            Side(new Vector3(0f, middle, front), wide, 0f);
            Side(new Vector3(0f, middle, back), wide, 180f);
            Side(new Vector3(-wide / 2f, middle, front + deep / 2f), deep, 90f);
            Side(new Vector3(wide / 2f, middle, front + deep / 2f), deep, -90f);
            VenueSetup.Closed(Put("Roof", piece, Sheet(wide, deep, 0f, VenueSetup.Tiles(wide, deep, 2.4f)), Stone, new Vector3(0f, height - 0.5f, front + deep / 2f), new Vector3(90f, 0f, 0f)));
            Block("Building block", piece, new Vector3(0f, middle, front + deep / 2f), new Vector3(wide, height, deep));
            Rim(piece, front, wide, deep, height - 0.35f, 0.3f, 0.2f, Stone, seed);

            void Side(Vector3 place, float length, float turn) =>
                VenueSetup.Closed(Put("Wall", piece, Sheet(length, height, 0f, VenueSetup.Tiles(length, height, tile)), wall, place, new Vector3(0f, turn, 0f)));
        }

        // A band all the way around.
        public static void Rim(Transform piece, float front, float wide, float deep, float y, float tall, float thick, Material material, int seed)
        {
            foreach (float z in new[] { front, front + deep }) Put("Rim", piece, Box(new Vector3(wide + thick, tall, thick), 0.015f, seed, 0.9f), material, new Vector3(0f, y, z));
            foreach (float x in new[] { -wide / 2f, wide / 2f }) Put("Rim", piece, Box(new Vector3(thick, tall, deep), 0.015f, seed + 1, 0.9f), material, new Vector3(x, y, front + deep / 2f));
        }

        public static void Paving(Transform piece, float west, float east, float south, float north)
        {
            float wide = east - west, deep = north - south;
            var middle = new Vector3((west + east) / 2f, 0f, (south + north) / 2f);
            Put("Paving", piece, Sheet(wide, deep, 0f, VenueSetup.Tiles(wide, deep, 2.4f)), Painted("Pavement", Color.white, 0.3f), middle, new Vector3(90f, 0f, 0f));
            Block("Paving block", piece, middle + Vector3.down * 0.25f, new Vector3(wide, 0.5f, deep));
        }
    }

    // At the end of Bethel Avenue, so you see the lion from 28th Street.
    public static class LionsDen
    {
        const float Front = 2.6f, Wide = 12.8f, Deep = 15f, Height = 7.4f;

        public static void Build(Transform den, Transform spots)
        {
            House4.Paving(den, -6.8f, 6.8f, 0f, Front);
            Material brick = VenueKit.Painted("Brick", new Color(0.95f, 0.86f, 0.95f), 0.16f, "Street Brick The Lions Den"), stone = Surface("Kerb", "Concrete", new Color(0.62f, 0.58f, 0.62f), 0.2f);
            House4.Walls(den, Front, Wide, Deep, Height, brick, 2.4f, 2300);
            foreach (float x in new[] { -6.2f, -2.1f, 2.1f, 6.2f }) // it used to be something grander
            {
                Put("Pillar", den, Box(new Vector3(0.42f, 6.3f, 0.3f), 0.02f, 2310, 0.9f), stone, new Vector3(x, 0f, Front - 0.08f));
                Put("Pillar top", den, Box(new Vector3(0.62f, 0.24f, 0.44f), 0.02f, 2311, 0.9f), stone, new Vector3(x, 6.3f, Front - 0.1f));
            }
            Transform face = Group("Front", den, new Vector3(0f, 0f, Front));
            Transform door = Door(face, 0f, new Color(0.62f, 0.5f, 0.5f), "Venue Door", 220, 1.3f);
            Marker(spots, "Club Door", door);

            Transform sign = Put("Neon Lion", face, Sheet(5.6f, 2.8f, 0f, Whole), VenueKit.Lit("NeonLion", Color.white * 1.1f), new Vector3(0f, 4.25f, -0.42f), new Vector3(0f, 0f, 1f));
            NoShadow(sign);
            foreach (float x in new[] { -1.9f, 1.9f }) Bar("Sign arm", face, Steel, new Vector3(x, 5.2f, 0f), new Vector3(x, 5.2f, -0.41f), 0.03f);
            Flicker(Lamp("Lion light", face, new Vector3(0f, 3.2f, -2f), new Color(1f, 0.30f, 0.16f), 2.3f, 10f), sign, 0.1f, 7f, 0.15f);
            foreach (float x in new[] { -4.15f, 4.15f }) Window(face, new Vector3(x, 3.75f, 0f), x < 0f ? 2 : 3, x < 0f ? 2320 : 2324);

            string[] posters = { "IronProphet", "SlowEnd", "FourfoldFury", "Bonglords", "VelvetVenom", "Skyforge" };
            for (int i = 0; i < 6; i++)
                Hang("Poster_" + posters[i], face, 0.78f, 1.10f, new Vector3(i < 4 ? -2.85f - i * 0.86f : 2.85f + (i - 4) * 0.86f, 1.5f + 0.14f * Random(230, i), -0.015f - 0.004f * (i % 2)), 0f, 9f * (Random(231, i) - 0.5f), 0.05f);
            Transform board = Group("Tonight", face, new Vector3(1.75f, 0f, -1.1f));
            board.localRotation = Quaternion.Euler(12f, 14f, 0f);
            Put("Frame", board, Box(new Vector3(0.72f, 0.98f, 0.03f), 0.006f, 240, 0.6f), HouseKit.Dark, Vector3.zero, default, true);
            Hang("Board_Tonight", board, 0.64f, 0.87f, new Vector3(0f, 0.49f, -0.022f), 0f, 0f, 0f);
            Put("Permit", face, Sheet(0.32f, 0.43f, 0.01f, Whole), VenueKit.Print("Permit"), new Vector3(1.15f, 1.75f, -0.02f), new Vector3(0f, 0f, -2f));

            foreach (float side in new[] { -1f, 1f }) Lion(den, new Vector3(side * 2.9f, 0f, 1.25f), side, stone);
            Read(spots, den, new Vector3(-2.9f, 0.9f, 1.25f), new Vector3(0.9f, 1.8f, 1.1f), "pet the lion", "Its nose is worn smooth. Everybody does this before a show."); // CLAUDE WROTE THIS: a placeholder
            Read(spots, den, new Vector3(2.9f, 0.9f, 1.25f), new Vector3(0.9f, 1.8f, 1.1f), "pet the other lion", "This one's nose is fine. Nobody trusts this one."); // CLAUDE WROTE THIS: a placeholder

            // The gaps beside the building, and the side towards the field.
            foreach (float side in new[] { -1f, 1f })
                Put("Side gate", den, Box(new Vector3(0.42f, 2.3f, 0.08f), 0.004f, 2340, 0.5f), Steel, new Vector3(side * 6.6f, 0f, Front + 0.1f), default, true);
            HouseYard.FenceLine(den, new Vector3(-6.68f, 0f, 0f), new Vector3(-6.68f, 0f, Front), 2350);

            Transform trash = Group("Bin", den, new Vector3(5.9f, 0f, 1.9f));
            Put("Can", trash, Turned(new[] { new Vector2(0f, 0.01f), new Vector2(0.23f, 0f), new Vector2(0.29f, 0.8f), new Vector2(0.31f, 0.8f), new Vector2(0.31f, 0.84f), new Vector2(0.27f, 0.84f), new Vector2(0.22f, 0.05f), new Vector2(0f, 0.05f) }, 20, 0.03f, 2345), Steel, Vector3.zero, default, true);

            // Todd, whose wall this is. He's made when the scene opens.
            Customers.PutTodd(Group("Todd's wall", spots, den.TransformPoint(new Vector3(5.1f, 0f, Front - 0.3f)), den.eulerAngles.y + 180f), spots, den.parent);
        }

        // Sitting up, by somebody who had never seen one. side: -1 or 1, they look at each other a little.
        static void Lion(Transform den, Vector3 foot, float side, Material stone)
        {
            Transform lion = Group("Stone lion", den, foot, side * 12f);
            Put("Plinth", lion, Box(new Vector3(0.7f, 0.5f, 0.95f), 0.02f, 2360, 0.9f), stone, Vector3.zero, default, true);
            Put("Haunches", lion, Cushion(new Vector3(0.58f, 0.5f, 0.55f), 1.2f, 0.04f, 2361, 0.5f), stone, new Vector3(0f, 0.48f, 0.16f));
            Put("Chest", lion, Cushion(new Vector3(0.46f, 0.85f, 0.42f), 1.2f, 0.04f, 2362, 0.5f), stone, new Vector3(0f, 0.55f, -0.06f), new Vector3(8f, 0f, 0f));
            Put("Mane", lion, Cushion(new Vector3(0.68f, 0.7f, 0.36f), 1.1f, 0.12f, 2363, 0.5f), stone, new Vector3(0f, 1.1f, -0.1f));
            Put("Face", lion, Cushion(new Vector3(0.4f, 0.42f, 0.34f), 1.3f, 0.04f, 2364, 0.5f), stone, new Vector3(0f, 1.23f, -0.27f));
            Put("Muzzle", lion, Cushion(new Vector3(0.24f, 0.18f, 0.2f), 1.3f, 0.03f, 2365, 0.5f), stone, new Vector3(0f, 1.25f, -0.44f));
            Put("Nose", lion, Cushion(new Vector3(0.1f, 0.06f, 0.06f), 1f, 0f, 1, 0.5f), side < 0f ? Plain("Brass", new Color(0.7f, 0.52f, 0.22f), 0.6f, 0.7f) : stone, new Vector3(0f, 1.38f, -0.53f));
            Material eye = Plain("Lion Eye", new Color(0.08f, 0.07f, 0.08f), 0.4f);
            foreach (float s in new[] { -1f, 1f })
            {
                Put("Eye", lion, Cushion(Vector3.one * (s * side < 0f ? 0.06f : 0.045f), 1f, 0f, 1, 0.5f), eye, new Vector3(s * 0.1f, 1.46f, -0.42f));
                Put("Ear", lion, Cushion(new Vector3(0.14f, 0.16f, 0.08f), 1f, 0f, 1, 0.5f), stone, new Vector3(s * 0.22f, 1.68f, -0.14f));
                Put("Leg", lion, Cushion(new Vector3(0.15f, 0.62f, 0.17f), 1.4f, 0.02f, 2366, 0.5f), stone, new Vector3(s * 0.14f, 0.49f, -0.26f));
                Put("Paw", lion, Cushion(new Vector3(0.19f, 0.12f, 0.27f), 1.4f, 0.02f, 2367, 0.5f), stone, new Vector3(s * 0.15f, 0.49f, -0.33f));
            }
        }
    }

    // On the corner of Bethel Avenue and 29th Street. Its front is CoffeeShop.BuildFront, the same as when it was under the flat.
    public static class CoffeeCorner
    {
        const float Front = 1.9f, Wide = 8f, Deep = 8.8f, Height = 4.9f;

        public static void Build(Transform shop, Transform spots)
        {
            House4.Paving(shop, -Wide / 2f, Wide / 2f, 0f, Front + Deep);
            Material brick = VenueKit.Painted("Brick", new Color(1.18f, 1.06f, 0.92f), 0.16f, "Street Brick Coffee"), teal = Surface("Coffee Trim", "Enamel", new Color(0.20f, 0.40f, 0.38f), 0.3f);
            House4.Walls(shop, Front, Wide - 0.3f, Deep - 0.15f, Height, brick, 2.4f, 2400);
            House4.Rim(shop, Front, Wide - 0.3f, Deep - 0.15f, 3.2f, 0.14f, 0.14f, teal, 2404);

            const float middle = -3.65f; // of the front, in its own measure
            Transform face = Group("Front", shop, new Vector3(-middle, 0f, Front));
            Marker(spots, "Coffee Door", Door(face, CoffeeShop.BuildFront(face).x, new Color(0.35f, 0.62f, 0.58f), "Coffee Door Paint", 440));
            Read(spots, face, new Vector3(-3.05f, 0.5f, -1.0f), new Vector3(0.8f, 0.9f, 0.5f), "read the board", "It has a point."); // CLAUDE WROTE THIS: a placeholder

            // The side on 29th Street. What's painted in the window is the counter inside.
            Transform side = Group("Side", shop, new Vector3(-(Wide - 0.3f) / 2f, 0f, Front + Deep / 2f), 90f);
            foreach (float x in new[] { -2.1f, 1.5f })
            {
                NoShadow(Put("Side window", side, Sheet(2.45f, 1.63f, 0f, Whole), Coffee.Lit("CoffeeWindow", 0.95f), new Vector3(x, 1.5f, -0.03f)));
                foreach (float y in new[] { 0.6f, 2.28f }) Put("Side window frame", side, Box(new Vector3(2.65f, 0.1f, 0.12f), 0.008f, 2410, 0.7f), HouseKit.Dark, new Vector3(x, y, -0.05f));
                foreach (float dx in new[] { -1.28f, 0f, 1.28f }) Put("Side window frame", side, Box(new Vector3(dx == 0f ? 0.05f : 0.1f, 1.7f, 0.1f), 0.006f, 2412, 0.7f), HouseKit.Dark, new Vector3(x + dx, 0.66f, -0.045f));
            }

            // A table outside, for one.
            Transform table = Group("Table", shop, new Vector3(-2.9f, 0f, 1.0f));
            Put("Top", table, Turned(new[] { new Vector2(0f, 0.70f), new Vector2(0.34f, 0.70f), new Vector2(0.34f, 0.73f), new Vector2(0f, 0.735f) }, 18, 0f, 2420), HouseKit.Dark, Vector3.zero);
            Bar("Leg", table, Steel, Vector3.zero, Vector3.up * 0.7f, 0.03f);
            Put("Foot", table, Turned(new[] { new Vector2(0.24f, 0f), new Vector2(0.2f, 0.03f), new Vector2(0f, 0.04f) }, 14, 0f, 2421), Steel, Vector3.zero);
            Block("Table block", table, new Vector3(0f, 0.37f, 0f), new Vector3(0.6f, 0.74f, 0.6f));
            Transform stool = Group("Stool", shop, new Vector3(-2.15f, 0f, 1.1f));
            Put("Seat", stool, Turned(new[] { new Vector2(0f, 0.42f), new Vector2(0.17f, 0.42f), new Vector2(0.17f, 0.46f), new Vector2(0f, 0.465f) }, 14, 0f, 2422), teal, Vector3.zero);
            for (int i = 0; i < 3; i++) Bar("Leg", stool, Steel, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0.18f, 0f, 0f), Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0.1f, 0.42f, 0f), 0.013f);
            Block("Stool block", stool, new Vector3(0f, 0.23f, 0f), new Vector3(0.3f, 0.46f, 0.3f));

            // A cup on the roof, as big as a person.
            Transform cup = Group("Roof cup", shop, new Vector3(0f, Height - 0.05f, Front + 1.4f), 24f);
            Material china = Plain("China", new Color(0.86f, 0.82f, 0.72f), 0.5f);
            Put("Saucer", cup, Turned(new[] { new Vector2(0f, 0.05f), new Vector2(0.6f, 0.05f), new Vector2(1.15f, 0.24f), new Vector2(1.15f, 0.29f), new Vector2(0f, 0.16f) }, 26, 0.02f, 2430), china, Vector3.zero);
            Put("Cup", cup, Turned(new[] { new Vector2(0f, 0.14f), new Vector2(0.42f, 0.14f), new Vector2(0.72f, 0.6f), new Vector2(0.82f, 1.3f), new Vector2(0.76f, 1.3f), new Vector2(0.72f, 1.16f), new Vector2(0f, 1.16f) }, 26, 0.02f, 2431), china, Vector3.zero);
            var ear = new Vector3[11];
            for (int i = 0; i < ear.Length; i++) ear[i] = new Vector3(0.72f + 0.42f * Mathf.Sin(Mathf.PI * i / 10f), 0.45f + 0.065f * i, 0f);
            Put("Ear", cup, Cable(ear, 0.07f), china, Vector3.zero);
        }

        static readonly PictureFolder Coffee = new PictureFolder("Assets/Coffee/");
    }

    // A parking lot with a burger place in it. You can walk all the way around, the way the cars go.
    public static class AnimalKingdom
    {
        const float LotSide = 16.45f, LotDeep = 26f, Front = 10f, Wide = 16f, Deep = 11f, Height = 3.9f;

        public const string Break = "Smoke break";

        static Material Red => Surface("Kingdom Red", "Enamel", new Color(0.62f, 0.07f, 0.06f), 0.35f);
        static Material Cream => Surface("Kingdom Cream", "Enamel", new Color(0.92f, 0.80f, 0.58f), 0.25f);

        public static void Build(Transform kingdom, Transform spots)
        {
            BuildLot(Group("Lot", kingdom, Vector3.zero));
            Transform house = Group("Building", kingdom, Vector3.zero);
            House4.Walls(house, Front, Wide, Deep, Height, VenueKit.Painted("Brick", new Color(1.25f, 0.85f, 0.78f), 0.16f, "Street Brick Animal Kingdom"), 2.4f, 2500);
            House4.Rim(house, Front, Wide, Deep, Height - 0.9f, 1.3f, 0.7f, Red, 2504);    // the red hat every burger place has
            House4.Rim(house, Front, Wide, Deep, Height - 0.72f, 0.16f, 0.76f, Cream, 2506);

            Transform face = Group("Front", kingdom, new Vector3(0f, 0f, Front));
            Material glow = StreetSetup.Lit("KingdomWindow", Color.white * 0.9f);
            foreach (float x in new[] { -6.1f, 2.1f, 5.6f }) Pane(face, x, glow);
            Transform left = Group("Left", kingdom, new Vector3(-Wide / 2f, 0f, Front + 3f), 90f);
            Pane(left, 0f, glow);
            Door(face, -2f, new Color(0.85f, 0.3f, 0.25f), "Kingdom Door", 620, 1.2f);
            Transform sign = Group("Sign", face, new Vector3(0f, Height + 0.1f, 0f));
            Put("Sign box", sign, Box(new Vector3(7.1f, 2.28f, 0.3f), 0.01f, 625, 0.9f), Black, new Vector3(0f, 0.25f, 0f));
            NoShadow(Put("Sign", sign, Sheet(7f, 2.19f, 0f, Whole), StreetSetup.Lit("Sign_AnimalKingdom", Color.white * 0.85f), new Vector3(0f, 1.39f, -0.17f)));
            foreach (float x in new[] { -2.6f, 2.6f }) Bar("Sign leg", sign, Steel, new Vector3(x, -0.6f, 0.1f), new Vector3(x, 0.4f, 0.1f), 0.06f);
            Note("Note_Help", face, 0.42f, 0.56f, new Vector3(-0.95f, 1.5f, -0.02f), 3f);
            Lamp("Kingdom light", face, new Vector3(0f, 2.7f, -2.2f), new Color(1f, 0.18f, 0.12f), 2.1f, 10f);
            Read(spots, face, new Vector3(-2f, 1.1f, -0.2f), new Vector3(1.3f, 2.1f, 0.9f), "go in to work", "You know what's in there. You know what it smells like.");
            Read(spots, face, new Vector3(-0.95f, 1.5f, -0.1f), new Vector3(0.6f, 0.7f, 0.5f), "read the note", "It's your handwriting.");

            Transform trash = Group("Trash can", kingdom, new Vector3(-4f, 0f, Front - 0.6f));
            Put("Can", trash, Turned(new[] { new Vector2(0f, 0.01f), new Vector2(0.23f, 0f), new Vector2(0.29f, 0.8f), new Vector2(0.31f, 0.8f), new Vector2(0.31f, 0.84f), new Vector2(0.27f, 0.84f), new Vector2(0.22f, 0.05f), new Vector2(0f, 0.05f) }, 20, 0.03f, 630), Plain("Trash Can", new Color(0.32f, 0.34f, 0.35f), 0.5f, 0.6f), Vector3.zero, default, true);
            Put("Rubbish", trash, Cushion(new Vector3(0.5f, 0.4f, 0.5f), 1.3f, 0.2f, 631, 0.5f), Black, new Vector3(0f, 0.6f, 0f));
            Read(spots, trash, new Vector3(0f, 0.4f, 0f), new Vector3(0.8f, 1f, 0.8f), "look under the trash can", "Something rolled under here. Your fingers don't quite reach.");

            // Where Vargoth smokes, between the window and the door.
            Group(Break, spots, kingdom.TransformPoint(new Vector3(-3.1f, 0.1f, Front - 0.27f)), 180f);

            BuildCrown(Group("Crown", kingdom, new Vector3(-5.6f, Height + 0.1f, Front + 2.4f)));
            BuildDriveThrough(Group("Drive-through", kingdom, Vector3.zero), spots);
            BuildPole(Group("Tall sign", kingdom, new Vector3(-13.4f, 0f, 2.7f), 35f));
            BuildBack(Group("Out back", kingdom, Vector3.zero));
        }

        static void Pane(Transform face, float x, Material glow)
        {
            NoShadow(Put("Window", face, Sheet(2.9f, 1.7f, 0f, Whole), glow, new Vector3(x, 1.6f, -0.03f)));
            foreach (float y in new[] { 0.7f, 2.4f }) Put("Window frame", face, Box(new Vector3(3.1f, 0.1f, 0.14f), 0.01f, 2510, 0.7f), Cream, new Vector3(x, y, -0.05f));
            foreach (float dx in new[] { -1.5f, 0f, 1.5f }) Put("Window frame", face, Box(new Vector3(0.08f, 1.75f, 0.12f), 0.01f, 2512, 0.7f), Cream, new Vector3(x + dx, 0.7f, -0.05f));
        }

        static void BuildLot(Transform lot)
        {
            Put("Asphalt", lot, Sheet(LotSide * 2f, LotDeep, 0f, VenueSetup.Tiles(LotSide * 2f, LotDeep, 3.2f)), Painted("Asphalt", Color.white, 0.42f), new Vector3(0f, 0f, LotDeep / 2f), new Vector3(90f, 0f, 0f));
            Block("Lot block", lot, new Vector3(0f, -0.25f, LotDeep / 2f), new Vector3(LotSide * 2f, 0.5f, LotDeep));
            Put("Step", lot, Box(new Vector3(Wide, 0.1f, 1.5f), 0.01f, 2520, 0.9f), Surface("Kerb", "Concrete", new Color(0.62f, 0.58f, 0.62f), 0.2f), new Vector3(0f, 0f, Front - 0.72f), default, true);

            Material paint = Surface("Street Paint", "Enamel", new Color(0.66f, 0.64f, 0.58f), 0.15f), stop = Surface("Cornice", "Concrete", new Color(0.40f, 0.36f, 0.42f), 0.15f);
            foreach (float side in new[] { -1f, 1f }) // places to park on both sides of the way in
                for (int i = 0; i <= 3; i++)
                {
                    float x = side * (3.2f + i * 2.7f);
                    Put("Line", lot, Sheet(0.1f, 4.6f, 0f, Whole), paint, new Vector3(x, 0.006f, 2.9f), new Vector3(90f, 2f * (Random(2521, i) - 0.5f), 0f));
                    if (i < 3) Put("Wheel stop", lot, Box(new Vector3(1.7f, 0.13f, 0.17f), 0.015f, 2522 + i, 0.6f), stop, new Vector3(x + side * 1.35f, 0f, 0.75f), new Vector3(0f, 5f * (Random(2523, i) - 0.5f), 0f));
                }
            HouseYard.FenceLine(lot, new Vector3(-LotSide + 0.15f, 0f, 0.1f), new Vector3(-LotSide + 0.15f, 0f, LotDeep - 0.2f), 2530);
            HouseYard.FenceLine(lot, new Vector3(-LotSide + 0.15f, 0f, LotDeep - 0.2f), new Vector3(LotSide - 0.15f, 0f, LotDeep - 0.2f), 2700);
            HouseYard.FenceLine(lot, new Vector3(LotSide - 0.15f, 0f, LotDeep - 0.2f), new Vector3(LotSide - 0.15f, 0f, 0.1f), 2900);
            Streetlight(lot, new Vector3(13.4f, 0f, 6.4f), 1f, 2540, -90f, false);
        }

        // Five points, one of them bent.
        static void BuildCrown(Transform crown)
        {
            Material gold = Plain("Kingdom Gold", new Color(0.86f, 0.62f, 0.16f), 0.5f, 0.3f);
            Put("Band", crown, Turned(new[] { new Vector2(1.5f, 0f), new Vector2(1.62f, 0.05f), new Vector2(1.66f, 1.1f), new Vector2(1.5f, 1.1f), new Vector2(1.4f, 0.1f) }, 24, 0.02f, 2550), gold, Vector3.zero);
            for (int i = 0; i < 7; i++)
            {
                Transform point = Group("Point", crown, Quaternion.Euler(0f, i * 360f / 7f, 0f) * new Vector3(0f, 1f, -1.55f), i * 360f / 7f);
                point.localRotation *= Quaternion.Euler(i == 1 ? -38f : -6f, 0f, i == 1 ? 14f : 0f);
                Put("Spike", point, Turned(new[] { new Vector2(0.44f, 0f), new Vector2(0.06f, 1.25f), new Vector2(0f, 1.27f) }, 8, 0.02f, 2551 + i), gold, Vector3.zero);
                Put("Ball", point, Cushion(Vector3.one * 0.3f, 1f, 0.02f, 2560, 0.5f), Red, new Vector3(0f, 1.15f, 0f));
            }
        }

        // On the right: first you order, then you pay, then you drive off and think about it.
        static void BuildDriveThrough(Transform lane, Transform spots)
        {
            Material paint = Surface("Street Paint", "Enamel", new Color(0.66f, 0.64f, 0.58f), 0.15f);
            for (int i = 0; i < 7; i++) Put("Line", lane, Sheet(0.1f, 1.5f, 0f, Whole), paint, new Vector3(12.6f, 0.006f, 8.8f + i * 2.3f), new Vector3(90f, 2f * (Random(2570, i) - 0.5f), 0f));
            for (int i = 0; i < 2; i++) // arrows, towards the street
            {
                Transform arrow = Group("Arrow", lane, new Vector3(10.6f, 0.007f, 11.5f + i * 7f));
                Put("Shaft", arrow, Sheet(0.16f, 1.2f, 0f, Whole), paint, Vector3.zero, new Vector3(90f, 0f, 0f));
                foreach (float s in new[] { -1f, 1f }) Put("Head", arrow, Sheet(0.16f, 0.7f, 0f, Whole), paint, new Vector3(s * 0.2f, 0.001f, -0.42f), new Vector3(90f, s * 42f, 0f));
            }

            Transform board = Group("Order here", lane, new Vector3(8.9f, 0f, 20f), 180f); // you see it coming around the back
            Put("Case", board, Box(new Vector3(1.7f, 1.95f, 0.24f), 0.01f, 2571, 0.8f), Black, new Vector3(0f, 0.75f, 0.14f));
            NoShadow(Put("Menu", board, Sheet(1.55f, 1.8f, 0f, Whole), StreetSetup.Lit("Board_Kingdom", Color.white * 0.8f), new Vector3(0f, 1.72f, 0.01f)));
            foreach (float x in new[] { -0.6f, 0.6f }) Bar("Leg", board, Steel, new Vector3(x, 0f, 0.14f), new Vector3(x, 0.8f, 0.14f), 0.05f);
            Block("Board block", board, new Vector3(0f, 1.3f, 0.14f), new Vector3(1.7f, 2.6f, 0.3f));

            Transform mouth = Group("Speaker", lane, new Vector3(10.05f, 0f, 20.3f), 180f); // it has a face
            Bar("Post", mouth, Steel, Vector3.zero, Vector3.up * 0.95f, 0.05f);
            Put("Head", mouth, Cushion(new Vector3(0.5f, 0.52f, 0.34f), 2.2f, 0.03f, 2572, 0.5f), Red, new Vector3(0f, 0.9f, 0f), default, true);
            Put("Mouth", mouth, Cushion(new Vector3(0.3f, 0.17f, 0.08f), 1.2f, 0.02f, 2573, 0.5f), Black, new Vector3(0f, 0.97f, -0.15f));
            foreach (float s in new[] { -1f, 1f })
            {
                Put("Eye", mouth, Cushion(Vector3.one * 0.12f, 1f, 0f, 1, 0.5f), Cream, new Vector3(s * 0.11f, 1.2f, -0.13f));
                Put("Pupil", mouth, Cushion(Vector3.one * 0.05f, 1f, 0f, 1, 0.5f), Black, new Vector3(s * 0.11f + 0.02f, 1.22f + s * 0.02f, -0.19f));
                Put("Tooth", mouth, Box(new Vector3(0.035f, 0.05f, 0.02f), 0f, 1, 0.5f), Cream, new Vector3(s * 0.05f, 1.06f, -0.19f));
            }
            Read(spots, mouth, new Vector3(0f, 1.1f, -0.1f), new Vector3(0.8f, 1f, 0.8f), "order something", "It breathes in. It doesn't breathe out."); // CLAUDE WROTE THIS: a placeholder

            Transform window = Group("Pick up", lane, new Vector3(Wide / 2f, 0f, Front + 3.4f), -90f);
            NoShadow(Put("Window", window, Sheet(1.5f, 1.2f, 0f, Whole), StreetSetup.Lit("KingdomWindow", Color.white * 0.9f), new Vector3(0f, 1.55f, -0.03f)));
            foreach (float y in new[] { 0.9f, 2.15f }) Put("Window frame", window, Box(new Vector3(1.75f, 0.1f, y < 1f ? 0.4f : 0.14f), 0.01f, 2580, 0.7f), Cream, new Vector3(0f, y, y < 1f ? -0.2f : -0.05f));
            foreach (float x in new[] { -0.8f, 0.8f }) Put("Window frame", window, Box(new Vector3(0.1f, 1.25f, 0.12f), 0.01f, 2581, 0.7f), Cream, new Vector3(x, 0.95f, -0.05f));

            Transform way = Group("Way in", lane, new Vector3(-9.6f, 0f, 8.3f)); // cars go around the left side and the back
            Bar("Post", way, Steel, Vector3.zero, Vector3.up * 1.5f, 0.045f);
            Put("Back", way, Box(new Vector3(1.7f, 0.46f, 0.05f), 0.004f, 2585, 0.6f), Black, new Vector3(0f, 1.3f, 0.035f));
            NoShadow(Put("Sign", way, Sheet(1.64f, 0.41f, 0f, Whole), StreetSetup.Lit("Sign_DriveThru", Color.white * 0.75f), new Vector3(0f, 1.53f, -0.01f)));
            Block("Post block", way, Vector3.up, new Vector3(0.14f, 2f, 0.14f));
        }

        // You see it over the Coffee Shop from Bethel Avenue.
        static void BuildPole(Transform pole)
        {
            foreach (float x in new[] { -0.9f, 0.9f }) Put("Post", pole, Box(new Vector3(0.22f, 8.3f, 0.22f), 0.01f, 2590, 0.9f), Steel, new Vector3(x, 0f, 0f), default, true);
            Put("Box", pole, Box(new Vector3(5f, 1.72f, 0.4f), 0.01f, 2591, 0.9f), Black, new Vector3(0f, 8f, 0f));
            Material sign = StreetSetup.Lit("Sign_AnimalKingdom", Color.white * 0.85f);
            NoShadow(Put("Sign", pole, Sheet(4.9f, 1.53f, 0f, Whole), sign, new Vector3(0f, 8.86f, -0.215f)));
            NoShadow(Put("Sign", pole, Sheet(4.9f, 1.53f, 0f, Whole), sign, new Vector3(0f, 8.86f, 0.215f), new Vector3(0f, 180f, 0f)));
        }

        static void BuildBack(Transform back)
        {
            Transform dumpster = Group("Dumpster", back, new Vector3(-3.6f, 0f, 24.6f), 3f);
            Material green = Surface("Dumpster", "Enamel", new Color(0.16f, 0.27f, 0.22f), 0.25f);
            Put("Body", dumpster, Box(new Vector3(2.4f, 1.25f, 1.2f), 0.02f, 2595, 0.9f), green, Vector3.zero, default, true);
            Put("Lid", dumpster, Box(new Vector3(1.18f, 0.05f, 1.25f), 0.01f, 2596, 0.9f), Black, new Vector3(-0.61f, 1.26f, 0f));
            Put("Lid", dumpster, Box(new Vector3(1.18f, 0.05f, 1.25f), 0.01f, 2597, 0.9f), Black, new Vector3(0.61f, 1.34f, 0.1f), new Vector3(-9f, 0f, 0f));
            Put("Bag", back, Cushion(new Vector3(0.7f, 0.5f, 0.6f), 1.4f, 0.18f, 2598, 0.5f), Black, new Vector3(-1.8f, 0f, 24.7f));
            Transform door = Group("Back wall", back, new Vector3(0f, 0f, Front + Deep), 180f);
            Door(door, 2.5f, new Color(0.45f, 0.42f, 0.44f), "Kingdom Back Door", 2599);
        }
    }

    // Room for a place that isn't here yet.
    public static class EmptyLot
    {
        public static void Build(Transform lot, Transform spots)
        {
            const float Half = 8.7f, Deep = 9f;
            Put("Gravel", lot, Sheet(Half * 2f, Deep, 0f, VenueSetup.Tiles(Half * 2f, Deep, 2.2f)), HouseKit.Paint("Gravel", 0.1f), new Vector3(0f, 0f, Deep / 2f), new Vector3(90f, 0f, 0f));
            Block("Lot block", lot, new Vector3(0f, -0.25f, Deep / 2f), new Vector3(Half * 2f, 0.5f, Deep));
            HouseYard.FenceLine(lot, new Vector3(-Half + 0.15f, 0f, 0.1f), new Vector3(-Half + 0.15f, 0f, Deep), 2600);

            Transform sign = Group("For lease", lot, new Vector3(1.5f, 0f, 1.6f), -6f);
            foreach (float x in new[] { -0.95f, 0.95f }) Put("Post", sign, Box(new Vector3(0.1f, 2.3f, 0.1f), 0.01f, 2610, 0.8f), HouseKit.Dark, new Vector3(x, 0f, 0.06f));
            Put("Back", sign, Box(new Vector3(2.1f, 1.48f, 0.04f), 0.006f, 2611, 0.8f), HouseKit.Dark, new Vector3(0f, 0.8f, 0.02f));
            Put("Sign", sign, Sheet(2f, 1.4f, 0f, Whole), StreetSetup.Print("Sign_ForLease"), new Vector3(0f, 1.54f, -0.006f));
            Block("Sign block", sign, new Vector3(0f, 1.2f, 0.05f), new Vector3(2.1f, 2.4f, 0.2f));
            for (int i = 0; i < 3; i++)
                Put("Pallet", lot, Box(new Vector3(1.2f, 0.13f, 1f), 0.02f, 2612 + i, 0.8f), HouseKit.Fence, new Vector3(-6.6f, i * 0.14f, 7.4f), new Vector3(0f, 7f * i, 0f), i == 2);
            Block("Pallet block", lot, new Vector3(-6.6f, 0.25f, 7.4f), new Vector3(1.3f, 0.5f, 1.1f));
        }
    }

    // Behind 28th Street. Somebody poured a floor and went home.
    public static class BowlingLot
    {
        public static void Build(Transform lot, Transform spots)
        {
            const float Half = 20f, Deep = 20f;
            Put("Gravel", lot, Sheet(Half * 2f, Deep, 0f, VenueSetup.Tiles(Half * 2f, Deep, 2.2f)), HouseKit.Paint("Gravel", 0.1f), new Vector3(0f, 0f, Deep / 2f), new Vector3(90f, 0f, 0f));
            Block("Lot block", lot, new Vector3(0f, -0.25f, Deep / 2f), new Vector3(Half * 2f, 0.5f, Deep));
            HouseYard.FenceLine(lot, new Vector3(-Half + 0.15f, 0f, 0.1f), new Vector3(-Half + 0.15f, 0f, Deep - 0.2f), 3000);
            HouseYard.FenceLine(lot, new Vector3(-Half + 0.15f, 0f, Deep - 0.2f), new Vector3(Half - 0.15f, 0f, Deep - 0.2f), 3200);
            HouseYard.FenceLine(lot, new Vector3(Half - 0.15f, 0f, Deep - 0.2f), new Vector3(Half - 0.15f, 0f, 0.1f), 3500);

            Put("Slab", lot, Box(new Vector3(26f, 0.14f, 11f), 0.01f, 3600, 2.4f), Surface("Kerb", "Concrete", new Color(0.62f, 0.58f, 0.62f), 0.2f), new Vector3(0f, 0f, 12.5f), default, true);
            Transform sign = Group("Coming", lot, new Vector3(4f, 0f, 4.6f), 8f); // what you see from the alley
            foreach (float x in new[] { -1.3f, 1.3f }) Put("Post", sign, Box(new Vector3(0.1f, 2.5f, 0.1f), 0.01f, 3610, 0.8f), HouseKit.Dark, new Vector3(x, 0f, 0.06f));
            Put("Back", sign, Box(new Vector3(2.9f, 1.5f, 0.04f), 0.006f, 3611, 0.8f), HouseKit.Dark, new Vector3(0f, 0.95f, 0.02f));
            Put("Sign", sign, Sheet(2.8f, 1.4f, 0f, Whole), StreetSetup.Print("Sign_Lanes"), new Vector3(0f, 1.7f, -0.006f));
            Block("Sign block", sign, new Vector3(0f, 1.3f, 0.05f), new Vector3(2.9f, 2.6f, 0.2f));
            Streetlight(lot, new Vector3(9f, 0f, 3f), 1f, 3620, 0f, false);
            for (int i = 0; i < 3; i++)
            {
                Transform pin = Group("Pin", lot, new Vector3(-1.5f + i * 0.5f, 0.14f, 9f + 0.3f * Random(3630, i)), 50f * i);
                if (i == 1) pin.localRotation = Quaternion.Euler(90f, 70f, 0f);
                Put("Body", pin, Turned(new[] { new Vector2(0.03f, 0f), new Vector2(0.06f, 0.12f), new Vector2(0.025f, 0.25f), new Vector2(0.032f, 0.33f), new Vector2(0f, 0.38f) }, 12, 0f, 3631), HouseKit.Trim, i == 1 ? new Vector3(0f, 0f, -0.06f) : Vector3.zero);
            }
        }
    }
}
