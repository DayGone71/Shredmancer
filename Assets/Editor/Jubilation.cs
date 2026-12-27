using System.Collections.Generic;
using System.Linq;
using Shredmancer.Characters;
using Shredmancer.Room;
using Shredmancer.Store;
using Shredmancer.Venue;
using Shredmancer.World;
using UnityEngine;
using UnityEngine.Rendering;
using static Shredmancer.EditorTools.BuildingKit;
using static Shredmancer.EditorTools.MusicStoreKit;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // The plan of Mike's store, in metres. The street is at -Z.
    //
    //            hall with four rooms      z 10.9 to 21    guitar and bass first, then vocals and the spare room
    //            lobby (Mike)              z 6.2 to 10.7
    //   shop (Sammie), y 0   | stairs      z -5 to 6
    //   workshop, y +3.6     | go to both
    //   basement, y -3.6     |
    //
    // Every room is a zone with its own layer and its own lamps (see RoomsInView). Walls and spots are always there.
    public static class Jubilation
    {
        public const float East = 5.5f, North = 6f, Street = -5f, Height = 3.2f, DoorX = -2.2f;
        public const float Storey = 3.6f, WorkshopHeight = 2.9f;
        public const float LobbySouth = 6.2f, LobbyNorth = 10.7f, LobbySide = 3.5f;
        public const float HallSouth = 10.9f, HallNorth = 21f, HallSide = 1.2f;
        public const float RoomIn = 1.4f, RoomOut = 7.4f, FirstDoor = 13.4f, SecondDoor = 18.55f;
        const float StairWest = 5.7f, StairEast = 8.2f, StairSouth = -1.3f, StairMiddle = 6.9f, StairTop = 4.5f;
        const float StairDoor = -0.65f, LandingDoor = 5.25f;
        const float WorkshopWest = -1.5f, WorkshopSouth = -1f;

        const int FirstLayer = 9;
        public const int BasementLayer = FirstLayer + 9;

        public static readonly Vector3 MikePlace = new Vector3(1.9f, 0f, 8.8f), LessonPlace = new Vector3(-4.9f, 0f, 14.6f);
        public static readonly Vector3 SammiePlace = new Vector3(4.72f, 0f, -3.05f);

        class Zone
        {
            public string name;
            public Transform look;
            public Bounds inside;
            public string[] sees;
        }

        static readonly List<Zone> zones = new List<Zone>();
        static Material paint, plaster, stairPaint, concrete;

        // Everything except the player and the windmill game.
        public static void Build()
        {
            zones.Clear();
            paint = StorePaint("StoreWall", 0.22f);
            plaster = Surface("Store Ceiling", "Ceiling", new Color(0.78f, 0.74f, 0.66f), 0.05f);
            stairPaint = StorePaint("StairWall", 0.15f);
            concrete = Surface("Basement Concrete", "Concrete", new Color(0.85f, 0.82f, 0.80f), 0.25f);

            Transform store = new GameObject("Jubilation").transform;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.38f, 0.35f, 0.33f);
            RenderSettings.reflectionIntensity = 0.3f;
            Transform spots = Group("Spots", store, Vector3.zero);
            BuildSpots(spots);

            // Which rooms can you see from where? From the hall, all of them. From upstairs, only the stairs.
            string[] ground = { "Lobby", "Hall", "Guitar Room", "Bass Room", "Vocal Room", "Spare Room" };
            Transform shop = Open(store, "Shop", -East, East, Street, North, 0f, Height, "Lobby", "Hall", "Stairs");
            Transform lobby = Open(store, "Lobby", -LobbySide, LobbySide, LobbySouth, LobbyNorth, 0f, Height, ground.Append("Shop").ToArray());
            Transform hall = Open(store, "Hall", -HallSide, HallSide, HallSouth, HallNorth, 0f, Height, ground.Append("Shop").ToArray());
            Transform guitars = Open(store, "Guitar Room", -RoomOut, -RoomIn, HallSouth, 15.9f, 0f, Height, ground);
            Transform basses = Open(store, "Bass Room", RoomIn, RoomOut, HallSouth, 15.9f, 0f, Height, ground);
            Transform vocals = Open(store, "Vocal Room", -RoomOut, -RoomIn, 16.1f, HallNorth, 0f, Height, ground);
            Transform spare = Open(store, "Spare Room", RoomIn, RoomOut, 16.1f, HallNorth, 0f, Height, ground);
            Transform stairs = Open(store, "Stairs", StairWest, StairEast, StairSouth, North, -Storey, 2f * Storey + WorkshopHeight, "Shop", "Workshop", "Basement");
            Transform workshop = Open(store, "Workshop", WorkshopWest, East, WorkshopSouth, North, Storey, WorkshopHeight, "Stairs");
            Transform basement = Open(store, "Basement", -East, East, Street, North, -Storey, Height, "Stairs");

            var back = new Gap(0f);
            var stairs_ = new Gap(StairDoor);
            var landing = new Gap(LandingDoor, 1.1f, 2.15f);
            Shell(shop, -East, East, Street, North, 0f, Height, paint, StorePaint("StoreFloor", 0.62f), 2f, plaster, northDoors: new[] { back }, eastDoors: new[] { stairs_ });
            Shell(lobby, -LobbySide, LobbySide, LobbySouth, LobbyNorth, 0f, Height, paint, StorePaint("StoreFloor", 0.62f), 2f, plaster, southDoors: new[] { back }, northDoors: new[] { back });
            Gap first = new Gap(FirstDoor), second = new Gap(SecondDoor);
            Shell(hall, -HallSide, HallSide, HallSouth, HallNorth, 0f, Height, paint, StorePaint("StoreFloor", 0.62f), 2f, plaster, southDoors: new[] { back }, eastDoors: new[] { first, second }, westDoors: new[] { first, second });
            Material boards = Surface("Room Boards", "WoodPale", new Color(0.72f, 0.60f, 0.46f), 0.35f);
            Shell(guitars, -RoomOut, -RoomIn, HallSouth, 15.9f, 0f, Height, paint, boards, 2.2f, plaster, eastDoors: new[] { first });
            Shell(basses, RoomIn, RoomOut, HallSouth, 15.9f, 0f, Height, paint, boards, 2.2f, plaster, westDoors: new[] { first });
            Shell(vocals, -RoomOut, -RoomIn, 16.1f, HallNorth, 0f, Height, paint, boards, 2.2f, plaster, eastDoors: new[] { second });
            Shell(spare, RoomIn, RoomOut, 16.1f, HallNorth, 0f, Height, paint, boards, 2.2f, plaster, westDoors: new[] { second });
            Shell(workshop, WorkshopWest, East, WorkshopSouth, North, Storey, WorkshopHeight, paint, Surface("Workshop Boards", "WoodPale", new Color(0.60f, 0.52f, 0.42f), 0.15f), 2.2f, plaster, eastDoors: new[] { landing });
            Shell(basement, -East, East, Street, North, -Storey, Height, VenueKit.Painted("Brick", new Color(1f, 0.90f, 0.88f), 0.12f, "Basement Brick"), concrete, 2.4f, Surface("Basement Ceiling", "Ceiling", new Color(0.24f, 0.22f, 0.24f), 0.05f), eastDoors: new[] { landing });
            BuildStairs(stairs);

            // The frames belong to the room in front.
            DoorFrame(shop, new Vector3(0f, 0f, 6.1f), true, back);
            DoorFrame(shop, new Vector3(5.6f, 0f, StairDoor), false, stairs_);
            DoorFrame(hall, new Vector3(0f, 0f, 10.8f), true, back);
            foreach (float side in new[] { -1.3f, 1.3f })
            {
                DoorFrame(hall, new Vector3(side, 0f, FirstDoor), false, first);
                DoorFrame(hall, new Vector3(side, 0f, SecondDoor), false, second);
            }
            DoorFrame(stairs, new Vector3(5.6f, Storey, LandingDoor), false, landing);
            DoorFrame(stairs, new Vector3(5.6f, -Storey, LandingDoor), false, landing);

            MusicStoreProps.Build(shop);
            MusicStoreRooms.BuildLobby(lobby);
            MusicStoreRooms.BuildHall(hall);
            MusicStoreRooms.BuildGuitars(guitars);
            MusicStoreRooms.BuildBasses(basses);
            MusicStoreRooms.BuildVocals(vocals);
            MusicStoreRooms.BuildSpare(spare);
            MusicStoreRooms.BuildWorkshop(Group("Things", workshop, new Vector3(0f, Storey, 0f)));
            MusicStoreRooms.BuildBasement(Group("Things", basement, new Vector3(0f, -Storey, 0f)), spots);

            BuildSammie(shop, spots);
            Transform mike = BuildMike(store);
            Finish(store, mike);
        }

        static Transform Open(Transform store, string name, float west, float east, float south, float north, float floor, float height, params string[] sees)
        {
            var inside = new Bounds();
            inside.SetMinMax(new Vector3(west, floor - 0.1f, south), new Vector3(east, floor + height + 0.1f, north));
            var zone = new Zone { name = name, look = Group(name, store, Vector3.zero), inside = inside, sees = sees };
            zones.Add(zone);
            return zone.look;
        }

        static void Shell(Transform look, float west, float east, float south, float north, float floor, float height, Material wall, Material ground, float groundTile, Material ceiling,
            Gap[] southDoors = null, Gap[] northDoors = null, Gap[] eastDoors = null, Gap[] westDoors = null)
        {
            var none = new Gap[0];
            Transform shell = Group("Walls", look, Vector3.zero);
            Slab("Floor", shell, west, east, south, north, floor, ground, groundTile, true);
            Slab("Ceiling", shell, west, east, south, north, floor + height, ceiling, 3f, false);
            var middle = new Vector3((west + east) / 2f, floor, (south + north) / 2f);
            float picture = wall == paint ? height : 2.4f; // the shop's wall picture is exactly as tall as a room
            Wall(shell, new Vector3(west, floor, south), new Vector3(east, floor, south), middle, height, wall, picture, true, southDoors ?? none);
            Wall(shell, new Vector3(west, floor, north), new Vector3(east, floor, north), middle, height, wall, picture, true, northDoors ?? none);
            Wall(shell, new Vector3(east, floor, south), new Vector3(east, floor, north), middle, height, wall, picture, true, eastDoors ?? none);
            Wall(shell, new Vector3(west, floor, south), new Vector3(west, floor, north), middle, height, wall, picture, true, westDoors ?? none);
        }

        // Two flights next to each other: up on the west side, down on the east side.
        static void BuildStairs(Transform look)
        {
            Transform shell = Group("Walls", look, Vector3.zero);
            const float roof = Storey + WorkshopHeight, under = -Storey + Height, splitWest = StairMiddle - 0.05f, splitEast = StairMiddle + 0.05f;
            var inWest = new Vector3(6.3f, 0f, 2f);
            var inEast = new Vector3(7.6f, 0f, 2f);
            var hall = new Vector3(7f, 0f, -0.6f);
            var landing = new Vector3(7f, 0f, 5.2f);
            Material carpet = Surface("Landing Boards", "WoodDark", new Color(0.85f, 0.80f, 0.72f), 0.3f);

            // Where you come in, on the ground floor.
            Slab("Floor", shell, StairWest, StairEast, StairSouth, 0f, 0f, carpet, 2f, true);
            Slab("Ceiling", shell, StairWest, StairMiddle, StairSouth, 0f, Height, plaster, 3f, false);
            Slab("Ceiling", shell, StairMiddle, StairEast, StairSouth, 3.5f, Height, plaster, 3f, false);
            Face(new Vector3(StairWest, 0f, StairSouth), new Vector3(StairEast, 0f, StairSouth), hall, Height);
            Face(new Vector3(StairWest, 0f, StairSouth), new Vector3(StairWest, 0f, 0f), hall, Height, new Gap(StairDoor));

            // The way up.
            BuildingKit.Stairs(shell, new Vector3((StairWest + splitWest) / 2f, 0f, 0f), splitWest - StairWest, 18, Storey, StairTop, carpet);
            Face(new Vector3(StairWest, 0f, 0f), new Vector3(StairWest, 0f, StairTop), inWest, roof);
            Face(new Vector3(splitWest, 0f, 0f), new Vector3(splitWest, 0f, StairTop), inWest, roof);
            Face(new Vector3(StairWest, Height, 0f), new Vector3(splitWest, Height, 0f), inWest, roof - Height);
            Slab("Ceiling", shell, StairWest, StairEast, 0f, North, roof, plaster, 3f, false);
            Slab("Landing", shell, StairWest, StairEast, StairTop, North, Storey, carpet, 2f, true);
            Face(new Vector3(StairWest, Storey, North), new Vector3(StairEast, Storey, North), landing, WorkshopHeight);
            Face(new Vector3(StairEast, Storey, StairTop), new Vector3(StairEast, Storey, North), landing, WorkshopHeight);
            Face(new Vector3(StairWest, Storey, StairTop), new Vector3(StairWest, Storey, North), landing, WorkshopHeight, new Gap(LandingDoor, 1.1f, 2.15f));
            Face(new Vector3(splitWest, Storey, StairTop), new Vector3(StairEast, Storey, StairTop), landing, WorkshopHeight);

            // The way down.
            BuildingKit.Stairs(shell, new Vector3((splitEast + StairEast) / 2f, 0f, 0f), StairEast - splitEast, 18, -Storey, StairTop, carpet);
            Face(new Vector3(StairEast, 0f, StairSouth), new Vector3(StairEast, 0f, 3.5f), inEast, Height);
            Face(new Vector3(StairEast, -Storey, 0f), new Vector3(StairEast, -Storey, StairTop), inEast, Storey);
            Face(new Vector3(splitEast, -Storey, 0f), new Vector3(splitEast, -Storey, StairTop), inEast, Storey + Height);
            Face(new Vector3(splitEast, under, 3.5f), new Vector3(StairEast, under, 3.5f), inEast, Height - under);
            Slab("Landing", shell, StairWest, StairEast, StairTop, North, -Storey, concrete, 2f, true);
            Slab("Ceiling", shell, StairWest, StairEast, 3.5f, North, under, plaster, 3f, false);
            Face(new Vector3(StairWest, -Storey, North), new Vector3(StairEast, -Storey, North), landing, Height);
            Face(new Vector3(StairEast, -Storey, StairTop), new Vector3(StairEast, -Storey, North), landing, Height);
            Face(new Vector3(StairWest, -Storey, StairTop), new Vector3(StairWest, -Storey, North), landing, Height, new Gap(LandingDoor, 1.1f, 2.15f));
            Face(new Vector3(StairWest, -Storey, StairTop), new Vector3(splitEast, -Storey, StairTop), landing, Height);
            // The end of the wall between them.
            Face(new Vector3(splitWest, 0f, 0f), new Vector3(splitEast, 0f, 0f), hall, Height);

            // Handrails, one for each kind of trouble.
            Material wood = Surface("Dark Wood", "WoodDark", Color.white, 0.3f);
            Bar("Rail up", look, wood, new Vector3(StairWest + 0.07f, 0.95f, 0.1f), new Vector3(StairWest + 0.07f, 0.95f + Storey, StairTop), 0.025f);
            Bar("Rail down", look, wood, new Vector3(StairEast - 0.07f, 0.95f, 0.1f), new Vector3(StairEast - 0.07f, 0.95f - Storey, StairTop), 0.025f);

            Pin("Sign_Stairs", look, 0.56f, 0.42f, new Vector3((StairWest + splitWest) / 2f, 2.75f, -0.01f), 0f);
            Put("Header", look, Box(new Vector3(StairEast - StairWest, 0.5f, 0.02f), 0f, 1, 0.8f), wood, new Vector3((StairWest + StairEast) / 2f, 2.5f, 0.01f));
            MusicStoreRooms.DoorPlate(look, "Door_Basement", new Vector3((splitEast + StairEast) / 2f, 2.75f, -0.01f), 0f);
            MusicStoreRooms.DoorPlate(look, "Door_Workshop", new Vector3(StairWest + 0.012f, Storey + 2.42f, LandingDoor), -90f);
            Hang("Poster_SlowEnd", look, 0.72f, 1.02f, new Vector3((splitWest + StairEast) / 2f, Storey + 1.6f, StairTop + 0.01f), 180f);
            Hang("Poster_VelvetVenom", look, 0.72f, 1.02f, new Vector3(StairEast - 0.01f, -Storey + 1.7f, LandingDoor), 90f);

            var warm = new Color(1f, 0.80f, 0.54f);
            BareBulb(look, new Vector3(7.4f, 2.8f, -0.75f), Height, warm, 1.5f, 6.5f);
            BareBulb(look, new Vector3(6.28f, 5.2f, 2.4f), roof, warm, 1.3f, 6f);
            BareBulb(look, new Vector3(7.2f, Storey + 2.45f, 5.2f), roof, warm, 1.2f, 5f);
            BareBulb(look, new Vector3(7.55f, 1.4f, 2.6f), Height, warm, 1.3f, 6f);
            BareBulb(look, new Vector3(7.0f, -Storey + 2.75f, 5.2f), under, new Color(1f, 0.55f, 0.40f), 1.5f, 6f);

            void Face(Vector3 from, Vector3 to, Vector3 inside, float height, params Gap[] gaps) => Wall(shell, from, to, inside, height, stairPaint, 3f, false, gaps);
        }

        public static void BareBulb(Transform look, Vector3 place, float ceiling, Color color, float brightness, float range, bool shadows = false)
        {
            Transform lamp = Group("Bare bulb", look, place);
            Bar("Cord", lamp, Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f), new Vector3(0f, 0.05f, 0f), new Vector3(0f, ceiling - place.y, 0f), 0.006f);
            NoShadow(Put("Bulb", lamp, Cushion(Vector3.one * 0.09f, 1f, 0f, 1, 1f), Glowing("Bulb Glow", null, new Color(1f, 0.86f, 0.58f)), new Vector3(0f, -0.04f, 0f)));
            Lamp("Lamp light", lamp, new Vector3(0f, -0.12f, 0f), color, brightness, range, shadows);
        }

        // An olive enamel shade on a cord. brightness 0 = only the lamp, because something else does the shining.
        public static Transform HangingLamp(Transform look, Vector3 place, float ceiling, float brightness, bool shadows = false, float range = 7.5f)
        {
            Transform lamp = Group("Hanging lamp", look, place);
            Bar("Cord", lamp, Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f), new Vector3(0f, 0.16f, 0f), new Vector3(0f, ceiling - place.y, 0f), 0.008f);
            NoShadow(Put("Shade", lamp, Turned(new[] { new Vector2(0.26f, 0f), new Vector2(0.21f, 0.08f), new Vector2(0.06f, 0.15f), new Vector2(0.03f, 0.2f), new Vector2(0f, 0.2f) }, 18, 0.02f, 900), Surface("Olive Shade", "Enamel", new Color(0.30f, 0.33f, 0.17f), 0.5f), Vector3.zero));
            NoShadow(Put("Bulb", lamp, Cushion(Vector3.one * 0.1f, 1f, 0f, 1, 1f), Glowing("Bulb Glow", null, new Color(1f, 0.86f, 0.58f)), new Vector3(0f, -0.03f, 0f)));
            if (brightness > 0f) Lamp("Lamp light", lamp, new Vector3(0f, -0.13f, 0f), new Color(1f, 0.80f, 0.54f), brightness, range, shadows);
            return lamp;
        }

        // ---------- People ----------

        // He stands on "Mike Spot" with a guitar. What he says and teaches is added when the scene opens (MikeSpot).
        static Transform BuildMike(Transform store)
        {
            Guitarist mike = BandFactory.Mike();
            mike.name = "Mike";
            Stand(mike.transform, store, MikePlace, MikeTurn);
            return mike.transform;
        }

        const float MikeTurn = 218f; // towards the door you come in by

        static void BuildSammie(Transform shop, Transform spots)
        {
            WindmillBody sammie = CharacterFactory.SammieRockbottom();
            Stand(sammie.transform, shop, SammiePlace, -90f);
            var spot = VenueSetup.Spot<SammieSpot>(spots, "Sammie Spot", SammiePlace + new Vector3(-0.2f, 1.35f, 0f), new Vector3(1.0f, 1.3f, 0.8f));
            spot.prompt = "talk to Sammie Rockbottom";
            spot.body = sammie;
        }

        static void Stand(Transform person, Transform parent, Vector3 place, float turn)
        {
            person.SetParent(parent, false);
            person.SetPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
            var solid = person.gameObject.AddComponent<CapsuleCollider>(); // so you can't walk through them
            solid.height = 1.9f;
            solid.radius = 0.35f;
            solid.center = new Vector3(0f, 0.95f, 0f);
        }

        // ---------- Spots ----------

        // Places the game looks up by name. +Z is the way that thing faces.
        static void BuildSpots(Transform spots)
        {
            Group("Entrance", spots, new Vector3(DoorX, 0f, Street + 0.3f));
            Group("Player Start", spots, new Vector3(DoorX, 0f, Street + 1.4f), 20f);

            // Mike waits in the lobby and teaches on "Lesson Spot", seen from "Lesson Camera". "Mike's Way" is how he gets there.
            Group("Mike Spot", spots, MikePlace, MikeTurn);
            Group("Lesson Spot", spots, LessonPlace, 180f);
            Transform view = Group("Lesson Camera", spots, LessonPlace + new Vector3(0f, 1.66f, -2.35f));
            view.localRotation = Quaternion.Euler(15f, 0f, 0f);
            Transform way = Group("Mike's Way", spots, Vector3.zero);
            Vector3[] points = { new Vector3(0f, 0f, 9.8f), new Vector3(0f, 0f, FirstDoor), new Vector3(-2.2f, 0f, FirstDoor), new Vector3(-3.6f, 0f, 14.0f) };
            foreach (Vector3 point in points) Group("Point", way, point);

            MusicStoreProps.BuildSpots(spots);
            MusicStoreRooms.BuildSpots(spots);
        }

        // One small object, one dry line.
        public static void Read(Transform spots, Vector3 position, Vector3 size, string prompt, string line)
        {
            var spot = VenueSetup.Spot<ReadSpot>(spots, prompt, position, size);
            spot.prompt = prompt;
            spot.line = line;
        }

        // ---------- The last step ----------

        static void Finish(Transform store, Transform mike)
        {
            Transform solid = Group("Solid", store, Vector3.zero);
            var view = store.gameObject.AddComponent<RoomsInView>();
            view.places = new RoomsInView.Place[zones.Count];
            for (int i = 0; i < zones.Count; i++)
            {
                Zone zone = zones[i];
                foreach (BoxCollider box in zone.look.GetComponentsInChildren<BoxCollider>()) MoveOut(box, solid);
                SceneMerger.Merge(zone.look); // one light is worth many small things, so glue together what stands still
                SceneMerger.SetLayer(zone.look, FirstLayer + i);
                foreach (Light light in zone.look.GetComponentsInChildren<Light>()) light.cullingMask = 1 << (FirstLayer + i);
                view.places[i] = new RoomsInView.Place
                {
                    name = zone.name,
                    look = zone.look.gameObject,
                    layer = FirstLayer + i,
                    inside = new[] { zone.inside },
                    sees = zone.sees.Select(other => zones.FindIndex(z => z.name == other)).ToArray(),
                };
            }
            SceneMerger.SetLayer(mike, FirstLayer + zones.FindIndex(z => z.name == "Lobby"));
            view.walkers = new[] { mike };
        }

        // You bump into things whether they're drawn or not.
        public static void MoveOut(BoxCollider box, Transform solid)
        {
            Transform from = box.transform;
            var copy = new GameObject(from.name).AddComponent<BoxCollider>();
            copy.transform.SetParent(solid, false);
            copy.transform.SetPositionAndRotation(from.position, from.rotation);
            copy.center = box.center;
            copy.size = box.size;
            copy.gameObject.layer = from.gameObject.layer; // walls have their own
            Object.DestroyImmediate(box);
        }
    }
}
