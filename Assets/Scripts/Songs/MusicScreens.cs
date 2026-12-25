using System;
using System.Collections.Generic;
using Shredmancer.Controls;
using Shredmancer.Room;
using Shredmancer.Tab;
using Shredmancer.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shredmancer.Songs
{
    // The Composer and the tab editor, together in one scene. One of them is on the screen, the other waits
    // just as you left it. The tab editor's scene is the home of both: the tab editor makes this when it
    // starts, and this makes the Composer.
    public class MusicScreens : MonoBehaviour, IBeforeLeaving
    {
        // Between the two switch buttons and the file buttons, which are in the same place on both screens.
        public const float TitleX = 372f, TitleWidth = 468f, FileX = 852f;
        const float SwitchX = 40f, BarY = 10f, BarHeight = 38f;

        // A block the Composer sent to the tab editor to be written or changed.
        public class BlockRequest
        {
            public string instrument;
            public string name = "";  // empty for a new one
            public Riff riff;         // the song's own copy, or an empty riff to start from
            public int track, measure; // where it goes in the song
            public string savedAs;    // filled in by the tab editor
        }

        public static MusicScreens Current { get; private set; }

        static string openAt; // which screen to start with, or null for the riffs

        // The key that switched shouldn't do something on the other screen too.
        public static bool JustSwitched => Current != null && Current.switchedFrame == Time.frameCount;

        TabEditorController riffs;
        ComposerController song;
        int switchedFrame = -1;

        // Not null while the tab editor is working on something for the Composer.
        public BlockRequest Request { get; private set; }

        // Places.Riffs or Places.Songs, or null if neither is on the screen.
        public static string Showing => Current == null ? null : Current.song.gameObject.activeSelf ? Places.Songs : Places.Riffs;

        public static MusicScreens Create(TabEditorController riffs, AmpSettings amp)
        {
            Current = new GameObject("Music Screens").AddComponent<MusicScreens>();
            Current.riffs = riffs;
            Current.song = MakeComposer(amp);
            return Current;
        }

        static ComposerController MakeComposer(AmpSettings amp)
        {
            var canvasObject = new GameObject("Composer Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.SetActive(false); // it starts the first time you go there
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            FitCanvas(canvasObject.GetComponent<CanvasScaler>());
            var composer = canvasObject.AddComponent<ComposerController>();
            composer.amp = amp;
            return composer;
        }

        public static void FitCanvas(CanvasScaler scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // everything always fits
        }

        void Start()
        {
            string first = openAt;
            openAt = null;
            if (first == Places.Songs) Show(Places.Songs);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        // ---------- Going to one of them ----------

        // The next time their scene opens, it starts with this screen.
        public static void StartWith(string screen) => openAt = screen;

        // Returns false if their scene isn't open, or this isn't one of its screens.
        public static bool Switch(string screen)
        {
            if (Current == null || screen == null) return false;
            Current.Show(screen);
            return true;
        }

        public void Show(string screen)
        {
            if (screen == Showing) return;
            switchedFrame = Time.frameCount;
            if (screen == Places.Songs)
            {
                riffs.Hide();
                song.gameObject.SetActive(true);
                song.Shown();
            }
            else
            {
                song.Hide();
                song.gameObject.SetActive(false);
                riffs.Shown();
            }
        }

        // The Composer wants a block written or changed.
        public void Ask(BlockRequest request)
        {
            Request = request;
            Show(Places.Riffs);
            riffs.OpenForSong(request);
        }

        public void ForgetRequest() => Request = null;

        // ---------- Naming parts ----------

        // Named after the song and the section the Composer is at, like "Grave Raise Ver1".
        // Null if the song has no name yet, or if current is a name like that already.
        public string SuggestName(string instrument, string current = "") => song.SuggestName(instrument, current);

        // Asks for the new name on the given panel. say gets the result, to show it.
        public void AskToRename(SongPartPanel panel, string instrument, string name, Action<string> say) =>
            panel.AskNewName(name, to => say(Rename(instrument, name, to)), "riff",
                             to => PartRenamer.IsTaken(instrument, to, song.CurrentSong), SuggestName(instrument, name));

        string Rename(string instrument, string from, string to)
        {
            var notUpdated = new List<string>();
            List<PartRenamer.Change> changes;
            try
            {
                changes = PartRenamer.Rename(instrument, from, to, song.CurrentSong, notUpdated);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Music] Couldn't rename \"{from}\": {e.Message}");
                return $"Couldn't rename \"{from}\": {e.Message}";
            }

            song.PartsRenamed(changes);
            riffs.PartsRenamed(changes);
            if (Request != null)
                foreach (PartRenamer.Change change in changes)
                {
                    if (change.instrument != Request.instrument) continue;
                    if (Request.name == change.from) Request.name = change.to;
                    if (Request.savedAs == change.from) Request.savedAs = change.to;
                }

            int others = changes.Count - 1;
            string also = others == 0 ? "" : others == 1 ? " The bass or drum part made for it has the new name too." : $" The {others} bass and drum parts made for it have the new name too.";
            string problem = notUpdated.Count == 0 ? "" : $" Couldn't update {string.Join(", ", notUpdated)}, which keeps the old name.";
            return $"\"{from}\" is now \"{to}\", in every song.{also}{problem}";
        }

        // ---------- Changing a riff that songs use ----------

        Song OpenSong => song.CurrentSong ?? ComposerSession.Song;

        // See SongStorage.SongsLeftBehind.
        public List<string> SongsLeftBehind(Riff changed, string name, out string problem) =>
            SongStorage.SongsLeftBehind(changed, name, OpenSong, song.CurrentSong != null ? song.SongName : ComposerSession.SongName, out problem);

        public void KeepSavedVersion(Riff changed, string name) => SongStorage.KeepSavedVersion(changed, name, OpenSong);

        // True if opening this would throw away something in the tab editor.
        public bool WouldLoseRiff(BlockRequest request) => riffs.HasUnsavedWork && !riffs.IsWorkingOn(request.instrument, request.name);
        public bool HasUnsavedRiff => riffs.HasUnsavedWork;
        public string RiffName => riffs.RiffName;

        // ---------- Leaving ----------

        // The menu (F1) wants to open something else. Your song will be here when you come back.
        public void BeforeLeaving(Action leave)
        {
            song.KeepSong();
            if (riffs.HasUnsavedWork) Show(Places.Riffs); // so you see which riff it's asking about
            riffs.IfOkToLeave(leave);
        }

        public void BackToRoom() => BeforeLeaving(() =>
        {
            riffs.RememberRiff();
            RoomVisit.ReturnToRoom();
        });

        // ---------- The buttons to switch ----------

        // Both screens have these in the same place. here is the one they're drawn on.
        public static void AddSwitch(Transform root, List<KeyButton> buttons, string here, Action toOther)
        {
            AddOne(0, "Song", Places.Songs);
            AddOne(1, "Riff", Places.Riffs);

            void AddOne(int index, string name, string screen)
            {
                bool isHere = screen == here;
                // Tab goes to the other one, so that's where the key is shown.
                KeyButton button = KeyButton.Create(root, SwitchX + index * 160f, BarY, 154f, BarHeight, isHere ? ">" : "Tab", name, isHere ? (Action)(() => { }) : toOther);
                button.SetOn(isHere);
                if (isHere) return;
                button.key = Key.Tab;
                buttons.Add(button);
            }
        }

        // New, open, save and such, next to the title.
        public static KeyButton AddFileButton(Transform root, List<KeyButton> buttons, int index, Key key, string label, Action pressed)
        {
            KeyButton button = KeyButton.Create(root, FileX + index * 134f, BarY, 128f, BarHeight, key.ToString(), label, pressed);
            button.key = key;
            buttons.Add(button);
            return button;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Current = null;
            openAt = null;
        }
    }
}
