using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Characters
{
    // Draws the creator's screen: the steps with their sliders, arrows and colour squares on the left, buttons at the bottom.
    public class CreatorPanel : MonoBehaviour
    {
        const float Width = 620f, RowHeight = 50f, Left = 40f;

        static readonly Color Ink = new Color(0.88f, 0.84f, 0.76f), Dim = new Color(0.20f, 0.17f, 0.21f), Blood = new Color(0.62f, 0.08f, 0.10f);

        public event Action Changed;     // a slider or arrow was used
        public event Action HairChanged; // the same, but only the hair has to grow again
        public event Action<int> Opened; // another step
        public event Action Finished;    // Done on the last step

        PersonRecipe recipe;
        PersonParts parts;
        RectTransform rows;
        TMP_Text nameText;
        int tab;
        HairChair chair;
        TMP_Text nextText;
        readonly List<Action> refresh = new List<Action>();
        readonly List<Image> tabButtons = new List<Image>();

        public int Step => tab;

        public void Build(PersonParts box, HairChair barber, params (string label, Action click)[] buttons)
        {
            parts = box;
            chair = barber;
            Box("Panel", transform, new Vector2(0f, 0f), new Vector2(Width + Left * 2f, 1080f), new Color(0.05f, 0.04f, 0.055f, 0.86f)).raycastTarget = true;
            nameText = Label("Name", transform, new Vector2(Left, 24f), new Vector2(Width, 60f), 46f, "");

            float tabWidth = Width / CreatorControls.Tabs.Length;
            for (int i = 0; i < CreatorControls.Tabs.Length; i++)
            {
                int which = i;
                tabButtons.Add(Push(CreatorControls.Tabs[i], transform, new Vector2(Left + i * tabWidth, 100f), new Vector2(tabWidth - 8f, 52f), () => Open(which)));
            }

            rows = Rect("Rows", transform, new Vector2(Left, 180f), new Vector2(Width, 860f));

            Bottom(Push("Back", transform, Vector2.zero, new Vector2(150f, 58f), () => Open(Mathf.Max(0, tab - 1))), 740f);
            Image next = Push("Next", transform, Vector2.zero, new Vector2(150f, 58f), Next);
            nextText = next.GetComponentInChildren<TMP_Text>();
            Bottom(next, 902f);

            // From the bottom up, in the corner of the screen.
            for (int i = 0; i < buttons.Length; i++)
            {
                RectTransform button = Push(buttons[i].label, transform, Vector2.zero, new Vector2(330f, 58f), buttons[i].click).rectTransform;
                button.anchorMin = button.anchorMax = button.pivot = new Vector2(1f, 0f);
                button.anchoredPosition = new Vector2(-40f, 40f + (buttons.Length - 1 - i) * 68f);
            }
        }

        static void Bottom(Image button, float x)
        {
            RectTransform place = button.rectTransform;
            place.anchorMin = place.anchorMax = place.pivot = Vector2.zero;
            place.anchoredPosition = new Vector2(x, 40f);
        }

        void Next()
        {
            if (tab < CreatorControls.Tabs.Length - 1) Open(tab + 1);
            else Finished?.Invoke();
        }

        public void Show(PersonRecipe person)
        {
            recipe = person;
            nameText.text = person.name;
            Fill();
        }

        void Open(int which)
        {
            tab = which;
            Fill();
            Opened?.Invoke(tab);
        }

        void Fill()
        {
            nextText.text = tab < CreatorControls.Tabs.Length - 1 ? "Next" : "Done";
            for (int i = 0; i < tabButtons.Count; i++) tabButtons[i].color = i == tab ? Blood : Dim;
            foreach (Transform row in rows) Destroy(row.gameObject);
            refresh.Clear();

            float y = 0f;
            List<CreatorControls.Control> controls;
            switch (tab)
            {
                case CreatorControls.BodyStep: controls = CreatorControls.Body(); break;
                case CreatorControls.FaceStep: controls = CreatorControls.Face(parts); break;
                case CreatorControls.HairStep: controls = CreatorControls.Hair(); break;
                default: controls = CreatorControls.Clothes(parts); break;
            }
            foreach (CreatorControls.Control control in controls) y += BuildRow(control, y);
            if (tab == CreatorControls.HairStep) BuildBarber(y + 6f);
            Refresh();
        }

        void Refresh()
        {
            foreach (Action update in refresh) update();
        }

        void Use(Action change, bool onlyHair = false)
        {
            change();
            Refresh();
            if (onlyHair) HairChanged?.Invoke();
            else Changed?.Invoke();
        }

        // The barber's corner: what you work on, the tool in your hand, and what happens at the press of a button.
        void BuildBarber(float y)
        {
            Row(HairChair.RegionNames, y, i => (int)chair.region == i, i => chair.region = (HairRegion)i);
            Row(HairChair.ToolNames, y + 54f, i => (int)chair.tool == i, i => chair.tool = (HairChair.Tool)i);

            float width = Width / 5f;
            Image grow = Push("Grow", rows, new Vector2(0f, y + 108f), new Vector2(width - 6f, 48f), () => { });
            grow.gameObject.AddComponent<HoldButton>().held = (seconds, started) =>
            {
                chair.Grow(seconds, started);
                if (started) Refresh();
            };
            Push("Buzz", rows, new Vector2(width, y + 108f), new Vector2(width - 6f, 48f), chair.BuzzAll);
            Push("Wash", rows, new Vector2(width * 2f, y + 108f), new Vector2(width - 6f, 48f), chair.Wash);
            Push("Undo", rows, new Vector2(width * 3f, y + 108f), new Vector2(width - 6f, 48f), chair.Undo);
            Push("Sweep", rows, new Vector2(width * 4f, y + 108f), new Vector2(width - 6f, 48f), chair.Sweep);
            TMP_Text hint = Label("Hint", rows, new Vector2(0f, y + 162f), new Vector2(Width, 34f), 22f, "");
            refresh.Add(() => hint.text = HairChair.Hints[(int)chair.tool]);
        }

        void Row(string[] names, float y, Func<int, bool> chosen, Action<int> choose)
        {
            float width = Width / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                int which = i;
                Image button = Push(names[i], rows, new Vector2(i * width, y), new Vector2(width - 6f, 48f), () => { choose(which); Refresh(); });
                refresh.Add(() => button.color = chosen(which) ? Blood : Dim);
            }
        }

        float BuildRow(CreatorControls.Control control, float y)
        {
            Label(control.label, rows, new Vector2(0f, y), new Vector2(190f, RowHeight), 28f, control.label);
            switch (control)
            {
                case CreatorControls.SliderControl slider: BuildSlider(slider, y); break;
                case CreatorControls.PickControl pick: BuildPick(pick, y); break;
                case CreatorControls.ColourControl colour: return BuildColours(colour, y);
            }
            return RowHeight + 5f;
        }

        void BuildSlider(CreatorControls.SliderControl control, float y)
        {
            const float x = 200f, width = Width - x, knob = 22f;
            RectTransform area = Rect(control.label + " slider", rows, new Vector2(x, y + 6f), new Vector2(width, RowHeight - 12f));
            Image groove = Box("Groove", area, new Vector2(0f, 14f), new Vector2(width, 10f), Dim);
            groove.raycastTarget = true;
            RectTransform travel = Rect("Travel", area, new Vector2(knob / 2f, 0f), new Vector2(width - knob, RowHeight - 12f));
            Image handle = Box("Knob", travel, Vector2.zero, new Vector2(knob, 0f), Ink);
            handle.raycastTarget = true;
            handle.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            var slider = area.gameObject.AddComponent<Slider>();
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.navigation = new Navigation { mode = Navigation.Mode.None }; // the keys turn the person instead
            slider.minValue = control.low;
            slider.maxValue = control.high;
            slider.SetValueWithoutNotify(control.get(recipe));
            handle.rectTransform.sizeDelta = new Vector2(knob, 0f);
            handle.rectTransform.anchoredPosition = Vector2.zero;
            refresh.Add(() => slider.SetValueWithoutNotify(control.get(recipe)));
            slider.onValueChanged.AddListener(value => Use(() => control.set(recipe, value), tab == CreatorControls.HairStep));
        }

        void BuildPick(CreatorControls.PickControl control, float y)
        {
            const float x = 200f, arrow = 48f;
            TMP_Text value = Label("Value", rows, new Vector2(x + arrow, y), new Vector2(Width - x - arrow * 2f, RowHeight), 28f, "");
            value.alignment = TextAlignmentOptions.Center;
            refresh.Add(() => value.text = control.names[Mathf.Clamp(control.get(recipe), 0, control.names.Length - 1)]);
            Push("<", rows, new Vector2(x, y + 2f), new Vector2(arrow, RowHeight - 6f), () => Step(-1));
            Push(">", rows, new Vector2(Width - arrow, y + 2f), new Vector2(arrow, RowHeight - 6f), () => Step(1));

            void Step(int by) => Use(() => control.set(recipe, (control.get(recipe) + by + control.names.Length) % control.names.Length), tab == CreatorControls.HairStep);
        }

        float BuildColours(CreatorControls.ColourControl control, float y)
        {
            const float x = 200f, size = 46f, gap = 6f;
            const int perRow = 8;
            for (int i = 0; i < control.colours.Length; i++)
            {
                Color colour = control.colours[i];
                var place = new Vector2(x + i % perRow * (size + gap), y + i / perRow * (size + gap));
                Image frame = Box("Frame", rows, place - Vector2.one * 3f, Vector2.one * (size + 6f), Ink);
                Push("", rows, place, Vector2.one * size, () => Use(() => control.set(recipe, colour))).color = colour;
                refresh.Add(() => frame.enabled = Near(control.get(recipe), colour));
            }
            return ((control.colours.Length - 1) / perRow + 1) * (size + gap) + 8f;
        }

        static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.02f;

        // ---------- Pieces. Positions count from the top left, y down. ----------

        Image Push(string label, Transform parent, Vector2 position, Vector2 size, Action click)
        {
            Image back = Box(label, parent, position, size, Dim);
            back.raycastTarget = true;
            var button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => click());
            if (label.Length > 0) Label("Label", back.transform, Vector2.zero, size, 26f, label).alignment = TextAlignmentOptions.Center;
            return back;
        }

        static Image Box(string name, Transform parent, Vector2 position, Vector2 size, Color colour)
        {
            var image = Rect(name, parent, position, size).gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        static TMP_Text Label(string name, Transform parent, Vector2 position, Vector2 size, float fontSize, string words)
        {
            var text = Rect(name, parent, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            text.text = words;
            text.fontSize = fontSize;
            text.color = Ink;
            text.alignment = TextAlignmentOptions.Left;
            text.raycastTarget = false;
            return text;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(position.x, -position.y);
            rect.sizeDelta = size;
            return rect;
        }
    }
}
