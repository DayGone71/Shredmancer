using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Controls
{
    // A framed box of buttons that belong together, with a title. Buttons fill it row by row.
    public class ButtonGroup
    {
        const float Padding = 10f, TitleHeight = 28f, Gap = 6f, ButtonHeight = 40f;

        public readonly RectTransform rect;
        readonly List<KeyButton> all;
        readonly int columns;
        readonly float columnWidth;
        readonly TMP_Text title;
        int count;

        public static float HeightFor(int rows) => TitleHeight + rows * (ButtonHeight + Gap) + Padding - Gap + 2f;

        // Every button is also added to the list, so the screen can check their keys.
        public ButtonGroup(Transform parent, List<KeyButton> all, float x, float y, float width, int columns, int rows, string name)
        {
            this.all = all;
            this.columns = columns;
            columnWidth = (width - 2f * Padding + Gap) / columns - Gap;
            rect = Draw.NewImage(name, parent, x, y, width, HeightFor(rows), new Color(1f, 1f, 1f, 0.045f)).rectTransform;
            Draw.NewImage("Edge", rect, 0f, 0f, width, 2f, new Color(1f, 0.55f, 0.1f, 0.45f));
            title = Draw.NewText("Title", rect, Padding, 2f, width - 2f * Padding, TitleHeight - 2f, 15f, TextAlignmentOptions.Left);
            SetTitle(name);
        }

        // hint comes after the name, in grey.
        public void SetTitle(string name, string hint = "") => title.text = $"{name}     <color=#999999>{hint}</color>";

        public KeyButton Add(Key key, string cap, string label, Action pressed, Key otherKey = Key.None)
        {
            Vector2 place = NextPlace();
            KeyButton button = KeyButton.Create(rect, place.x, place.y, columnWidth, ButtonHeight, cap, label, pressed);
            Keep(button, key, otherKey);
            return button;
        }

        // Something you turn down and up, with what it is now in between. Returns that text.
        public TMP_Text AddDial(Key down, string downCap, Key up, string upCap, Action<int> turn, Key otherDown = Key.None, Key otherUp = Key.None)
        {
            const float Side = 44f;
            Vector2 place = NextPlace();
            Keep(KeyButton.Create(rect, place.x, place.y, Side, ButtonHeight, downCap, null, () => turn(-1)), down, otherDown);
            Keep(KeyButton.Create(rect, place.x + columnWidth - Side, place.y, Side, ButtonHeight, upCap, null, () => turn(1)), up, otherUp);
            TMP_Text text = Draw.ShrinkToFit(Draw.NewText("Dial", rect, place.x + Side + 2f, place.y, columnWidth - 2f * Side - 4f, ButtonHeight - 3f, 19f, TextAlignmentOptions.Center), 12f);
            text.color = Draw.Bone;
            return text;
        }

        Vector2 NextPlace()
        {
            int column = count % columns, row = count / columns;
            count++;
            return new Vector2(Padding + column * (columnWidth + Gap), TitleHeight + row * (ButtonHeight + Gap));
        }

        void Keep(KeyButton button, Key key, Key otherKey)
        {
            button.key = key;
            button.otherKey = otherKey;
            all.Add(button);
        }
    }
}
