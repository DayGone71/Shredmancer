using System.Collections.Generic;
using System.Linq;
using Shredmancer.Characters;
using Shredmancer.World;
using UnityEngine;
using static Shredmancer.EditorTools.BuildingKit;
using static Shredmancer.EditorTools.HouseKit;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;

namespace Shredmancer.EditorTools
{
    // Uncle Jay's house, at the dead end of the street, in world metres. It's part of the Street scene: no loading at the door.
    // The outside is made from the same plan as the inside, so every window and door is the same hole seen from two sides.
    //
    //      z +7   Jay's room  | bath | your room     The street is at +X, the back yard and the field at -X.
    //      z  0   ----------- hall ------------      The front door is at x -30, the back door at x -44.
    //      z -7   kitchen        | living room
    //
    // HouseRooms fills the rooms, HouseYard makes everything outside. Every room has its own layer and lamps (see RoomsInView).
    public static class UncleJaysHouse
    {
        public const float FrontX = -30f, BackX = -44f, Side = 7f, Floor = 0.45f, Height = 2.7f;
        public const float Thick = 0.24f; // how thick the outside walls are
        public const float InFront = FrontX - Thick, InBack = BackX + Thick, InSide = Side - Thick;
        public const float HallSide = 0.9f, RoomSide = 1.1f;
        public const float LivingWest = -37f, KitchenEast = -37.2f;
        public const float YoursWest = -34.9f, BathEast = -35.1f, BathWest = -37.7f, JaysEast = -37.9f;

        // Doorways and windows, as (middle, width, top, bottom). Both sides of every wall use the same one.
        public static readonly Gap FrontDoor = new Gap(0f, 1f, 2.1f), BackDoor = new Gap(0f, 1f, 2.1f);
        public static readonly Gap LivingArch = new Gap(-33f, 2.4f, 2.25f), KitchenArch = new Gap(-3.2f, 1.6f, 2.25f), KitchenDoor = new Gap(-41.5f, 1.1f);
        public static readonly Gap YourDoor = new Gap(-33.6f, 0.95f, 2.1f), BathDoor = new Gap(-36.4f, 0.95f, 2.1f), JaysDoor = new Gap(-39.4f, 0.95f, 2.1f);
        public static readonly Gap LivingFront = new Gap(-3.9f, 2.2f, 2.1f, 0.8f), YourFront = new Gap(3.9f, 1.6f, 2.1f, 0.9f);
        public static readonly Gap LivingSide = new Gap(-33.6f, 1.4f, 2.1f, 0.8f), KitchenSide = new Gap(-40.4f, 1.5f, 2.1f, 1.08f);
        public static readonly Gap KitchenBack = new Gap(-4f, 1.4f, 2.1f, 0.9f), JaysBack = new Gap(4f, 1.5f, 2.1f, 1.05f);
        public static readonly Gap YourSide = new Gap(-32.7f, 1.2f, 2.1f, 0.9f), BathSide = new Gap(-36.4f, 0.6f, 2.15f, 1.5f), JaysSide = new Gap(-41f, 1.3f, 2.1f, 0.9f);

        const int StreetLayer = 0, YardLayer = 9, FirstRoomLayer = 10, DoorLayer = 16, TowerLayer = 17;

        class Zone
        {
            public string name;
            public Transform look;
            public Bounds inside;
            public int layer;
        }

        static readonly List<Zone> rooms = new List<Zone>();

        // street: everything you see on the street. The house hides it while you can't see it.
        public static void Build(Transform root, Transform street, Transform spots)
        {
            rooms.Clear();
            Transform yard = Group("Yard", root, Vector3.zero), doors = Group("Doors", root, Vector3.zero);
            Transform hall = Room(root, "Hall", InBack, InFront, -HallSide, HallSide);
            Transform living = Room(root, "Living room", LivingWest, InFront, -InSide, -RoomSide);
            Transform kitchen = Room(root, "Kitchen", InBack, KitchenEast, -InSide, -RoomSide);
            Transform yours = Room(root, "Your room", YoursWest, InFront, RoomSide, InSide);
            Transform bath = Room(root, "Bathroom", BathWest, BathEast, RoomSide, InSide);
            Transform jays = Room(root, "Jay's room", InBack, JaysEast, RoomSide, InSide);

            BuildInside(hall, living, kitchen, yours, bath, jays);
            BuildOutside(yard);
            BuildDoors(doors);

            HouseRooms.BuildHall(hall, spots);
            HouseRooms.BuildLiving(living, spots);
            HouseRooms.BuildKitchen(kitchen, spots);
            HouseRooms.BuildYours(yours, spots);
            HouseRooms.BuildBath(bath, spots);
            HouseRooms.BuildJays(jays, spots);
            HouseYard.Build(yard, spots);
            Group("House Start", spots, new Vector3(-32f, Floor, 4.4f), -115f); // in your room, next to the bed

            Transform tower = Group("Tower in the field", root, Vector3.zero);
            HouseYard.BuildTower(tower);

            WindmillBody jay = Customers.PutJay(root, spots, living.Find("Couch"), Floor);
            Finish(root, street, yard, doors, tower, jay.transform);
        }

        static Transform Room(Transform root, string name, float west, float east, float south, float north)
        {
            var inside = new Bounds();
            inside.SetMinMax(new Vector3(west, Floor - 0.2f, south), new Vector3(east, Floor + Height, north));
            var zone = new Zone { name = name, look = Group(name, root, Vector3.zero), inside = inside, layer = FirstRoomLayer + rooms.Count };
            rooms.Add(zone);
            return zone.look;
        }

        // ---------- The walls, from inside ----------

        static void BuildInside(Transform hall, Transform living, Transform kitchen, Transform yours, Transform bath, Transform jays)
        {
            Material panels = Paint("Paneling", 0.3f), yellow = Paint("KitchenWall", 0.3f), blue = Paint("YourPlain", 0.1f), red = Paint("JayWall", 0.12f), tiles = Paint("BathTile", 0.6f);
            Material boards = Surface("House Boards", "WoodDark", new Color(0.95f, 0.84f, 0.72f), 0.35f), lino = Paint("Lino", 0.5f);
            Material carpet = Surface("House Carpet", "Carpet", new Color(0.75f, 0.62f, 0.50f), 0.05f);

            Shell(hall, InBack, InFront, -HallSide, HallSide, panels, boards, 2f,
                onSouth: new[] { LivingArch, KitchenDoor }, onNorth: new[] { YourDoor, BathDoor, JaysDoor }, onEast: new[] { FrontDoor }, onWest: new[] { BackDoor });
            Shell(living, LivingWest, InFront, -InSide, -RoomSide, panels, carpet, 2f,
                onSouth: new[] { LivingSide }, onNorth: new[] { LivingArch }, onEast: new[] { LivingFront }, onWest: new[] { KitchenArch });
            Shell(kitchen, InBack, KitchenEast, -InSide, -RoomSide, yellow, lino, 2.4f,
                onSouth: new[] { KitchenSide }, onNorth: new[] { KitchenDoor }, onEast: new[] { KitchenArch }, onWest: new[] { KitchenBack });
            Shell(yours, YoursWest, InFront, RoomSide, InSide, blue, boards, 2f,
                onSouth: new[] { YourDoor }, onNorth: new[] { YourSide }, onEast: new[] { YourFront }, westWall: Paint("YourWall", 0.1f));
            Shell(bath, BathWest, BathEast, RoomSide, InSide, tiles, lino, 1.6f, onSouth: new[] { BathDoor }, onNorth: new[] { BathSide });
            Shell(jays, InBack, JaysEast, RoomSide, InSide, red, carpet, 2f,
                onSouth: new[] { JaysDoor }, onNorth: new[] { JaysSide }, onWest: new[] { JaysBack });

            float between = (HallSide + RoomSide) / 2f, arch = (LivingWest + KitchenEast) / 2f;
            foreach (Gap gap in new[] { LivingArch, KitchenDoor }) DoorFrame(hall, new Vector3(gap.middle, Floor, -between), true, gap);
            foreach (Gap gap in new[] { YourDoor, BathDoor, JaysDoor }) DoorFrame(hall, new Vector3(gap.middle, Floor, between), true, gap);
            DoorFrame(living, new Vector3(arch, Floor, KitchenArch.middle), false, KitchenArch);
            DoorFrame(hall, new Vector3(FrontX - Thick / 2f, Floor, 0f), false, FrontDoor, Thick + 0.06f);
            DoorFrame(hall, new Vector3(BackX + Thick / 2f, Floor, 0f), false, BackDoor, Thick + 0.06f);
        }

        static void Shell(Transform look, float west, float east, float south, float north, Material wall, Material ground, float groundTile,
            Gap[] onSouth = null, Gap[] onNorth = null, Gap[] onEast = null, Gap[] onWest = null, Material westWall = null)
        {
            var none = new Gap[0];
            Transform shell = Group("Walls", look, Vector3.zero);
            Slab("Floor", shell, west, east, south, north, Floor, ground, groundTile, true);
            Slab("Ceiling", shell, west, east, south, north, Floor + Height, Surface("House Ceiling", "Ceiling", new Color(0.74f, 0.70f, 0.64f), 0.05f), 3f, false);
            var middle = new Vector3((west + east) / 2f, Floor, (south + north) / 2f);
            Wall(shell, new Vector3(west, Floor, south), new Vector3(east, Floor, south), middle, Height, wall, Height, true, onSouth ?? none);
            Wall(shell, new Vector3(west, Floor, north), new Vector3(east, Floor, north), middle, Height, wall, Height, true, onNorth ?? none);
            Wall(shell, new Vector3(east, Floor, south), new Vector3(east, Floor, north), middle, Height, wall, Height, true, onEast ?? none);
            Wall(shell, new Vector3(west, Floor, south), new Vector3(west, Floor, north), middle, Height, westWall ?? wall, Height, true, onWest ?? none);
        }

        // ---------- The same walls, from outside ----------

        static void BuildOutside(Transform yard)
        {
            Transform house = Group("House", yard, Vector3.zero);
            Material siding = Paint("Siding", 0.12f), stone = Surface("House Foundation", "Concrete", new Color(0.44f, 0.40f, 0.42f), 0.12f);
            float middleX = (FrontX + BackX) / 2f, length = FrontX - BackX;
            const float Up = Height + 0.2f, Tile = 2.4f;

            Skin(new Vector3(FrontX, Floor, -Side), new Vector3(FrontX, Floor, Side), Vector3.right, FrontDoor, LivingFront, YourFront);
            Skin(new Vector3(BackX, Floor, -Side), new Vector3(BackX, Floor, Side), Vector3.left, BackDoor, KitchenBack, JaysBack);
            Skin(new Vector3(BackX, Floor, -Side), new Vector3(FrontX, Floor, -Side), Vector3.back, LivingSide, KitchenSide);
            Skin(new Vector3(BackX, Floor, Side), new Vector3(FrontX, Floor, Side), Vector3.forward, YourSide, BathSide, JaysSide);
            Put("Foundation", house, Box(new Vector3(length + 0.08f, Floor + 0.3f, Side * 2f + 0.08f), 0f, 900, 1.6f), stone, new Vector3(middleX, -0.32f, 0f));
            Block("Foundation block", house, new Vector3(middleX, 0.1f, 0f), new Vector3(length, 0.5f, Side * 2f));
            foreach (float x in new[] { FrontX, BackX })
            foreach (float z in new[] { -Side, Side })
                Put("Corner board", house, Box(new Vector3(0.2f, Up, 0.2f), 0.006f, 901, 0.8f), Trim, new Vector3(x, Floor, z));

            float halfWall = Thick / 2f;
            foreach (Gap gap in new[] { LivingFront, YourFront }) Window(house, new Vector3(FrontX - halfWall, Floor, gap.middle), false, gap, Thick);
            foreach (Gap gap in new[] { KitchenBack, JaysBack }) Window(house, new Vector3(BackX + halfWall, Floor, gap.middle), false, gap, Thick);
            foreach (Gap gap in new[] { LivingSide, KitchenSide }) Window(house, new Vector3(gap.middle, Floor, -Side + halfWall), true, gap, Thick);
            foreach (Gap gap in new[] { YourSide, BathSide, JaysSide }) Window(house, new Vector3(gap.middle, Floor, Side - halfWall), true, gap, Thick);

            BuildRoof(house, Floor + Up, siding);

            void Skin(Vector3 from, Vector3 to, Vector3 outside, params Gap[] gaps) =>
                Wall(house, from, to, (from + to) / 2f + outside, Up, siding, Tile, false, gaps);
        }

        // One big gable with its face to the street.
        static void BuildRoof(Transform house, float eaves, Material siding)
        {
            const float Rise = 3.5f, Over = 0.55f, Ends = 0.7f;
            float middleX = (FrontX + BackX) / 2f, length = FrontX - BackX + Ends * 2f;
            var slope = new Vector2(Side, Rise);
            float down = Mathf.Sqrt(slope.x * slope.x + slope.y * slope.y), whole = down * (Side + Over) / Side, angle = Mathf.Atan2(Rise, Side) * Mathf.Rad2Deg;
            Material shingles = Paint("Shingles", 0.12f);
            foreach (float side in new[] { -1f, 1f })
            {
                // One half: its middle, tilted down to the side.
                float outward = (Side + Over) / 2f;
                Transform half = Group("Roof", house, new Vector3(middleX, eaves + Rise - outward * Rise / Side, side * outward), side > 0f ? 0f : 180f);
                half.localRotation *= Quaternion.Euler(angle, 0f, 0f);
                Put("Shingles", half, Sheet(length, whole, 0f, VenueSetup.Tiles(length, whole, 2.4f)), shingles, new Vector3(0f, 0.1f, 0f), new Vector3(90f, 180f, 0f)); // rows run downhill
                Put("Boards", half, Box(new Vector3(length - 0.04f, 0.09f, whole - 0.02f), 0f, 905, 1.2f), Trim, Vector3.zero);
                foreach (float end in new[] { -1f, 1f })
                    Put("Barge board", half, Box(new Vector3(0.05f, 0.24f, whole), 0.008f, 906, 0.8f), Trim, new Vector3(end * length / 2f, -0.12f, 0f));
            }
            Put("Ridge", house, Box(new Vector3(length, 0.09f, 0.3f), 0.01f, 907, 0.8f), shingles, new Vector3(middleX, eaves + Rise + 0.06f, 0f));

            foreach (float end in new[] { -1f, 1f })
            {
                float x = end > 0f ? FrontX : BackX;
                var gable = new Shape();
                Vector3 left = new Vector3(x, eaves, end * -Side), right = new Vector3(x, eaves, end * Side), top = new Vector3(x, eaves + Rise, 0f);
                gable.Quad(left, top, top, right, Vector2.zero, new Vector2(Side, Rise) / 2.4f, new Vector2(Side, Rise) / 2.4f, new Vector2(Side * 2f, 0f) / 2.4f);
                Put("Gable", house, gable.ToMesh("Gable"), siding, Vector3.zero);
                Put("Gable board", house, Box(new Vector3(0.07f, 0.22f, Side * 2f + 0.2f), 0.008f, 908, 0.8f), Trim, new Vector3(x + end * 0.02f, eaves - 0.12f, 0f));

                // The attic. Nobody's up there. The hatch is in the hall.
                Transform attic = Group("Attic window", house, new Vector3(x, eaves + 0.85f, 0f), end > 0f ? -90f : 90f);
                Put("Glass", attic, Sheet(0.8f, 1f, 0f, VenueKit.Whole), Plain("Dark Glass", new Color(0.03f, 0.03f, 0.05f), 0.85f), new Vector3(0f, 0.5f, -0.02f));
                foreach (float side in new[] { -0.42f, 0.42f }) Put("Side", attic, Box(new Vector3(0.09f, 1.1f, 0.05f), 0.004f, 909, 0.6f), Trim, new Vector3(side, -0.05f, -0.025f));
                foreach (float y in new[] { -0.08f, 0.48f, 1f }) Put("Across", attic, Box(new Vector3(0.95f, y == 0.48f ? 0.04f : 0.09f, 0.055f), 0.004f, 910, 0.6f), Trim, new Vector3(0f, y, -0.025f));
            }
            // The chimney comes up out of the living room side.
            Put("Chimney", house, Box(new Vector3(0.75f, 3.1f, 0.6f), 0.02f, 911, 1.2f), VenueKit.Painted("Brick", new Color(0.8f, 0.7f, 0.7f), 0.1f, "House Chimney"), new Vector3(-36.6f, eaves + 1f, -3.2f));
            Put("Chimney top", house, Box(new Vector3(0.88f, 0.12f, 0.73f), 0.02f, 912, 0.8f), Surface("House Foundation", "Concrete", new Color(0.44f, 0.40f, 0.42f), 0.12f), new Vector3(-36.6f, eaves + 4.1f, -3.2f));
        }

        static void BuildDoors(Transform doors)
        {
            Material old = Surface("House Door", "Door", new Color(0.95f, 0.88f, 0.76f), 0.3f), front = Surface("House Front Door", "Door", new Color(0.34f, 0.55f, 0.50f), 0.35f);
            float north = RoomSide - 0.03f;
            Door(doors, "Front door", new Vector3(InFront + 0.03f, Floor, 0f), 90f, FrontDoor.width, FrontDoor.top, 96f, front);
            Door(doors, "Back door", new Vector3(InBack - 0.03f, Floor, 0f), 90f, BackDoor.width, BackDoor.top, -96f, front);
            Door(doors, "Your door", new Vector3(YourDoor.middle, Floor, north), 0f, YourDoor.width, YourDoor.top, -100f, old);
            Door(doors, "Bathroom door", new Vector3(BathDoor.middle, Floor, north), 0f, BathDoor.width, BathDoor.top, -92f, old);
            Door(doors, "Jay's door", new Vector3(JaysDoor.middle, Floor, north), 0f, JaysDoor.width, JaysDoor.top, -100f, old);
        }

        // ---------- What's drawn from where ----------

        static void Finish(Transform root, Transform street, Transform yard, Transform doors, Transform tower, Transform jay)
        {
            Transform solid = Group("Solid", root, Vector3.zero);
            const int outdoors = 1 << StreetLayer | 1 << YardLayer | 1 << DoorLayer;
            foreach (Light light in root.parent.GetComponentsInChildren<Light>()) light.cullingMask = outdoors; // the rooms get their own below

            Settle(yard, YardLayer, outdoors);
            SceneMerger.SetLayer(doors, DoorLayer);
            foreach (Zone room in rooms) Settle(room.look, room.layer, 1 << room.layer | (room.name == "Hall" ? 1 << DoorLayer : 0));

            // First the rooms, then the yard, which goes all the way around them, then the street, then the tower.
            var view = root.gameObject.AddComponent<RoomsInView>();
            int yardIndex = rooms.Count, streetIndex = rooms.Count + 1;
            var places = new List<RoomsInView.Place>();
            int[] every = Enumerable.Range(0, rooms.Count + 2).ToArray();
            string[] atTheBack = { "Bathroom", "Jay's room" };
            foreach (Zone room in rooms)
                places.Add(new RoomsInView.Place { name = room.name, look = room.look.gameObject, layer = room.layer, inside = new[] { room.inside }, sees = atTheBack.Contains(room.name) ? every.Where(i => i != streetIndex).ToArray() : every });
            var lot = new Bounds();
            lot.SetMinMax(new Vector3(-90f, -5f, -60f), new Vector3(StreetSetup.West, 40f, 60f));
            places.Add(new RoomsInView.Place { name = "Yard", look = yard.gameObject, layer = YardLayer, inside = new[] { lot }, sees = every.Append(streetIndex + 1).ToArray() }); // the only place where you can see the tower
            var block = new Bounds();
            block.SetMinMax(new Vector3(StreetSetup.West, -5f, -60f), new Vector3(60f, 40f, 60f));
            places.Add(new RoomsInView.Place { name = "Street", look = street.gameObject, layer = StreetLayer, inside = new[] { block }, sees = every.Where(i => i >= rooms.Count || !atTheBack.Contains(rooms[i].name)).ToArray() });
            places.Add(new RoomsInView.Place { name = "Tower", look = tower.gameObject, layer = TowerLayer, inside = new Bounds[0], sees = new int[0] });
            SceneMerger.SetLayer(tower, TowerLayer);
            view.places = places.ToArray();
            view.walkers = new[] { jay };

            void Settle(Transform look, int layer, int lamps)
            {
                foreach (BoxCollider box in look.GetComponentsInChildren<BoxCollider>()) Jubilation.MoveOut(box, solid);
                SceneMerger.Merge(look); // one light is worth many small things, so glue together what stands still
                SceneMerger.SetLayer(look, layer);
                foreach (Light light in look.GetComponentsInChildren<Light>()) light.cullingMask = lamps;
            }
        }
    }
}
