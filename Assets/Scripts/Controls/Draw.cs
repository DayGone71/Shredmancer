using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Controls
{
    // Makes the pieces of a screen that's built from code. The canvas is 1920 x 1080.
    // x and y count from the top left corner of the parent, y downwards.
    public static class Draw
    {
        public static readonly Color Orange = new Color(1f, 0.55f, 0.1f), Bone = new Color(0.86f, 0.83f, 0.76f);
        public static readonly Color Faint = new Color(1f, 1f, 1f, 0.5f), Ink = new Color(0.07f, 0.05f, 0.05f);

        // The whole screen, in the middle of the canvas if the window has another shape.
        public static RectTransform NewScreen(string name, Transform canvas)
        {
            RectTransform root = NewRect(name, canvas, 0f, 0f, 1920f, 1080f);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;
            return root;
        }

        public static RectTransform NewRect(string name, Transform parent, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        public static Image NewImage(string name, Transform parent, float x, float y, float width, float height, Color color)
        {
            var image = NewRect(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static TMP_Text NewText(string name, Transform parent, float x, float y, float width, float height, float size, TextAlignmentOptions alignment)
        {
            var text = NewRect(name, parent, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate; // cut off instead of spilling over what's next to it
            text.raycastTarget = false;
            text.text = "";
            return text;
        }

        // Shrinks the text when it doesn't fit.
        public static TMP_Text ShrinkToFit(TMP_Text text, float smallest)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = smallest;
            text.fontSizeMax = text.fontSize;
            return text;
        }
    }
}
