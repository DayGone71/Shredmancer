using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shredmancer.Room
{
    // Remembers where you stood while a screen like the tab editor is open, so you can come back to it.
    // That can be the practice room, or any other place you walk around in.
    public static class RoomVisit
    {
        public const string RoomScene = "PracticeRoom";
        public const string TabEditorScene = "TabEditor";

        // True while such a screen is open and was entered from a place you walk around in.
        public static bool IsAway { get; private set; }

        // The scene you go back to.
        public static string BackTo { get; private set; } = RoomScene;

        static bool isComingBack;
        static Vector3 place;
        static Vector2 look;

        // Returns false if the scene isn't there to go to.
        public static bool OpenTabEditor(RoomPlayer player)
        {
            if (!Application.CanStreamedLevelBeLoaded(TabEditorScene)) return false;
            Leave(player);
            SceneManager.LoadScene(TabEditorScene);
            return true;
        }

        // Call this just before opening another screen.
        public static void Leave(RoomPlayer player)
        {
            BackTo = player.gameObject.scene.name;
            place = player.transform.position;
            look = player.Look;
            IsAway = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // The riff you were working on, so it's offered first next time.
        public static void RememberRiff(string name) => PlayerSave.Current.RememberRiff(name);

        public static void ReturnToRoom()
        {
            IsAway = false;
            isComingBack = true;
            SceneManager.LoadScene(BackTo);
        }

        // You went somewhere else on foot, so there's nothing to go back to.
        public static void Forget() => IsAway = isComingBack = false;

        // Where you stood when you left. True only once, right after ReturnToRoom: if you come in by a door
        // you start at that door.
        public static bool TryGetPlace(out Vector3 position, out Vector2 looking)
        {
            position = place;
            looking = look;
            bool back = isComingBack;
            isComingBack = false;
            return back;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            IsAway = isComingBack = false;
            BackTo = RoomScene;
        }
    }
}
