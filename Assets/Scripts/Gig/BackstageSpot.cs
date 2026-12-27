using System.Collections.Generic;
using Shredmancer.Room;
using Shredmancer.Songs;
using Shredmancer.Venue;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Shredmancer.Gig
{
    // The backstage door: E, or a click, and you pick the song you're going to play tonight.
    // It isn't saved in the scenes. It's hung on the door of every place that has a band when the scene opens.
    public class BackstageSpot : RoomSpot
    {
        const string Marker = "Backstage door"; // the object it hangs on, with its +Z into the room

        LivePerformance performance;
        bool hadMouse;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void WaitForVenues()
        {
            SceneManager.sceneLoaded -= Hang;
            SceneManager.sceneLoaded += Hang;
        }

        // Before anything in the scene starts, so the player finds it with the other things to press E on.
        static void Hang(Scene scene, LoadSceneMode mode)
        {
            var band = FindFirstObjectByType<BandShow>();
            GameObject door = GameObject.Find(Marker);
            if (band == null || door == null) return;
            var spot = new GameObject("Backstage").AddComponent<BackstageSpot>();
            spot.transform.SetPositionAndRotation(door.transform.position, door.transform.rotation);
            spot.prompt = "go backstage and pick a song to play";
            spot.boxCentre = new Vector3(0f, 1.05f, 0f);
            spot.boxSize = new Vector3(1.1f, 2.1f, 1.1f);
            spot.performance = LivePerformance.Create(band);
        }

        public override void LookedAt(RoomPlayer player)
        {
            // The click that grabs the mouse isn't for the door.
            if (hadMouse && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) Use(player);
        }

        void LateUpdate() => hadMouse = Cursor.lockState == CursorLockMode.Locked;

        public override void Use(RoomPlayer player)
        {
            List<string> songs = SongStorage.List();
            if (songs.Count == 0)
            {
                player.hud.Say("You have no songs yet. Put one together first: F1, then Songs.");
                return;
            }
            player.hud.Panel.AskFromList("TONIGHT YOU PLAY", songs, performance.LastSong, song =>
            {
                string problem = performance.Open(song, player);
                if (problem != "") player.hud.Say(problem);
            });
        }
    }
}
