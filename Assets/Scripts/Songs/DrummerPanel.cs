using System;
using System.Collections.Generic;
using Shredmancer.Controls;
using Shredmancer.Music;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shredmancer.Songs
{
    // The box the drummer sits in while he's offering parts: what he plays, and what you can say to him.
    // It only shows a DrummerVisit. The Composer does what the buttons say.
    public class DrummerPanel
    {
        const int MostIdeas = 3;
        const float Width = 800f, Border = 3f, HeaderHeight = 40f, Side = 14f, Inside = Width - 2f * Side;

        // What the buttons do.
        public class Actions
        {
            public Action<int> select;             // one of the ideas
            public Action<DrumLayer> change, keep; // try something else there, or leave it as it is
            public Action<bool> busier;            // false = calmer
            public Action moreIdeas, takeBack, accept, sendAway;
        }

        static readonly (DrumLayer layer, string name, Key key)[] Layers =
        {
            (DrumLayer.Kicks, "Kicks", Key.K), (DrumLayer.Snare, "Snare", Key.S), (DrumLayer.Cymbals, "Cymbals", Key.C),
            (DrumLayer.Crashes, "Crashes", Key.A), (DrumLayer.Fill, "Fill", Key.F)
        };

        public readonly List<KeyButton> buttons = new List<KeyButton>();
        readonly GameObject box;
        readonly TMP_Text header, line, opinion;
        readonly TMP_Text[] descriptions = new TMP_Text[Layers.Length];
        readonly KeyButton[] keeps = new KeyButton[Layers.Length];
        readonly KeyButton[] ideas = new KeyButton[MostIdeas];
        readonly KeyButton takeBack;

        public DrummerPanel(Transform parent, float x, float y, float height, Actions actions)
        {
            Image frame = Draw.NewImage("Drummer", parent, x, y, Width, height, Draw.Orange);
            box = frame.gameObject;
            Transform root = frame.transform;
            Draw.NewImage("Inside", root, Border, HeaderHeight, Width - 2f * Border, height - HeaderHeight - Border, new Color(0.09f, 0.065f, 0.06f));
            header = Draw.ShrinkToFit(Draw.NewText("Header", root, Side, 0f, Inside, HeaderHeight, 23f, TextAlignmentOptions.Left), 14f);
            header.color = Draw.Ink;

            float top = HeaderHeight + 8f, third = (Inside - 12f) / 3f;
            for (int i = 0; i < MostIdeas; i++)
            {
                int index = i;
                ideas[i] = Add(Side + i * (third + 6f), top, third, 40f, Key.Digit1 + i, (i + 1).ToString(), "", () => actions.select(index));
            }
            line = Draw.ShrinkToFit(Draw.NewText("Line", root, Side, top + 44f, Inside, 26f, 19f, TextAlignmentOptions.Left), 13f);
            line.color = Draw.Orange;
            opinion = Draw.NewText("Opinion", root, Side, top + 68f, Inside, 22f, 16f, TextAlignmentOptions.Left);
            opinion.color = Draw.Faint;

            top += 94f;
            for (int i = 0; i < Layers.Length; i++, top += 36f)
            {
                (DrumLayer layer, string name, Key key) = Layers[i];
                TMP_Text label = Draw.NewText("Layer", root, Side, top, 90f, 32f, 18f, TextAlignmentOptions.Left);
                label.text = name;
                descriptions[i] = Draw.ShrinkToFit(Draw.NewText("Description", root, Side + 90f, top, 290f, 32f, 18f, TextAlignmentOptions.Left), 12f);
                descriptions[i].color = Draw.Bone;
                Add(Side + 390f, top, 180f, 32f, key, key.ToString(), "Try another", () => actions.change(layer)).shift = false;
                keeps[i] = Add(Side + 576f, top, Inside - 576f, 32f, key, "Shift " + key, "Keep it", () => actions.keep(layer));
                keeps[i].shift = true;
            }

            top += 8f;
            float quarter = (Inside - 18f) / 4f;
            Add(Side, top, quarter, 38f, Key.LeftArrow, "Left", "Calmer", () => actions.busier(false));
            Add(Side + quarter + 6f, top, quarter, 38f, Key.RightArrow, "Right", "Busier", () => actions.busier(true));
            Add(Side + 2f * (quarter + 6f), top, quarter, 38f, Key.V, "V", "New ideas", actions.moreIdeas);
            takeBack = Add(Side + 3f * (quarter + 6f), top, quarter, 38f, Key.U, "U", "Take it back", actions.takeBack);

            top += 44f;
            float half = (Inside - 6f) / 2f;
            KeyButton accept = Add(Side, top, half, 44f, Key.Enter, "Enter", "Keep this part", actions.accept);
            accept.otherKey = Key.NumpadEnter;
            accept.SetOn(true);
            Add(Side + half + 6f, top, half, 44f, Key.Escape, "Esc", "Send him away", actions.sendAway);
            box.SetActive(false);
        }

        KeyButton Add(float x, float y, float width, float height, Key key, string cap, string label, Action pressed)
        {
            KeyButton button = KeyButton.Create(box.transform, x, y, width, height, cap, label, pressed);
            button.key = key;
            buttons.Add(button);
            return button;
        }

        // null puts it away.
        public void Show(DrummerVisit visit)
        {
            box.SetActive(visit != null);
            if (visit == null) return;

            header.text = $"<b>{visit.DrummerName.ToUpperInvariant()} IS HERE</b>     trying drums to \"{visit.riffName}\"";
            for (int i = 0; i < ideas.Length; i++)
            {
                ideas[i].gameObject.SetActive(i < visit.Count);
                if (i >= visit.Count) continue;
                ideas[i].SetLabel(visit.Title(i));
                ideas[i].SetOn(i == visit.Selected);
            }
            line.text = $"\"{visit.Line}\"";
            opinion.text = visit.Opinion;
            for (int i = 0; i < Layers.Length; i++)
            {
                bool kept = visit.IsKept(Layers[i].layer);
                descriptions[i].text = visit.Describe(Layers[i].layer);
                keeps[i].SetOn(kept);
                keeps[i].SetLabel(kept ? "Kept" : "Keep it");
            }
            takeBack.SetUsable(visit.CanTakeBack);
        }
    }
}
