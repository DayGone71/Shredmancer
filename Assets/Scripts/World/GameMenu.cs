using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Shredmancer.Characters;
using Shredmancer.Room;
using Shredmancer.Songs;
using Shredmancer.Windmill;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shredmancer.World
{
    // The menu that works in every scene. It makes itself when the game starts, so no scene needs to have it.
    //   F1            open / close
    //   Up, Down      choose (W and S too, or point with the mouse)
    //   Enter or E    go there (or click)
    //   Esc           close
    // Everything stands still while it's open. The list itself is in Places.
    //
    // A screen that reads the keyboard should do nothing while GameMenu.IsOpen, or be in Pausable below.
    public class GameMenu : MonoBehaviour
    {
        static readonly Type[] Pausable = { typeof(RoomPlayer), typeof(WindmillGame), typeof(WindmillCamera), typeof(CharacterCreator), typeof(CharacterLineup) };

        static readonly Color Orange = new Color(1f, 0.55f, 0.1f), Bone = new Color(0.86f, 0.83f, 0.76f), Grey = new Color(0.6f, 0.6f, 0.6f);
        const float Left = 190f, HintSeconds = 6f, FadeSeconds = 0.5f;

        class Row
        {
            public TMP_Text text;
            public string about;
            public bool works;
            public Action chosen;
        }

        static GameMenu menu;

        GameObject panel;
        TMP_Text title, about, hint, loadingText;
        Image curtain; // black while a scene loads
        readonly List<GameObject> built = new List<GameObject>();
        readonly List<Row> rows = new List<Row>();
        readonly List<Behaviour> paused = new List<Behaviour>();
        int selected;
        int closedFrame = -1;
        bool stopped; // time and sound
        bool loading;
        float timeBefore = 1f, hintLeft;
        Vector2 lastMouse;

        // Still true in the frame it closes, so the key that closed it doesn't do something else too.
        public static bool IsOpen => menu != null && (menu.panel.activeSelf || Time.frameCount == menu.closedFrame);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            var thing = new GameObject("Game Menu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(thing);
            thing.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            thing.GetComponent<Canvas>().sortingOrder = 1000; // on top of everything
            var scaler = thing.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // everything always fits
            menu = thing.AddComponent<GameMenu>();
            menu.Build();
            SceneManager.sceneLoaded += menu.Arrived;
        }

        void OnDestroy() => SceneManager.sceneLoaded -= Arrived;

        // Opens another scene. False if it isn't there.
        public static bool Go(string scene, string screen = null)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene)) return false;
            if (!menu.loading) menu.StartCoroutine(menu.Load(scene, screen));
            return true;
        }

        // ---------- Opening and closing ----------

        void Update()
        {
            if (stopped && !panel.activeSelf && Time.frameCount > closedFrame) Resume();

            if (hintLeft > 0f && !loading)
            {
                hintLeft -= Time.unscaledDeltaTime;
                hint.alpha = Mathf.Clamp01(hintLeft);
            }

            Keyboard kb = Keyboard.current;
            if (kb == null || loading) return;
            if (kb.f1Key.wasPressedThisFrame)
            {
                if (panel.activeSelf) Close();
                else Open(false);
            }
            else if (panel.activeSelf) ReadKeys(kb);
        }

        void ReadKeys(Keyboard kb)
        {
            if (kb.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Select((selected + rows.Count - 1) % rows.Count);
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Select((selected + 1) % rows.Count);

            bool choose = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 point = mouse.position.ReadValue();
                int under = rows.FindIndex(row => RectTransformUtility.RectangleContainsScreenPoint(row.text.rectTransform, point));
                // Only when it moves, so a resting mouse doesn't fight the arrow keys.
                if (under >= 0 && under != selected && (point - lastMouse).sqrMagnitude > 1f) Select(under);
                lastMouse = point;
                if (under >= 0 && mouse.leftButton.wasPressedThisFrame)
                {
                    Select(under);
                    choose = true;
                }
            }
            if (choose && rows[selected].works) rows[selected].chosen();
        }

        void Open(bool asTitle)
        {
            FillRows(asTitle);
            panel.SetActive(true);
            hintLeft = 0f;
            hint.alpha = 0f;
            if (Mouse.current != null) lastMouse = Mouse.current.position.ReadValue();
            Pause();
        }

        void Close()
        {
            panel.SetActive(false);
            closedFrame = Time.frameCount;
        }

        void Pause()
        {
            if (stopped) return;
            stopped = true;
            timeBefore = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true; // the audio clock stops too, so music carries on in time afterwards
            foreach (Type type in Pausable)
                foreach (UnityEngine.Object found in FindObjectsByType(type, FindObjectsSortMode.None))
                {
                    var screen = (Behaviour)found;
                    if (!screen.isActiveAndEnabled) continue;
                    screen.enabled = false; // the player lets go of the mouse
                    paused.Add(screen);
                }
        }

        void Resume()
        {
            stopped = false;
            Time.timeScale = timeBefore;
            AudioListener.pause = false;
            foreach (Behaviour screen in paused)
                if (screen != null) screen.enabled = true;
            paused.Clear();
        }

        // ---------- Going somewhere ----------

        void Choose(Places.Place place)
        {
            Close();
            if (MusicScreens.Switch(place.screen)) return; // it's in the scene that's open already
            IBeforeLeaving work = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IBeforeLeaving>().FirstOrDefault();
            if (work != null) work.BeforeLeaving(() => Travel(place));
            else Travel(place);
        }

        void Travel(Places.Place place)
        {
            if (IsWalkable(place.scene)) RoomVisit.Forget();
            else
            {
                // From a place you walk around in, Esc or the menu brings you back to where you stood.
                var player = FindFirstObjectByType<RoomPlayer>(FindObjectsInactive.Include);
                if (player != null) RoomVisit.Leave(player);
            }
            Go(place.scene, place.screen);
        }

        void GoBack()
        {
            Close();
            IBeforeLeaving work = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IBeforeLeaving>().FirstOrDefault();
            if (work != null) work.BeforeLeaving(RoomVisit.ReturnToRoom);
            else RoomVisit.ReturnToRoom();
        }

        static bool IsWalkable(string scene) => scene == Places.Room || Places.DoorsIn(scene).Any();

        IEnumerator Load(string scene, string screen)
        {
            loading = true;
            Places.Place place = Places.Find(scene, screen);
            loadingText.text = place == null ? "" : place.title;
            curtain.gameObject.SetActive(true);
            curtain.color = Color.black;
            loadingText.alpha = 1f;
            yield return null; // so it's on screen before everything freezes
            yield return null;
            if (stopped) Resume();
            MusicScreens.StartWith(screen);
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            loading = false;
            for (float left = FadeSeconds; left > 0f && !loading; left -= Time.unscaledDeltaTime)
            {
                float share = left / FadeSeconds;
                curtain.color = new Color(0f, 0f, 0f, share);
                loadingText.alpha = share;
                yield return null;
            }
            if (!loading) curtain.gameObject.SetActive(false);
        }

        void Arrived(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (stopped) // somebody else changed the scene
            {
                panel.SetActive(false);
                Resume();
            }
            DoorSpot.Hang(scene.name);
            hint.text = "F1    menu";
            hintLeft = HintSeconds;
        }

        void Start()
        {
            if (StartsWithTitle()) Open(true);
        }

        // A finished game always starts with the title. In Unity it only does after Shredmancer > Play the Game,
        // so pressing Play in a scene still goes straight to that scene.
        static bool StartsWithTitle()
        {
#if UNITY_EDITOR
            bool wanted = UnityEditor.SessionState.GetBool(TitleKey, false);
            UnityEditor.SessionState.EraseBool(TitleKey);
            return wanted;
#else
            return true;
#endif
        }

        public const string TitleKey = "Shredmancer.Title";

        // ---------- What it looks like ----------

        void Build()
        {
            hint = Text("Hint", transform, new Vector2(1f, 0f), new Vector2(-150f, 40f), new Vector2(260f, 40f), 24f, TextAlignmentOptions.Right);
            hint.color = Bone;

            panel = Sheet("Menu", new Color(0.02f, 0.012f, 0.025f, 0.93f)).gameObject;
            title = Text("Title", panel.transform, new Vector2(0f, 1f), new Vector2(Left + 700f, -110f), new Vector2(1400f, 120f), 84f, TextAlignmentOptions.Left);
            title.color = Orange;
            title.characterSpacing = 12f;
            title.text = "SHREDMANCER";
            about = Text("About", panel.transform, new Vector2(0f, 0f), new Vector2(Left + 700f, 95f), new Vector2(1400f, 80f), 28f, TextAlignmentOptions.TopLeft);
            about.color = Bone;
            panel.SetActive(false);

            curtain = Sheet("Curtain", Color.black);
            loadingText = Text("Place", curtain.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 120f), 60f, TextAlignmentOptions.Center);
            loadingText.color = Bone;
            curtain.gameObject.SetActive(false);
        }

        void FillRows(bool asTitle)
        {
            foreach (GameObject thing in built) Destroy(thing);
            built.Clear();
            rows.Clear();

            string here = SceneManager.GetActiveScene().name;
            float y = -205f;
            AddRow(ref y, asTitle ? "Play" : "Continue", asTitle ? "Start in your flat." : "", true, Close);
            if (RoomVisit.IsAway && RoomVisit.BackTo != here)
                AddRow(ref y, "Back to " + BackName(), "To where you were standing.", Application.CanStreamedLevelBeLoaded(RoomVisit.BackTo), GoBack);

            string group = "";
            foreach (Places.Place place in Places.All)
            {
                if (place.group != group)
                {
                    group = place.group;
                    y -= 12f;
                    TMP_Text heading = Text("Heading", panel.transform, new Vector2(0f, 1f), new Vector2(Left + 350f, y), new Vector2(700f, 34f), 22f, TextAlignmentOptions.Left);
                    heading.color = Grey;
                    heading.characterSpacing = 8f;
                    heading.text = group;
                    built.Add(heading.gameObject);
                    y -= 35f;
                }
                bool works = Application.CanStreamedLevelBeLoaded(place.scene);
                string note = !works ? "Not built yet. Stop, then run Shredmancer > Play the Game, which builds what's missing."
                            : place.scene != here ? place.about
                            : place.screen == null ? place.about + " You're here. Choosing it starts it over."
                            : place.screen == MusicScreens.Showing ? place.about + " You're here." : place.about;
                AddRow(ref y, place.title, note, works, () => Choose(place));
            }
            y -= 12f;
            AddRow(ref y, "Quit", "", true, Quit);
            Select(0);
        }

        static string BackName() => Places.Find(RoomVisit.BackTo)?.title ?? RoomVisit.BackTo;

        void AddRow(ref float y, string name, string note, bool works, Action chosen)
        {
            TMP_Text text = Text(name, panel.transform, new Vector2(0f, 1f), new Vector2(Left + 350f, y), new Vector2(700f, 40f), 30f, TextAlignmentOptions.Left);
            text.text = name;
            built.Add(text.gameObject);
            rows.Add(new Row { text = text, about = note, works = works, chosen = chosen });
            y -= 40f;
        }

        void Select(int index)
        {
            selected = index;
            for (int i = 0; i < rows.Count; i++)
            {
                Color color = i == index ? Orange : Bone;
                if (!rows[i].works) color.a = 0.35f;
                rows[i].text.color = color;
            }
            about.text = rows[index].about + "\n<size=80%><color=#999999>Up and Down: move     Enter: choose     Esc: close</color></size>";
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        Image Sheet(string name, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(transform, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.sizeDelta = Vector2.zero;
            image.color = color; // it also keeps clicks away from what's behind it
            return image;
        }

        static TMP_Text Text(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.rectTransform.SetParent(parent, false);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = anchor;
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = size;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }
    }
}
