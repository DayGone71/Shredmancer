using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shredmancer.Tab
{
    // A pop-up over the tab editor for naming, opening and confirming. It only asks the question;
    // TabEditorController does the work. While it's open it takes all the keys.
    public class SongPartPanel : MonoBehaviour
    {
        enum Mode { Closed, Name, List, Riffs, Confirm }

        const int VisibleRows = 14;

        TMP_Text text;
        Mode mode;
        int openedFrame;
        string message = "";

        string typedName;
        string originalName;
        bool replaceWarningShown;
        string listTitle;
        List<string> names;
        int selected;

        readonly RiffListFilter filter = new RiffListFilter(); // remembered while the scene runs
        List<RiffInfo> allRiffs;
        List<RiffInfo> shownRiffs;
        string extraChoice; // a row above the riffs that filters never hide, or null

        Action<string> onChosen;
        Action onConfirmed;

        public bool IsOpen => mode != Mode.Closed;

        public static SongPartPanel Create(Transform canvas)
        {
            var shade = new GameObject("Song Part Panel", typeof(RectTransform), typeof(Image));
            var shadeRect = (RectTransform)shade.transform;
            shadeRect.SetParent(canvas, false);
            shadeRect.anchorMin = Vector2.zero;
            shadeRect.anchorMax = Vector2.one;
            shadeRect.sizeDelta = Vector2.zero;
            shade.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.92f); // also blocks clicks on the grid

            var textObject = new GameObject("Text", typeof(RectTransform));
            var textRect = (RectTransform)textObject.transform;
            textRect.SetParent(shadeRect, false);
            textRect.sizeDelta = new Vector2(1300f, 860f);

            var panel = shade.AddComponent<SongPartPanel>();
            panel.text = textObject.AddComponent<TextMeshProUGUI>();
            panel.text.fontSize = 28f;
            panel.text.alignment = TextAlignmentOptions.TopLeft;
            panel.text.raycastTarget = false;
            shade.SetActive(false);
            return panel;
        }

        public void AskName(string currentName, Action<string> chosen)
        {
            typedName = originalName = currentName;
            replaceWarningShown = false;
            onChosen = chosen;
            Open(Mode.Name);
        }

        public void AskFromList(string title, List<string> choices, string current, Action<string> chosen)
        {
            listTitle = title;
            names = choices;
            selected = Mathf.Max(0, choices.IndexOf(current));
            onChosen = chosen;
            Open(Mode.List);
        }

        // The list of saved riffs, with sorting and filters.
        // extra adds one more choice on top, for example "Metronome".
        public void AskWhichRiff(string current, Action<string> chosen, string extra = null)
        {
            extraChoice = extra;
            allRiffs = SongPartStorage.ListDetails();
            onChosen = chosen;
            RefreshRiffs(current);
            if (names.IndexOf(current) < 0 && filter.IsFiltering && current != "")
            {
                filter.Clear(); // don't hide the riff that's open
                RefreshRiffs(current);
            }
            Open(Mode.Riffs);
        }

        void RefreshRiffs(string keepSelected)
        {
            shownRiffs = filter.Apply(allRiffs);
            names = shownRiffs.ConvertAll(riff => riff.name);
            if (extraChoice != null) names.Insert(0, extraChoice);
            selected = Mathf.Max(0, names.IndexOf(keepSelected));
        }

        public void Confirm(string question, Action confirmed)
        {
            onConfirmed = confirmed;
            Open(Mode.Confirm);
            message = question;
            Redraw();
        }

        void Open(Mode newMode)
        {
            mode = newMode;
            openedFrame = Time.frameCount;
            message = "";
            gameObject.SetActive(true);
            Redraw();
        }

        void Close()
        {
            mode = Mode.Closed;
            gameObject.SetActive(false);
        }

        void OnEnable()
        {
            if (Keyboard.current != null) Keyboard.current.onTextInput += OnTextInput;
        }

        void OnDisable()
        {
            if (Keyboard.current != null) Keyboard.current.onTextInput -= OnTextInput;
        }

        // Called by the controller every frame while the panel is open.
        public void HandleKeys(Keyboard kb)
        {
            if (kb.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            bool enter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
            switch (mode)
            {
                case Mode.Name:
                    if (kb.backspaceKey.wasPressedThisFrame && typedName.Length > 0)
                    {
                        typedName = typedName.Substring(0, typedName.Length - 1);
                        NameChanged();
                    }
                    if (enter) AcceptName();
                    break;

                case Mode.Riffs:
                case Mode.List:
                    if (mode == Mode.Riffs) HandleFilterKeys(kb);
                    if (kb.upArrowKey.wasPressedThisFrame) Select(selected - 1);
                    if (kb.downArrowKey.wasPressedThisFrame) Select(selected + 1);
                    if (enter && names.Count > 0)
                    {
                        Close();
                        onChosen(names[selected]);
                    }
                    break;

                case Mode.Confirm:
                    if (enter)
                    {
                        Close(); // first, because the next step may open the panel again
                        onConfirmed();
                    }
                    break;
            }
        }

        void HandleFilterKeys(Keyboard kb)
        {
            bool changed = true;
            if (kb.sKey.wasPressedThisFrame) filter.NextSort();
            else if (kb.mKey.wasPressedThisFrame) filter.NextMeasures(allRiffs);
            else if (kb.gKey.wasPressedThisFrame) filter.NextGenre(allRiffs);
            else if (kb.tKey.wasPressedThisFrame) filter.NextTempo();
            else if (kb.cKey.wasPressedThisFrame) filter.Clear();
            else changed = false;
            if (!changed) return;

            RefreshRiffs(names.Count > 0 ? names[selected] : "");
            Redraw();
        }

        void OnTextInput(char c)
        {
            // Skip the S that opened the panel.
            if (mode != Mode.Name || Time.frameCount <= openedFrame + 1) return;
            if (!SongPartStorage.IsAllowedInName(c) || typedName.Length >= SongPartStorage.MaxNameLength) return;
            typedName += c;
            NameChanged();
        }

        void NameChanged()
        {
            replaceWarningShown = false;
            message = "";
            Redraw();
        }

        void AcceptName()
        {
            string name = typedName.Trim();
            if (name.Length == 0 || SameName(name, SongPartStorage.RecoveryName))
            {
                message = "Type a name for this riff first.";
                Redraw();
                return;
            }

            if (!SameName(name, originalName) && !replaceWarningShown && SongPartStorage.Exists(name))
            {
                replaceWarningShown = true;
                message = "There's already a riff with this name. Press Enter again to replace it.";
                Redraw();
                return;
            }

            Close();
            onChosen(name);
        }

        static bool SameName(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        void Select(int index)
        {
            selected = Mathf.Clamp(index, 0, Mathf.Max(0, names.Count - 1));
            Redraw();
        }

        void Redraw()
        {
            var sb = new StringBuilder();
            switch (mode)
            {
                case Mode.Name:
                    sb.AppendLine("SAVE RIFF\n");
                    sb.AppendLine($"Name: {typedName}_\n");
                    if (message != "") sb.AppendLine($"<color=#FF8C1A>{message}</color>\n");
                    sb.AppendLine("<color=#999999>Enter: save     Esc: cancel</color>");
                    break;

                case Mode.List:
                    sb.AppendLine(listTitle + "\n");
                    if (names.Count == 0) sb.AppendLine("Nothing here yet.");
                    AppendRows(sb);
                    sb.AppendLine("\n<color=#999999>Up and Down: move     Enter: choose     Esc: cancel</color>");
                    break;

                case Mode.Riffs:
                    string genre = filter.genre == null ? "any" : filter.genre == Genres.None ? "none set" : filter.genre;
                    string measures = filter.measures == 0 ? "any" : filter.measures.ToString();
                    sb.AppendLine("RIFFS\n");
                    sb.AppendLine($"<color=#999999>Sort (S): {filter.sort.ToString().ToLowerInvariant()}     Measures (M): {measures}     " +
                                  $"Genre (G): {genre}     Tempo (T): {RiffListFilter.Describe(filter.tempo)}</color>\n");
                    if (shownRiffs.Count == 0)
                        sb.AppendLine(allRiffs.Count == 0 ? "No saved riffs yet.\n" : "No riffs match these filters. Press C to clear them.\n");
                    AppendRows(sb);
                    sb.AppendLine("\n<color=#999999>Up and Down: move     Enter: choose     C: clear filters     Esc: cancel</color>");
                    break;

                case Mode.Confirm:
                    sb.AppendLine(message + "\n");
                    sb.AppendLine("<color=#999999>Enter: yes     Esc: cancel</color>");
                    break;
            }
            text.text = sb.ToString();
        }

        void AppendRows(StringBuilder sb)
        {
            int first = Mathf.Clamp(selected - VisibleRows / 2, 0, Mathf.Max(0, names.Count - VisibleRows));
            for (int i = first; i < names.Count && i < first + VisibleRows; i++)
            {
                string row = names[i] + (mode == Mode.Riffs ? Details(i) : "");
                sb.AppendLine(i == selected ? $"<color=#FF8C1A>> {row}</color>" : $"   {row}");
            }
        }

        // The columns after a riff's name.
        string Details(int row)
        {
            int index = extraChoice == null ? row : row - 1;
            if (index < 0) return "";
            RiffInfo riff = shownRiffs[index];
            return riff.damaged ? "<pos=660>can't be read"
                                : $"<pos=660>{riff.measures} measures<pos=860>{riff.tempo} bpm<pos=1010>{riff.genre}";
        }
    }
}
