using System.Collections.Generic;

namespace Shredmancer.World
{
    // Every scene in the game, and the doors between them. This is the one list to change:
    // the menu (F1), the doors and Unity's build list all come from it.
    public static class Places
    {
        public class Place
        {
            public string scene;   // the file name in Assets/Scenes
            public string screen;  // for a scene with more than one screen to switch between
            public string marker;  // for a place inside a scene: the object you start at. Its +Z is the way you look.
            public string title;   // in the menu
            public string group;   // the heading it's under
            public string about;   // one line
            public int crowd;      // about how many people to make while it loads, for the first visit. After that it knows.
            public string builder; // the item under Shredmancer > Scenes that makes it
        }

        public class Door
        {
            public string scene;    // where the door is
            public string marker;   // the object it hangs on. That object's +Z points away from the door, into the place.
            public string prompt;   // after "E"
            public string toScene;
            public string toMarker; // the door you come out of

            // For a scene that was built before it had this door: where the marker would be, and what the door replaces.
            public UnityEngine.Vector3? place;
            public float turn;
            public string replaces;
            public float wide = 1.1f; // metres, for a gate. Along the wall if that runs north to south
        }

        public const string Room = "PracticeRoom", Street = "Street", Club = "Venue", Hall = "BigVenue", Store = "MusicStore", Coffee = "CoffeeShop", Park = "Park";

        // Your room at Uncle Jay's, on the street.
        public const string HouseStart = "House Start";

        // The tab editor and the Composer share a scene, so going from one to the other is instant (see MusicScreens).
        public const string MusicScene = "TabEditor", Riffs = "Riffs", Songs = "Songs";

        const string Walk = "GO TO", Music = "MUSIC TOOLS", Games = "MINIGAMES", People = "CHARACTERS";

        // The game starts in the first one. Places with the same group have to stay together.
        public static readonly Place[] All =
        {
            new Place { scene = Room, group = Walk, title = "Vargoth's Flat", about = "The guitar, the pizza, and Vargoth.", builder = "Create Practice Room Scene" },
            new Place { scene = Street, group = Walk, title = "The street", about = "28th and Bethel. Everything is a short walk away.", builder = "Create Street Scene" },
            new Place { scene = Street, marker = HouseStart, group = Walk, title = "Uncle Jay's house", about = "At the dead end of the street. You live here.", builder = "Create Street Scene" },
            new Place { scene = Street, marker = "Storage Start", group = Walk, title = "Sledge's unit", about = "The Ark, self storage. Where 29th stops. Units 7 and 8.", builder = "Create Street Scene" },
            new Place { scene = Store, group = Walk, title = "Jubilation", about = "Mike Jubal's music store. Sammie at the counter, lessons in the back, loud things in the basement.", builder = "Create Music Store Scene" },
            new Place { scene = Coffee, group = Walk, title = "The coffee shop", about = "On Bethel, around the corner. Coffee, espresso, and a microphone nobody is using yet.", builder = "Create Coffee Shop Scene" },
            new Place { scene = Park, group = Walk, title = "The Park", about = "Two paths, a pond, a stone. Somebody plays guitar on the bridge.", builder = "Create Park Scene" },
            new Place { scene = Club, group = Walk, title = "The Lion's Den", about = "The small club. Sold out since 1987.", crowd = 18, builder = "Create Venue Scene" },
            new Place { scene = Hall, group = Walk, title = "Minotaur's Maze", about = "The big hall, with room for a real crowd.", crowd = 150, builder = "Create Big Venue Scene" },
            new Place { scene = MusicScene, screen = Riffs, group = Music, title = "Riffs", about = "The tab editor. Write a riff, a bass line or a beat.", builder = "Create Tab Editor Scene" },
            new Place { scene = MusicScene, screen = Songs, group = Music, title = "Songs", about = "The Composer. Turn riffs into a whole song.", builder = "Create Tab Editor Scene" },
            new Place { scene = "Windmill", group = Games, title = "Windmill on stage", about = "Whirl on the beat, alone or against Vargoth.", builder = "Create Windmill Scene" },
            new Place { scene = "GuitarGame", group = Games, title = "Play guitar", about = "Fret with the letters, strum with the other hand. E there: write the keys yourself.", builder = "Create Guitar Game Scene" },
            new Place { scene = "CharacterCreator", group = People, title = "Character creator", about = "Make somebody. Cut their hair.", builder = "Create Character Creator Scene" },
            new Place { scene = "CharacterLineup", group = People, title = "The cast", about = "Everybody in a row, with all their faces.", builder = "Create Character Lineup Scene" },
        };

        public static readonly Door[] Doors =
        {
            new Door { scene = Room, marker = "Door Spot", prompt = "go outside", toScene = Street, toMarker = "Home Door" },
            new Door { scene = Street, marker = "Home Door", prompt = "go into Vargoth's", toScene = Room, toMarker = "Door Spot" },
            new Door { scene = Street, marker = "Club Door", prompt = "go into The Lion's Den", toScene = Club, toMarker = "Entrance" },
            new Door { scene = Club, marker = "Entrance", prompt = "go outside", toScene = Street, toMarker = "Club Door" },
            new Door { scene = Street, marker = "Hall Door", prompt = "go into Minotaur's Maze", toScene = Hall, toMarker = "Entrance" },
            new Door { scene = Hall, marker = "Entrance", prompt = "go outside", toScene = Street, toMarker = "Hall Door" },
            new Door { scene = Street, marker = "Store Door", prompt = "go into Jubilation", toScene = Store, toMarker = "Entrance",
                       place = new UnityEngine.Vector3(-10.3f, 0.12f, -5.3f), turn = 0f, replaces = "try the music store" },
            new Door { scene = Store, marker = "Entrance", prompt = "go outside", toScene = Street, toMarker = "Store Door" },
            new Door { scene = Street, marker = "Coffee Door", prompt = "go into the coffee shop", toScene = Coffee, toMarker = "Entrance" },
            new Door { scene = Coffee, marker = "Entrance", prompt = "go outside", toScene = Street, toMarker = "Coffee Door" },
            new Door { scene = Street, marker = "Park Gate", prompt = "go into the park", toScene = Park, toMarker = "Entrance",
                       place = new UnityEngine.Vector3(17.2f, 0f, 0f), turn = -90f, wide = 3.6f },
            new Door { scene = Park, marker = "Entrance", prompt = "go back to the street", toScene = Street, toMarker = "Park Gate", wide = 3.6f },
        };

        // Without a screen it's the first one of that scene.
        public static Place Find(string scene, string screen = null, string marker = null) =>
            System.Array.Find(All, place => place.scene == scene && place.marker == marker && (screen == null || place.screen == screen));

        public static IEnumerable<Door> DoorsIn(string scene)
        {
            foreach (Door door in Doors)
                if (door.scene == scene) yield return door;
        }
    }
}
