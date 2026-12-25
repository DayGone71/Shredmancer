using System;
using System.Collections.Generic;
using Shredmancer.World;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shredmancer.Controls
{
    // A button that shows the key that does the same thing. Click it or press the key.
    // It isn't a Unity Button on purpose: those also react to Enter and Space, which are keys of their own here.
    public class KeyButton : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        static readonly Color Metal = new Color(0.17f, 0.145f, 0.15f), Edge = new Color(0.33f, 0.27f, 0.24f);
        static readonly Color Lit = new Color(0.62f, 0.30f, 0.05f);
        const float Margin = 6f, FlashSeconds = 0.25f;

        public Key key, otherKey;  // otherKey is for the numpad and such
        public bool? shift;        // null: it doesn't matter whether Shift is down

        Action pressed;
        Image plate, cap;
        TMP_Text capText, label;
        bool isOn, isUsable = true, isPointedAt, isPressedHere;
        float flash; // 1 right after it was pressed, then down to 0

        // Without a text, the key takes up the whole button.
        public static KeyButton Create(Transform parent, float x, float y, float width, float height, string capName, string text, Action pressed)
        {
            Image plate = Draw.NewImage("Button " + capName, parent, x, y, width, height, Metal);
            plate.raycastTarget = true;
            Draw.NewImage("Edge", plate.transform, 0f, height - 3f, width, 3f, Edge);

            var button = plate.gameObject.AddComponent<KeyButton>();
            button.plate = plate;
            button.pressed = pressed;
            float capHeight = Mathf.Min(height - 2f * Margin - 2f, 28f), capWidth = Mathf.Max(capHeight, 14f + 10f * capName.Length);
            if (text == null) capWidth = width - 2f * Margin;
            button.cap = Draw.NewImage("Key", plate.transform, Margin, (height - 3f - capHeight) * 0.5f, capWidth, capHeight, Draw.Bone);
            button.capText = Draw.NewText("Key Name", button.cap.transform, 0f, 0f, capWidth, capHeight, 17f, TextAlignmentOptions.Center);
            button.capText.color = Draw.Ink;
            button.capText.text = capName;
            float labelX = capWidth + 2f * Margin + 2f;
            button.label = Draw.ShrinkToFit(Draw.NewText("Label", plate.transform, labelX, 0f, width - labelX - 4f, height - 3f, 19f, TextAlignmentOptions.Left), 12f);
            button.label.text = text ?? "";
            button.Recolor();
            return button;
        }

        public void SetLabel(string text) => label.text = text;

        // Lit up, for a choice that's active.
        public void SetOn(bool on)
        {
            isOn = on;
            Recolor();
        }

        // Dark when pressing it would do nothing.
        public void SetUsable(bool usable)
        {
            isUsable = usable;
            Recolor();
        }

        // Fades only the key, for when the key does something else but the button can still be clicked.
        public void SetKeyWorks(bool works)
        {
            Color color = Draw.Bone;
            color.a = works ? 1f : 0.2f;
            cap.color = color;
        }

        // Does what the first button in the list with its key pressed does. False if there is none.
        public static bool HandleKeys(Keyboard kb, List<KeyButton> buttons)
        {
            foreach (KeyButton button in buttons)
            {
                if (!button.gameObject.activeInHierarchy || !button.IsKeyPressed(kb)) continue;
                button.Press();
                return true;
            }
            return false;
        }

        bool IsKeyPressed(Keyboard kb)
        {
            if (shift != null && shift != (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed)) return false;
            return (key != Key.None && kb[key].wasPressedThisFrame) || (otherKey != Key.None && kb[otherKey].wasPressedThisFrame);
        }

        void Press()
        {
            flash = 1f;
            Recolor();
            pressed();
        }

        // The click that closed the menu (F1) shouldn't press what was behind it.
        public void OnPointerDown(PointerEventData click) => isPressedHere = !GameMenu.IsOpen;

        public void OnPointerClick(PointerEventData click)
        {
            if (isPressedHere) Press();
        }

        public void OnPointerEnter(PointerEventData pointer)
        {
            isPointedAt = true;
            Recolor();
        }

        public void OnPointerExit(PointerEventData pointer)
        {
            isPointedAt = false;
            Recolor();
        }

        void OnDisable() => isPointedAt = false; // it doesn't hear the mouse leave while it's hidden

        void OnEnable()
        {
            if (plate != null) Recolor();
        }

        void Update()
        {
            if (flash <= 0f) return;
            flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime / FlashSeconds);
            Recolor();
        }

        void Recolor()
        {
            Color color = isOn ? Lit : Metal;
            if (isPointedAt) color = Color.Lerp(color, Draw.Bone, 0.18f);
            plate.color = Color.Lerp(color, Draw.Orange, flash * 0.7f);
            Color text = isOn ? Color.white : Draw.Bone;
            text.a = isUsable ? 1f : 0.35f;
            label.color = text;
        }
    }
}
