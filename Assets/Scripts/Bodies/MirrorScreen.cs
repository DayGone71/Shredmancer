using System.Collections.Generic;
using Shredmancer.Characters;
using Shredmancer.Room;
using Shredmancer.Talk;
using Shredmancer.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shredmancer.Bodies
{
    // Looking in a mirror: you, and next to you how you're doing. Your left is on the left, like in a real one.
    //   A D / arrows   turn around
    //   Space          breathe on the glass, and you can draw in the fog (see GlassDrawing). Again: it clears up
    //                  The skill tree shows there too, once there's something in SkillTree.txt
    //   E / Esc        step back
    // MirrorScreen.Open(player) works anywhere. That's how you'll see the tree without a mirror once you know how to breathe.
    public class MirrorScreen : MonoBehaviour
    {
        const int Layer = 30;                                             // only the mirror's own camera and lamps
        static readonly Vector3 Behind = new Vector3(0f, -500f, 0f);      // you stand far under the world, where nobody walks
        static readonly Vector2 GlassSize = new Vector2(702f, 936f);
        static readonly Color Bone = new Color(0.86f, 0.83f, 0.76f), Grey = new Color(0.62f, 0.60f, 0.58f);
        internal static readonly Color Finger = new Color(0.10f, 0.12f, 0.12f, 0.85f);
        const float FogSeconds = 1.1f, TurnSpeed = 130f, ViewAngle = 29f, NightAfter = 0.7f, NightIn = 1.6f;

        // CLAUDE WROTE THIS: a placeholder
        const string Keys = "Space    breathe on the glass          A D    turn          E    step back";
        // CLAUDE WROTE THIS: a placeholder
        const string FogKeys = "Click  circle      Drag  line      Right click  rub out      Space  clear      E  step back";

        class Bar
        {
            public Image fill;
            public TMP_Text number;
            public System.Func<float> value;
            public System.Func<Color> colour; // null: always the same
        }

        RoomPlayer player;
        WindmillBody you;
        List<Material> marks;
        RenderTexture picture;
        CanvasGroup fog;
        GlassDrawing drawing;
        MirrorSpot mirror;     // the one on the wall, or null
        Image night;           // the dark that comes when the shape is right
        TMP_Text keys;
        readonly List<Bar> bars = new List<Bar>();
        TMP_Text[] partNumbers;
        static TMP_FontAsset pen;
        float turned, breathing;
        float darkening;
        bool fogged, closing, called;
        int openedFrame;

        public static bool IsOpen { get; private set; }

        // file and part: a line to show under the glass, from StreamingAssets/Talk.
        public static void Open(RoomPlayer player, string file = null, string part = null, MirrorSpot mirror = null)
        {
            if (IsOpen) return;
            var screen = new GameObject("Mirror Screen").AddComponent<MirrorScreen>();
            screen.player = player;
            screen.mirror = mirror;
            screen.openedFrame = Time.frameCount;
            IsOpen = true;
            player.enabled = false; // which also stops the clock
            player.hud.gameObject.SetActive(false);
            screen.StandInFront();
            TalkScript.Part words = file == null ? null : TalkScript.Load(file).Get(part);
            screen.Build(words != null && words.lines.Count > 0 ? words.lines[0].text : "");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => IsOpen = false;

        void OnDestroy()
        {
            IsOpen = false;
            if (you != null) Destroy(you.gameObject);
            if (marks != null) foreach (Material material in marks) Destroy(material);
            if (picture != null)
            {
                picture.Release();
                Destroy(picture);
            }
        }

        // ---------- Every frame ----------

        void Update()
        {
            if (closing) // a frame later, so the same E doesn't bring you straight back
            {
                if (player != null)
                {
                    player.hud.gameObject.SetActive(true);
                    player.hud.ShowWallet();
                    player.enabled = true;
                }
                Destroy(gameObject);
                if (called)
                {
                    drawing.WipeAll(); // so it takes a new drawing to call them again
                    MirrorGuest.Call(mirror, player, true);
                }
                return;
            }
            if (called) // the mirror goes dark, and then you're back in the room
            {
                darkening += Time.deltaTime;
                night.color = new Color(0f, 0f, 0f, Mathf.Clamp01((darkening - NightAfter) / NightIn));
                if (darkening > NightAfter + NightIn + 0.4f) closing = true;
                return;
            }

            foreach (Bar bar in bars)
            {
                float value = bar.value();
                bar.fill.rectTransform.anchorMax = new Vector2(value / 100f, 1f);
                if (bar.colour != null) bar.fill.color = bar.colour();
                SetText(bar.number, Mathf.RoundToInt(value).ToString());
            }
            for (int i = 0; i < partNumbers.Length; i++)
            {
                float condition = PlayerBody.State.condition[i];
                SetText(partNumbers[i], $"{BodyRules.Parts[i]}  {Mathf.RoundToInt(condition)}");
                partNumbers[i].color = Color.Lerp(BodyFigure.Colour(condition), Bone, 0.35f);
            }
            fog.alpha = Mathf.MoveTowards(fog.alpha, fogged ? 1f : 0f, Time.deltaTime / FogSeconds);

            Keyboard kb = Keyboard.current;
            float turn = 0f;
            if (kb != null && !GameMenu.IsOpen && Time.frameCount > openedFrame)
            {
                turn = (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f) - (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f);
                if (kb.spaceKey.wasPressedThisFrame) fogged = !fogged;
                if (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) closing = true;
            }
            Mouse mouse = Mouse.current;
            if (fogged && fog.alpha > 0.5f && mouse != null && !GameMenu.IsOpen) drawing.Draw(mouse);
            else drawing.LetGo();
            if (!closing && mirror != null && PersonBuilder.Ready && drawing.IsTheShape) called = true;
            SetText(keys, fogged ? FogKeys : Keys);
            if (you == null) return;
            turned += turn * TurnSpeed * Time.deltaTime;
            breathing += Time.deltaTime * Mathf.Lerp(3.5f, 1.4f, PlayerBody.Breath / 100f);
            Vector3 swim = PlayerBody.Swim;
            you.transform.localRotation = Quaternion.Euler(0f, turned, swim.z * 0.6f);
            you.Pose(0f, 0.015f + 0.01f * Mathf.Sin(breathing), 0f); // the chest and head move a little
        }

        static void SetText(TMP_Text text, string words)
        {
            if (text.text != words) text.text = words;
        }

        // ---------- You ----------

        void StandInFront()
        {
            picture = new RenderTexture(900, 1200, 24) { antiAliasing = 4 };
            Camera view = new GameObject("Mirror Camera").AddComponent<Camera>();
            view.transform.SetParent(transform, false);
            view.transform.position = Behind + new Vector3(0f, 1.1f, 4.6f);
            view.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            view.fieldOfView = ViewAngle;
            view.nearClipPlane = 0.3f;
            view.farClipPlane = 12f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.085f, 0.095f, 0.085f);
            view.cullingMask = 1 << Layer;
            view.targetTexture = picture;

            // The bulb over the mirror, and a bit of the hallway behind you.
            Lamp(new Vector3(-0.5f, 2.7f, 1.9f), new Color(0.98f, 0.94f, 0.76f), 1.5f, 6f);
            Lamp(new Vector3(1.6f, 1.2f, 1.8f), new Color(0.55f, 0.62f, 0.60f), 0.8f, 5f);
            Lamp(new Vector3(0.9f, 2.0f, -1.7f), new Color(0.85f, 0.36f, 0.24f), 1.3f, 4f);
            foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) light.cullingMask &= ~(1 << Layer); // the sun and moon reach everywhere

            if (!PersonBuilder.Ready)
            {
                Debug.LogWarning("[Body] There's nobody in the mirror yet: run Shredmancer > Scenes > Create Character Creator Scene once.");
                return;
            }
            PersonRecipe recipe = BodyLooks.Trained(CharacterCreator.Saved() ?? new PersonRecipe());
            you = PersonBuilder.Build(recipe);
            marks = BodyLooks.Mark(you, recipe.skin);
            you.transform.position = Behind;
            // Whoever you are, you fit from boots to hair.
            float tall = you.GetComponent<Person>().height;
            view.transform.position = Behind + new Vector3(0f, tall * 0.53f, tall * 0.60f / Mathf.Tan(ViewAngle * 0.5f * Mathf.Deg2Rad));
            foreach (Transform part in you.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = Layer;
            you.Pose(0f, 0f, 0f);
            var hair = you.GetComponentInChildren<HairStrands>();
            if (hair != null) hair.Restart(); // you were moved here in one go
        }

        void Lamp(Vector3 place, Color colour, float strength, float range)
        {
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.position = Behind + place;
            lamp.type = LightType.Point;
            lamp.color = colour;
            lamp.intensity = strength;
            lamp.range = range;
            lamp.cullingMask = 1 << Layer;
            lamp.renderMode = LightRenderMode.ForcePixel;
        }

        // ---------- The screen ----------

        void Build(string line)
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 5; // under the menu
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            Image dark = Box("Dark", canvas.transform, new Color(0.02f, 0.02f, 0.025f, 0.93f));
            Stretch(dark.rectTransform);

            var middle = new Vector2(0.5f, 0.5f);
            RectTransform hung = Place("Mirror", canvas.transform, middle, new Vector2(-440f, 20f), GlassSize);
            var glass = Picture("Glass", hung, picture);
            glass.uvRect = new Rect(1f, 0f, -1f, 1f); // swaps left and right, like a mirror does
            Picture("Dirt", hung, Resources.Load<Texture2D>("Body/Glass"));

            RawImage breath = Picture("Fog", hung, Resources.Load<Texture2D>("Body/Fog"));
            fog = breath.gameObject.AddComponent<CanvasGroup>();
            fog.alpha = 0f;
            var font = Resources.Load<Font>("Notepad/Handwriting");
            if (pen == null && font != null) pen = TMP_FontAsset.CreateFontAsset(font); // without it: TextMesh Pro's own font
            DrawTree(breath.rectTransform);
            drawing = GlassDrawing.Create(breath.rectTransform);

            night = Box("Night", hung, new Color(0f, 0f, 0f, 0f));
            Stretch(night.rectTransform);

            // The frame goes a little outside the glass.
            RawImage frame = Picture("Frame", hung, Resources.Load<Texture2D>("Body/Frame"));
            frame.rectTransform.sizeDelta = GlassSize * 0.14f;

            Numbers(canvas.transform);
            Text("Line", canvas.transform, middle, new Vector2(440f, -395f), new Vector2(860f, 90f), 32f, TextAlignmentOptions.Left, Bone).text = line;
            keys = Text("Keys", canvas.transform, middle, new Vector2(440f, -480f), new Vector2(860f, 36f), 24f, TextAlignmentOptions.Left, Grey);
        }

        void Numbers(Transform canvas)
        {
            var middle = new Vector2(0.5f, 0.5f);
            Text("Inside", canvas, middle, new Vector2(210f, 440f), new Vector2(400f, 50f), 36f, TextAlignmentOptions.Left, Bone).text = BodyRules.Inside;
            BodyState body = PlayerBody.State;
            AddBar(canvas, 380f, BodyRules.Energy, new Color(0.88f, 0.32f, 0.30f), () => body.energy);
            AddBar(canvas, 310f, BodyRules.Food, Color.white, () => body.food, () => BodyFigure.FoodColour(body.foodQuality));
            AddBar(canvas, 240f, BodyRules.Stamina, new Color(0.55f, 0.74f, 0.82f), () => body.stamina);
            AddBar(canvas, 170f, BodyRules.Calm, new Color(0.45f, 0.66f, 0.50f), () => PlayerBody.CalmNow);
            AddBar(canvas, 100f, BodyRules.Buzz, Color.white, () => body.buzz, () => BodyFigure.BuzzColour(body.buzz));

            Text("Outside", canvas, middle, new Vector2(210f, -10f), new Vector2(400f, 50f), 36f, TextAlignmentOptions.Left, Bone).text = BodyRules.Outside;
            AddBar(canvas, -70f, BodyRules.Strength, new Color(0.72f, 0.68f, 0.60f), () => body.strength);

            BodyFigure.Create(canvas, middle, new Vector2(690f, 160f), 640f);
            partNumbers = new TMP_Text[BodyRules.Parts.Length];
            for (int i = 0; i < partNumbers.Length; i++)
                partNumbers[i] = Text(BodyRules.Parts[i], canvas, middle, new Vector2(i % 2 == 0 ? 120f : 340f, -150f - i / 2 * 48f), new Vector2(220f, 40f), 28f, TextAlignmentOptions.Left, Bone);
        }

        void AddBar(Transform canvas, float y, string name, Color colour, System.Func<float> value, System.Func<Color> changing = null)
        {
            var middle = new Vector2(0.5f, 0.5f);
            Text(name, canvas, middle, new Vector2(110f, y), new Vector2(200f, 44f), 30f, TextAlignmentOptions.Left, Bone).text = name;
            Image back = Box("Bar", canvas, new Color(1f, 1f, 1f, 0.10f));
            back.rectTransform.anchorMin = back.rectTransform.anchorMax = middle;
            back.rectTransform.anchoredPosition = new Vector2(320f, y);
            back.rectTransform.sizeDelta = new Vector2(230f, 16f);
            Image fill = Box("Fill", back.transform, colour);
            Stretch(fill.rectTransform);
            bars.Add(new Bar { fill = fill, value = value, colour = changing, number = Text("Number", canvas, middle, new Vector2(480f, y), new Vector2(70f, 40f), 28f, TextAlignmentOptions.Right, Grey) });
        }

        // ---------- The skill tree, drawn in the fog with a finger ----------

        void DrawTree(RectTransform glass)
        {
            List<SkillTree.Branch> branches = SkillTree.Load();
            if (branches.Count == 0) return; // nothing written yet: the glass is all yours
            var root = new Vector2(0f, -385f);
            const float bottom = -205f, top = 330f, side = 265f;
            Texture2D ring = Resources.Load<Texture2D>("Body/Ring");
            for (int i = 0; i < branches.Count; i++)
            {
                SkillTree.Branch branch = branches[i];
                float across = branches.Count == 1 ? 0f : Mathf.Lerp(-1f, 1f, i / (branches.Count - 1f));
                float width = Mathf.Min(170f, 2f * side / Mathf.Max(1, branches.Count - 1) - 8f);
                // The outer branches start lower and end lower, so together they make a crown.
                float lowest = bottom - 50f * across * across, highest = top - 110f * across * across;
                float step = Mathf.Min(170f, (highest - lowest) / Mathf.Max(1, branch.skills.Count - 1));
                Vector2 from = root;
                for (int k = 0; k < branch.skills.Count; k++)
                {
                    float share = branch.skills.Count == 1 ? 1f : k / (branch.skills.Count - 1f);
                    var at = new Vector2(across * side * Mathf.Lerp(0.72f, 1f, share) + Shake(i, k) * 9f, lowest + k * step + Shake(k, i) * 7f);
                    const float size = 62f;
                    bool named = branch.skills[k].name != "";
                    Line(glass, from, at, k == 0 ? 42f : size * 0.46f, size * 0.46f + (named ? 38f : 0f)); // the name goes in the gap
                    RawImage circle = Picture("Skill", glass, ring);
                    Pin(circle.rectTransform, at, new Vector2(size, size));
                    circle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Shake(i, k + 7) * 180f);
                    circle.color = Finger;
                    if (named) Written(glass, branch.skills[k].name, at + new Vector2(0f, -46f), width, 34f);
                    from = at;
                }
                if (branch.name != "") Written(glass, branch.name, from + new Vector2(0f, 58f), width, 46f);
            }
            RawImage trunk = Picture("You", glass, ring);
            Pin(trunk.rectTransform, root, new Vector2(84f, 84f));
            trunk.color = Finger;
        }

        void Line(Transform glass, Vector2 from, Vector2 to, float gapFrom, float gapTo)
        {
            Vector2 way = (to - from).normalized;
            from += way * gapFrom;
            to -= way * gapTo;
            RawImage line = Picture("Line", glass, Resources.Load<Texture2D>("Body/Stroke"));
            Pin(line.rectTransform, (from + to) * 0.5f, new Vector2(Mathf.Max(1f, (to - from).magnitude), 9f));
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            line.color = Finger;
        }

        void Written(Transform glass, string words, Vector2 at, float width, float size)
        {
            TMP_Text text = Text("Name", glass, new Vector2(0.5f, 0.5f), at, new Vector2(width, size * 1.2f), size, TextAlignmentOptions.Center, Finger);
            if (pen != null) text.font = pen;
            text.fontSizeMax = size;
            text.fontSizeMin = size * 0.5f;
            text.enableAutoSizing = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.text = words;
        }

        // -1 to 1, always the same for the same skill.
        static float Shake(int a, int b) => Mathf.Sin(a * 12.9f + b * 78.2f + 1f);

        // ---------- Small parts ----------

        static RectTransform Place(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var place = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            place.SetParent(parent, false);
            place.anchorMin = place.anchorMax = anchor;
            place.anchoredPosition = position;
            place.sizeDelta = size;
            return place;
        }

        static void Stretch(RectTransform place)
        {
            place.anchorMin = Vector2.zero;
            place.anchorMax = Vector2.one;
            place.anchoredPosition = place.sizeDelta = Vector2.zero;
        }

        internal static void Pin(RectTransform place, Vector2 at, Vector2 size)
        {
            place.anchorMin = place.anchorMax = new Vector2(0.5f, 0.5f);
            place.anchoredPosition = at;
            place.sizeDelta = size;
        }

        static Image Box(string name, Transform parent, Color colour)
        {
            var box = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            box.rectTransform.SetParent(parent, false);
            box.color = colour;
            box.raycastTarget = false;
            return box;
        }

        internal static RawImage Picture(string name, Transform parent, Texture texture)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<RawImage>();
            image.rectTransform.SetParent(parent, false);
            Stretch(image.rectTransform);
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        static TMP_Text Text(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment, Color colour)
        {
            var text = Place(name, parent, anchor, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = colour;
            text.raycastTarget = false;
            return text;
        }
    }
}
