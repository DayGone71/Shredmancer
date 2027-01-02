using System.Collections.Generic;
using Shredmancer.Controls;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Playing
{
    // The keyboard at the bottom of the screen: which fret every key is right now, which ones you're holding,
    // and which ones are next. It lights up whatever the computer hears, so it also shows if your keyboard
    // drops keys when you hold a lot of them.
    public class KeyboardPicture
    {
        const float Size = 48f, Gap = 5f, Pitch = Size + Gap;
        static readonly float[] Stagger = { 60f, 37f, 24f, 0f }; // how far each row starts to the right, like the real thing

        static readonly Color Metal = new Color(0.17f, 0.145f, 0.15f), Lit = new Color(1f, 0.80f, 0.32f);

        public class Cap
        {
            public Image plate;
            public TMP_Text name, fret;
            public Color rest = Metal, bright = Metal; // bright is for the next one
            public bool held, next;

            public void Paint()
            {
                plate.color = held ? Lit : next ? bright : rest;
                name.color = held || next ? Draw.Ink : Draw.Bone;
                if (fret != null) fret.color = held || next ? Draw.Ink : Draw.Faint;
            }
        }

        readonly Cap[,] frets = new Cap[FretKeys.Rows, FretKeys.MostColumns];
        readonly GameObject[] rowObjects = new GameObject[FretKeys.Rows];
        readonly GameObject expertKeys, arrowKeys;
        readonly List<Cap> all = new List<Cap>();
        readonly TMP_Text count;
        readonly TMP_Text[] strings = new TMP_Text[FretKeys.Rows];
        PlayLevel level;
        int held, most;

        // For the picking keys, by the name GuitarGame gives them.
        public readonly Dictionary<string, Cap> others = new Dictionary<string, Cap>();

        public KeyboardPicture(Transform parent, float x, float y)
        {
            RectTransform root = Draw.NewRect("Keyboard", parent, x, y, 1200f, 5f * Pitch);
            expertKeys = Draw.NewRect("Expert Keys", root, 0f, 0f, 0f, 0f).gameObject;
            arrowKeys = Draw.NewRect("Arrow Keys", root, 0f, 0f, 0f, 0f).gameObject;

            for (int row = 0; row < FretKeys.Rows; row++)
            {
                RectTransform rowRect = Draw.NewRect("Row " + row, root, 0f, Top(row), 1000f, Size);
                rowObjects[row] = rowRect.gameObject;
                strings[row] = Draw.NewText("Strings", rowRect, -20f, 0f, 100f, Size, 19f, TextAlignmentOptions.Left);
                strings[row].color = Draw.Faint;
                string names = FretKeys.Names[row];
                for (int column = 0; column < names.Length; column++)
                {
                    Cap cap = AddCap(rowRect, KeyX(row, column), 0f, Size, names[column].ToString(), true);
                    cap.bright = NoteFeed.KeyColor(column);
                    cap.rest = Color.Lerp(Metal, cap.bright, 0.3f);
                    frets[row, column] = cap;
                }

                // On the bottom row the comma is in between, and isn't used.
                float right = KeyX(row, names.Length) + (row == 0 ? Pitch : 0f), top = Top(row);
                others["natural" + row] = AddCap(expertKeys.transform, right, top, Size, FretKeys.NaturalNames[row], false, "natural");
                others["strum" + row] = AddCap(expertKeys.transform, right + Pitch, top, Size, FretKeys.StrumNames[row], false, "strum");
                others["pinch" + row] = AddCap(expertKeys.transform, right + 2f * Pitch, top, Size * 1.7f, FretKeys.PinchNames[row], false, "pinch");
            }
            float bottom = Top(0) + Pitch;
            others["alternate"] = AddCap(expertKeys.transform, KeyX(0, 0) + 10f * Pitch, bottom, Size * 1.7f, "Ctrl", false, "alternate");

            others["home"] = AddCap(expertKeys.transform, 870f, Top(3), Size * 1.3f, "Home", false, "palm mute");
            others["end"] = AddCap(expertKeys.transform, 870f, Top(2), Size * 1.3f, "End", false, "palm mute");

            // The arrows and the keypad's 0 next to them.
            const float ArrowX = 760f;
            others["up"] = AddCap(arrowKeys.transform, ArrowX + Pitch, Top(1), Size, "Up", false, "strum");
            others["natural"] = AddCap(arrowKeys.transform, ArrowX, Top(0), Size, "Left", false, "natural");
            others["down"] = AddCap(arrowKeys.transform, ArrowX + Pitch, Top(0), Size, "Down", false, "strum");
            others["pinch"] = AddCap(arrowKeys.transform, ArrowX + 2f * Pitch, Top(0), Size, "Right", false, "pinch");
            others["keypad0"] = AddCap(arrowKeys.transform, ArrowX + 3.4f * Pitch, Top(0), Size * 1.7f, "Num 0", false, "palm mute");

            count = Draw.NewText("Count", root, 90f, Top(0) + Pitch + 4f, 600f, 40f, 18f, TextAlignmentOptions.Left);
            count.color = Draw.Faint;
            foreach (Cap cap in all) cap.Paint();
            ShowCount();
        }

        static float Top(int row) => (FretKeys.Rows - 1 - row) * Pitch;
        static float KeyX(int row, int column) => 90f + Stagger[row] + column * Pitch;

        Cap AddCap(Transform parent, float x, float y, float width, string name, bool isFret, string about = null)
        {
            var cap = new Cap { plate = Draw.NewImage("Key " + name, parent, x, y, width, Size, Metal) };
            cap.name = Draw.NewText("Name", cap.plate.transform, 0f, 2f, width, 28f, name.Length == 1 ? 22f : 16f, TextAlignmentOptions.Center);
            cap.name.text = name;
            cap.fret = Draw.NewText("Fret", cap.plate.transform, 0f, 28f, width, 18f, isFret ? 14f : 11f, TextAlignmentOptions.Center);
            cap.fret.text = about ?? "";
            all.Add(cap);
            return cap;
        }

        public void SetLevel(PlayLevel newLevel)
        {
            level = newLevel;
            for (int row = 0; row < FretKeys.Rows; row++)
            {
                rowObjects[row].SetActive(row < FretKeys.RowsFor(level));
                strings[row].text = FretKeys.StringsOn(level, row);
                for (int column = 0; column < FretKeys.Names[row].Length; column++)
                    frets[row, column].plate.gameObject.SetActive(column < FretKeys.ColumnsFor(level, row));
            }
            expertKeys.SetActive(level == PlayLevel.Expert);
            arrowKeys.SetActive(level != PlayLevel.Expert);
        }

        public void SetHand(int hand)
        {
            for (int row = 0; row < FretKeys.Rows; row++)
                for (int column = 0; column < FretKeys.Names[row].Length; column++)
                    frets[row, column].fret.text = level == PlayLevel.Easy ? row == 0 && column == 0 ? "low" : row == 1 && column == 2 ? "high" : ""
                                                : column == 0 ? "open" : FretKeys.FretAt(column, hand).ToString();
        }

        public void SetNext(Strum strum)
        {
            foreach (Cap cap in frets)
                if (cap != null) cap.next = false;
            if (strum != null)
                foreach (Press press in strum.presses)
                    if (!press.open) frets[press.row, press.column].next = true;
            if (strum != null) Recolour(strum);
            foreach (Cap cap in frets) cap?.Paint();
        }

        // When the colours count keys, they're different for every strum. The keys your hand doesn't cover are gray.
        void Recolour(Strum strum)
        {
            for (int row = 0; row < FretKeys.Rows; row++)
                for (int column = 0; column < FretKeys.Names[row].Length; column++)
                {
                    Cap cap = frets[row, column];
                    cap.bright = NoteLooks.ColorOf(column, strum);
                    cap.rest = NoteLooks.Current == NoteLook.Still || NoteLooks.Covers(column, strum) ? Color.Lerp(Metal, cap.bright, 0.3f) : Metal;
                }
        }

        // The rightmost key that's lit on a row, or -1.
        public int Fretted(int row)
        {
            for (int column = FretKeys.Names[row].Length - 1; column >= 0; column--)
                if (frets[row, column].held) return column;
            return -1;
        }

        public void HoldFret(int row, int column, bool down) => Hold(frets[row, column], down);
        public void HoldOther(string name, bool down) => Hold(others[name], down);

        public void LetGo()
        {
            foreach (Cap cap in all) Hold(cap, false);
        }

        void Hold(Cap cap, bool down)
        {
            if (cap.held == down) return;
            cap.held = down;
            cap.Paint();
            held += down ? 1 : -1;
            most = Mathf.Max(most, held);
            ShowCount();
        }

        public void ForgetMost()
        {
            most = held;
            ShowCount();
        }

        void ShowCount() => count.text = $"Keys heard now: {held}     Most at once: {most}";
    }
}
