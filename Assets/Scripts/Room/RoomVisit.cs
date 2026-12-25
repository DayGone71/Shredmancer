using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shredmancer.Room
{
    // Remembers where you stood in the room while the tab editor scene is open.
    public static class RoomVisit
    {
        public const string RoomScene = "PracticeRoom";
        public const string TabEditorScene = "TabEditor";

        // True while the tab editor is open and was entered from the room.
        public static bool IsAway { get; private set; }

        static bool hasPlace;
        static Vector3 place;
        static Vector2 look;

        // Returns false if the scene isn't there to go to.
        public static bool OpenTabEditor(RoomPlayer player)
        {
            if (!Application.CanStreamedLevelBeLoaded(TabEditorScene)) return false;
            hasPlace = true;
            place = player.transform.position;
            look = player.Look;
            IsAway = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(TabEditorScene);
            return true;
        }

        // The riff you were working on, so it's offered first next time.
        public static void RememberRiff(string name) => PlayerSave.Current.RememberRiff(name);

        public static void ReturnToRoom()
        {
            IsAway = false;
            SceneManager.LoadScene(RoomScene);
        }

        // Where you stood when you left. False if you haven't left yet.
        public static bool TryGetPlace(out Vector3 position, out Vector2 looking)
        {
            position = place;
            looking = look;
            return hasPlace;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => IsAway = hasPlace = false;
    }
}
