using System.Collections.Generic;
using Shredmancer.Characters;
using Shredmancer.Room;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shredmancer.World
{
    // The notepad you hold up while you walk around, with the codes from DevKeys in your own handwriting.
    //   N                    take it out / put it away
    //   Z, X or the wheel    turn the page
    //   Right Alt + number   do that line of the page it's turned to, also while it's put away
    // It makes itself when the game starts, so no scene needs to have it. You can walk around with it.
    public class Notepad : MonoBehaviour
    {
        const float PageWidth = 560f, PageHeight = 800f;
        const float Scale = 0.31f / PageHeight;     // it's 31 cm tall
        const float LineHeight = 55f, FirstLine = -186f, Margin = 74f;
        const float TopRightRoom = 385f;            // what the day and its hint need at the right edge of the screen, out of at least 1920
        const float FlipSeconds = 0.32f, RaiseSeconds = 0.28f;
        const int Layer = 31;                       // only the notepad's own camera sees it, so walls can't cut through it

        static readonly Vector3 HeldAt = new Vector3(0.135f, 0.012f, 0.34f), PutAwayAt = new Vector3(0.24f, -0.42f, 0.3f);
        static readonly Quaternion HeldTurn = Quaternion.Euler(8f, 10f, -3f), PutAwayTurn = Quaternion.Euler(60f, 10f, -20f);
        static readonly Color Blue = new Color(0.1f, 0.14f, 0.42f), Red = new Color(0.72f, 0.08f, 0.08f), Pencil = new Color(0.36f, 0.34f, 0.34f);
        static readonly Color Paper = new Color(0.9f, 0.88f, 0.84f); // a bit dim, because it's not lit by the room

        // One sheet of paper with its writing.
        class Sheet
        {
            public RectTransform place;
            public RawImage paper;
            public RectTransform writing;
            public readonly List<TMP_Text> texts = new List<TMP_Text>();
            public readonly Dictionary<int, TMP_Text> lines = new Dictionary<int, TMP_Text>();
        }

        static Notepad notepad;

        RoomPlayer player;
        Camera view;
        Transform pad;
        RawImage thumb, fingers;
        Sheet top, under;
        TMP_FontAsset pen;

        List<DevKeys.Page> pages = new List<DevKeys.Page>();
        DevKeys.Page current;
        bool isOut;
        float raised;           // 0 put away, 1 in front of you
        float flip = 1f;        // 1 when no page is turning
        bool flipBack, laid;
        TMP_Text justDone;
        float doneLeft;
        Vector3 lastPlace;
        float walked, pace;

        public static bool IsOut => notepad != null && notepad.isOut;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            var thing = new GameObject("Notepad");
            DontDestroyOnLoad(thing);
            notepad = thing.AddComponent<Notepad>();
            SceneManager.sceneLoaded += notepad.Arrived;

            for (int first = 0; first < Places.All.Length; first += 10)
            {
                DevKeys.Page page = DevKeys.NewPage(null, first == 0 ? "Go to" : "Go to (more)");
                for (int i = first; i < Places.All.Length && i < first + 10; i++)
                {
                    Places.Place place = Places.All[i];
                    page.Add((i - first + 1) % 10, place.title, () => GameMenu.Visit(place));
                }
            }
        }

        void OnDestroy() => SceneManager.sceneLoaded -= Arrived;

        // In case Unity doesn't report the very first scene.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void FirstScene() => notepad.Arrived(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        void Arrived(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive) return; // the first scene is neither Single nor Additive
            player = FindFirstObjectByType<RoomPlayer>(FindObjectsInactive.Include);
            current = null;
            PutAwayAtOnce();
        }

        // Only while you walk around yourself: not in a duel, on stage, in the menu or in a list.
        bool HandsFree => player != null && player.isActiveAndEnabled && !player.hud.Panel.IsOpen && !GameMenu.IsOpen;

        void Update()
        {
            if (player == null || !player.isActiveAndEnabled)
            {
                PutAwayAtOnce();
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && HandsFree)
            {
                FindPages();
                if (kb.nKey.wasPressedThisFrame) TakeOut(!isOut);
                if (isOut) ReadFlips(kb);
                if (kb.rightAltKey.isPressed) ReadCodes(kb);
            }
            if (view != null) Show();
        }

        // Pages come and go with the scripts that made them.
        void FindPages()
        {
            pages = DevKeys.Pages;
            if (current != null && pages.Contains(current)) return;
            current = pages.Count > 0 ? pages[0] : null;
            if (pad != null) Write(top, current);
        }

        void ReadFlips(Keyboard kb)
        {
            float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
            if (kb.xKey.wasPressedThisFrame || wheel < 0f) Turn(1);
            else if (kb.zKey.wasPressedThisFrame || wheel > 0f) Turn(-1);
        }

        void ReadCodes(Keyboard kb)
        {
            if (current == null) return;
            foreach (DevKeys.Line line in current.lines)
            {
                if (!kb[line.number == 0 ? Key.Digit0 : Key.Digit1 + (line.number - 1)].wasPressedThisFrame) continue;
                if (pad != null && top.lines.TryGetValue(line.number, out TMP_Text written))
                {
                    if (justDone != null) justDone.color = Blue;
                    justDone = written;
                    justDone.color = Red;
                    doneLeft = 0.6f;
                }
                line.action();
                return;
            }
        }

        void TakeOut(bool on)
        {
            if (on && pad == null) Build();
            if (on && raised <= 0f)
            {
                Camera eyes = player.eyes.GetComponent<Camera>();
                eyes.cullingMask &= ~(1 << Layer);
                view.transform.SetParent(eyes.transform, false);
                view.depth = eyes.depth + 1f;
                view.gameObject.SetActive(true);
                PersonRecipe you = CharacterCreator.Saved();
                thumb.color = fingers.color = you != null ? you.skin : new PersonRecipe().skin;
                lastPlace = player.transform.position;
            }
            isOut = on;
        }

        // Before the scene goes, or something else needs the screen.
        void PutAwayAtOnce()
        {
            isOut = false;
            raised = 0f;
            if (view == null) return;
            view.gameObject.SetActive(false);
        }

        // One further, and round again at the end.
        void Turn(int by)
        {
            if (flip < 1f || pages.Count < 2) return;
            int next = (pages.IndexOf(current) + by + pages.Count) % pages.Count;
            flipBack = by < 0;
            Write(flipBack ? top : under, pages[next]);
            Write(flipBack ? under : top, current);
            current = pages[next];
            if (!flipBack) (top, under) = (under, top); // from now on top is always what you'll be reading
            justDone = null;
            flip = 0f;
        }

        void Show()
        {
            raised = Mathf.MoveTowards(raised, isOut ? 1f : 0f, Time.deltaTime / RaiseSeconds);
            if (raised <= 0f && !isOut)
            {
                view.gameObject.SetActive(false);
                return;
            }

            // It bobs a little with your steps.
            Vector3 place = player.transform.position;
            float step = Vector3.Distance(place, lastPlace);
            lastPlace = place;
            walked += Mathf.Min(step, 0.2f);
            float speed = Time.deltaTime > 0f ? Mathf.Clamp01(step / Time.deltaTime / 2.4f) : 0f;
            pace = Mathf.MoveTowards(pace, speed, Time.deltaTime * 5f);
            var bob = new Vector3(Mathf.Sin(walked * 4f) * 0.004f, Mathf.Abs(Mathf.Cos(walked * 4f)) * 0.006f, 0f) * pace;
            bob.y += Mathf.Sin(Time.time * 1.4f) * 0.0012f;

            float share = Mathf.SmoothStep(0f, 1f, raised);
            pad.localPosition = Vector3.Lerp(PutAwayAt, new Vector3(ClearOfTheClock(), HeldAt.y, HeldAt.z), share) + bob;
            pad.localRotation = Quaternion.Slerp(PutAwayTurn, HeldTurn, share);

            if (flip < 1f || !laid)
            {
                flip = Mathf.MoveTowards(flip, 1f, Time.deltaTime / FlipSeconds);
                Lay();
                laid = true;
            }

            if (justDone == null) return;
            doneLeft -= Time.deltaTime;
            if (doneLeft > 0f) return;
            justDone.color = Blue;
            justDone = null;
        }

        // How far to the right it can be without covering the day, whatever shape the screen has.
        float ClearOfTheClock()
        {
            float wide = Mathf.Max(1920f, 1080f * view.aspect); // as the clock's canvas counts
            float edge = 1f - 2f * TopRightRoom / wide;         // -1 to 1 across the screen
            Vector3 corner = HeldTurn * new Vector3((PageWidth * 0.5f + 11f) * Scale, PageHeight * 0.38f * Scale, 0f); // its right side, beside the day
            float halfWidth = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * view.aspect * (HeldAt.z + corner.z);
            return Mathf.Min(HeldAt.x, edge * halfWidth - corner.x);
        }

        // The turning sheet swings over the rings at the top. Forwards that's the old page, backwards the new one.
        void Lay()
        {
            Sheet turning = flipBack ? top : under, still = flipBack ? under : top;
            float over = Mathf.SmoothStep(0f, 1f, flipBack ? 1f - flip : flip);
            float angle = over * 180f;
            Flat(still);
            turning.place.gameObject.SetActive(flip < 1f || flipBack);
            still.place.gameObject.SetActive(flip < 1f || !flipBack);
            turning.place.localRotation = Quaternion.Euler(angle, 0f, 0f);
            // Paper bends, so it never comes right up to your eyes, and behind the pad it's out of sight.
            turning.place.localScale = new Vector3(1f, angle < 90f ? Mathf.Lerp(1f, 0.45f, angle / 90f) : Mathf.Lerp(0.45f, 0f, angle / 90f - 1f), 1f);
            turning.writing.gameObject.SetActive(angle < 90f); // the back is empty
            still.place.SetSiblingIndex(SheetsFrom);
            turning.place.SetSiblingIndex(SheetsFrom + 1);
        }

        static void Flat(Sheet sheet)
        {
            sheet.place.localRotation = Quaternion.identity;
            sheet.place.localScale = Vector3.one;
            sheet.writing.gameObject.SetActive(true);
        }

        const int SheetsFrom = 2; // after the fingers and the pad itself

        // ---------- What it looks like ----------

        void Build()
        {
            var font = Resources.Load<Font>("Notepad/Handwriting");
            if (pen == null && font != null) pen = TMP_FontAsset.CreateFontAsset(font); // without it: TextMesh Pro's own font
            flip = 1f;
            laid = false;

            view = new GameObject("Notepad Camera").AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.Depth; // on top of the picture that's there
            view.cullingMask = 1 << Layer;
            view.fieldOfView = 65f;
            view.nearClipPlane = 0.02f;
            view.farClipPlane = 2f;
            view.allowHDR = view.allowMSAA = false;

            var canvas = new GameObject("Pad", typeof(RectTransform), typeof(Canvas));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            pad = canvas.transform;
            pad.SetParent(view.transform, false);
            pad.localScale = Vector3.one * Scale;
            ((RectTransform)pad).sizeDelta = new Vector2(PageWidth, PageHeight);

            fingers = Picture("Fingers", pad, "Fingers", new Vector2(150f, -400f), new Vector2(560f, 560f));
            Picture("Back", pad, "Back", new Vector2(5f, -6f), new Vector2(PageWidth + 22f, PageHeight + 18f));
            top = MakeSheet();
            under = MakeSheet();
            Picture("Rings", pad, "Rings", new Vector2(0f, PageHeight * 0.5f), new Vector2(PageWidth, 70f));
            thumb = Picture("Thumb", pad, "Thumb", new Vector2(150f, -400f), new Vector2(560f, 560f));

            foreach (Transform part in pad.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = Layer;
            Write(top, current);
            Write(under, current);
        }

        Sheet MakeSheet()
        {
            var sheet = new Sheet { paper = Picture("Sheet", pad, "Paper", Vector2.zero, new Vector2(PageWidth, PageHeight)) };
            sheet.paper.color = Paper;
            sheet.place = sheet.paper.rectTransform;
            sheet.place.pivot = new Vector2(0.5f, 1f); // it hangs from the rings
            sheet.place.anchoredPosition = new Vector2(0f, PageHeight * 0.5f);
            sheet.writing = new GameObject("Writing", typeof(RectTransform)).GetComponent<RectTransform>();
            sheet.writing.SetParent(sheet.place, false);
            sheet.writing.anchorMin = Vector2.zero;
            sheet.writing.anchorMax = Vector2.one;
            sheet.writing.sizeDelta = Vector2.zero;
            return sheet;
        }

        void Write(Sheet sheet, DevKeys.Page page)
        {
            foreach (TMP_Text old in sheet.texts) Destroy(old.gameObject);
            sheet.texts.Clear();
            sheet.lines.Clear();
            if (page == null) return;

            Text(sheet, page.title, Red, 74f, Margin, -112f, PageWidth - Margin - 120f);
            for (int i = 0; i < page.lines.Count; i++)
            {
                DevKeys.Line line = page.lines[i];
                float y = FirstLine - i * LineHeight;
                Text(sheet, line.number.ToString(), Red, 54f, 28f, y, 40f);
                sheet.lines[line.number] = Text(sheet, line.text, Blue, 50f, Margin + 6f, y, PageWidth - Margin - 20f);
            }
            Text(sheet, "R. Alt + number", Pencil, 38f, 28f, -PageHeight + 62f, 230f);
            Text(sheet, $"Z X: turn    {pages.IndexOf(page) + 1}/{pages.Count}", Pencil, 38f, 28f, -PageHeight + 26f, 280f);
        }

        // Every line is a bit crooked, and always the same way.
        TMP_Text Text(Sheet sheet, string words, Color ink, float size, float x, float y, float width)
        {
            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.gameObject.layer = Layer;
            RectTransform place = text.rectTransform;
            place.SetParent(sheet.writing, false);
            place.anchorMin = place.anchorMax = new Vector2(0f, 1f);
            place.pivot = new Vector2(0f, 0.5f);
            int crooked = Mathf.Abs((int)(y * 7f + x * 3f)) + words.Length * 5;
            place.anchoredPosition = new Vector2(x + crooked % 7 - 3f, y + crooked % 5 - 2f);
            place.localRotation = Quaternion.Euler(0f, 0f, (crooked % 9 - 4f) * 0.25f);
            place.sizeDelta = new Vector2(width, LineHeight);
            if (pen != null) text.font = pen;
            text.fontSizeMax = size;
            text.fontSizeMin = size * 0.6f;
            text.enableAutoSizing = true; // a long line is written smaller
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.Left;
            text.color = ink;
            text.raycastTarget = false;
            text.text = words;
            sheet.texts.Add(text);
            return text;
        }

        static RawImage Picture(string name, Transform parent, string file, Vector2 middle, Vector2 size)
        {
            var picture = new GameObject(name, typeof(RectTransform)).AddComponent<RawImage>();
            picture.rectTransform.SetParent(parent, false);
            picture.rectTransform.anchoredPosition = middle;
            picture.rectTransform.sizeDelta = size;
            picture.texture = Resources.Load<Texture2D>("Notepad/" + file);
            picture.raycastTarget = false;
            return picture;
        }
    }
}
