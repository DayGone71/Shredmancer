using System;
using System.Collections.Generic;
using System.Text;
using Shredmancer.Controls;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shredmancer.Tab
{
    // A pop-up over the tab editor and other screens for naming, opening and confirming. It only asks the
    // question; the screen under it does the work. While it's open it takes all the keys.
    public class SongPartPanel : MonoBehaviour, IPointerClickHandler
    {
        enum Mode { Closed, Name, List, Riffs, Confirm }

        const int VisibleRows = 14;

        TMP_Text text;
        Mode mode;
        int openedFrame;
        string message = "";

        string thing;                 // what is being named: a riff or a song
        Func<string, bool> isTaken;
        string typedName;
        string originalName;
        bool isRenaming;
        string suggestedName;         // null if there is none
        bool replaceWarningShown;
        string listTitle;
        List<string> names;
        int selected;
        int firstRow, lineOfFirstRow; // of the part of the list you can see, for clicking on it

        readonly List<KeyButton> buttons = new List<KeyButton>();
        KeyButton acceptButton, clearButton, suggestionButton, sortButton, measuresButton, genreButton, tempoButton;
        GameObject filterButtons;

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
            panel.BuildButtons(textRect);
            shade.SetActive(false);
            return panel;
        }

        void BuildButtons(Transform parent)
        {
            acceptButton = AddButton(parent, 0f, 880f, 240f, Key.Enter, "Enter", Accept);
            acceptButton.otherKey = Key.NumpadEnter;
            acceptButton.SetOn(true);
            AddButton(parent, 252f, 880f, 240f, Key.Escape, "Esc", Close).SetLabel("Cancel");

            clearButton = AddButton(parent, 504f, 880f, 240f, Key.Delete, "Del", () => FillIn(""));
            clearButton.SetLabel("Clear the name");
            suggestionButton = AddButton(parent, 756f, 880f, 544f, Key.Tab, "Tab", () => FillIn(suggestedName));

            RectTransform row = Draw.NewRect("Filters", parent, 0f, 56f, 1300f, 44f);
            filterButtons = row.gameObject;
            sortButton = AddButton(row, 0f, 0f, 250f, Key.S, "S", () => Filter(filter.NextSort));
            measuresButton = AddButton(row, 258f, 0f, 250f, Key.M, "M", () => Filter(() => filter.NextMeasures(allRiffs)));
            genreButton = AddButton(row, 516f, 0f, 280f, Key.G, "G", () => Filter(() => filter.NextGenre(allRiffs)));
            tempoButton = AddButton(row, 804f, 0f, 270f, Key.T, "T", () => Filter(filter.NextTempo));
            AddButton(row, 1082f, 0f, 218f, Key.C, "C", () => Filter(filter.Clear)).SetLabel("Clear filters");
        }

        KeyButton AddButton(Transform parent, float x, float y, float width, Key key, string cap, Action pressed)
        {
            KeyButton button = KeyButton.Create(parent, x, y, width, 44f, cap, "", pressed);
            button.key = key;
            buttons.Add(button);
            return button;
        }

        // exists says whether a name is in use. Left out, it looks through the guitar riffs.
        // suggestion is a name that Tab types for you. With startWithIt it's there from the start.
        public void AskName(string currentName, Action<string> chosen, string whatItIs = "riff", Func<string, bool> exists = null, string suggestion = null, bool startWithIt = false)
        {
            isRenaming = false;
            suggestedName = suggestion;
            thing = whatItIs;
            isTaken = exists ?? (name => SongPartStorage.Exists(name));
            typedName = originalName = currentName;
            replaceWarningShown = false;
            onChosen = chosen;
            Open(Mode.Name);
            if (startWithIt && suggestion != null) FillIn(suggestion);
        }

        // Another name for something that has one. A name that's in use is refused, so nothing gets replaced.
        public void AskNewName(string currentName, Action<string> chosen, string whatItIs, Func<string, bool> exists, string suggestion)
        {
            AskName(currentName, chosen, whatItIs, exists, suggestion, currentName == "");
            isRenaming = true;
            acceptButton.SetLabel("Rename");
            Redraw();
        }

        // Stays until you type something.
        public void ShowHint(string hint)
        {
            message = hint;
            Redraw();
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
        // instrument picks which kind of part to list, and beats keeps only one time signature (0 = all of them).
        public void AskWhichRiff(string current, Action<string> chosen, string extra = null, string instrument = Instruments.Guitar, int beats = 0)
        {
            extraChoice = extra;
            listTitle = (instrument == Instruments.Guitar ? "RIFFS" : instrument.ToUpperInvariant() + " PARTS") + (beats > 0 ? $" IN {beats}/4" : "");
            allRiffs = SongPartStorage.ListDetails(instrument);
            if (beats > 0) allRiffs.RemoveAll(riff => !riff.damaged && riff.beatsPerMeasure != beats);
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
            filterButtons.SetActive(newMode == Mode.Riffs);
            clearButton.gameObject.SetActive(newMode == Mode.Name);
            suggestionButton.gameObject.SetActive(newMode == Mode.Name && suggestedName != null);
            suggestionButton.SetLabel(suggestedName ?? "");
            acceptButton.SetLabel(newMode == Mode.Name ? "Save" : newMode == Mode.Confirm ? "Yes" : "Choose");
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
            if (KeyButton.HandleKeys(kb, buttons)) return;
            switch (mode)
            {
                case Mode.Name:
                    if (kb.backspaceKey.wasPressedThisFrame && typedName.Length > 0)
                    {
                        typedName = typedName.Substring(0, typedName.Length - 1);
                        NameChanged();
                    }
                    break;

                case Mode.Riffs:
                case Mode.List:
                    if (kb.upArrowKey.wasPressedThisFrame) Select(selected - 1);
                    if (kb.downArrowKey.wasPressedThisFrame) Select(selected + 1);
                    break;
            }
        }

        // Enter, or its button. The panel closes first, because the next step may open it again.
        void Accept()
        {
            switch (mode)
            {
                case Mode.Name:
                    AcceptName();
                    break;

                case Mode.Riffs:
                case Mode.List:
                    if (names.Count == 0) return;
                    Close();
                    onChosen(names[selected]);
                    break;

                case Mode.Confirm:
                    Close();
                    onConfirmed();
                    break;
            }
        }

        // Clicking a row chooses it.
        public void OnPointerClick(PointerEventData click)
        {
            if (mode != Mode.List && mode != Mode.Riffs) return;
            int line = TMP_TextUtilities.FindIntersectingLine(text, click.position, click.pressEventCamera);
            int row = firstRow + line - lineOfFirstRow;
            if (line < lineOfFirstRow || row >= Mathf.Min(names.Count, firstRow + VisibleRows)) return;
            selected = row;
            Accept();
        }

        void Filter(Action change)
        {
            change();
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

        void FillIn(string name)
        {
            typedName = name;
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
            if (name.Length == 0 || SameName(name, "Last unsaved " + thing))
            {
                message = $"Type a name for this {thing} first.";
                Redraw();
                return;
            }

            if (isRenaming && (name == originalName || (!SameName(name, originalName) && isTaken(name))))
            {
                message = name == originalName ? "That's the name it has now. Type a new one." : "That name is in use already. Pick another one.";
                Redraw();
                return;
            }

            if (!SameName(name, originalName) && !replaceWarningShown && isTaken(name))
            {
                replaceWarningShown = true;
                message = $"There's already a {thing} with this name. Press Enter again to replace it.";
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
                    sb.AppendLine($"{(isRenaming ? "RENAME" : "SAVE")} {thing.ToUpperInvariant()}\n");
                    sb.AppendLine($"Name: {typedName}_\n");
                    if (message != "") sb.AppendLine($"<color=#FF8C1A>{message}</color>");
                    break;

                case Mode.List:
                    sb.AppendLine(listTitle + "\n");
                    if (names.Count == 0) sb.AppendLine("Nothing here yet.");
                    AppendRows(sb);
                    sb.AppendLine("\n<color=#999999>Click one, or use Up, Down and Enter</color>");
                    break;

                case Mode.Riffs:
                    string genre = filter.genre == null ? "any" : filter.genre == Genres.None ? "none set" : filter.genre;
                    string measures = filter.measures == 0 ? "any" : filter.measures.ToString();
                    sb.AppendLine(listTitle + "\n");
                    sortButton.SetLabel($"Sort: {filter.sort.ToString().ToLowerInvariant()}");
                    measuresButton.SetLabel($"Measures: {measures}");
                    genreButton.SetLabel($"Genre: {genre}");
                    tempoButton.SetLabel($"Tempo: {RiffListFilter.Describe(filter.tempo)}");
                    sb.AppendLine("\n"); // the filter buttons are here
                    if (shownRiffs.Count == 0)
                        sb.AppendLine(allRiffs.Count == 0 ? "Nothing saved here yet.\n" : "Nothing matches these filters. Press C to clear them.\n");
                    AppendRows(sb);
                    sb.AppendLine("\n<color=#999999>Click one, or use Up, Down and Enter</color>");
                    break;

                case Mode.Confirm:
                    sb.AppendLine(message);
                    break;
            }
            text.text = sb.ToString();
        }

        void AppendRows(StringBuilder sb)
        {
            firstRow = Mathf.Clamp(selected - VisibleRows / 2, 0, Mathf.Max(0, names.Count - VisibleRows));
            lineOfFirstRow = sb.ToString().Split('\n').Length - 1;
            for (int i = firstRow; i < names.Count && i < firstRow + VisibleRows; i++)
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
                                : $"<pos=660>{riff.measures} {(riff.beatsPerMeasure == 4 ? "measures" : $"of {riff.beatsPerMeasure}/4")}<pos=860>{riff.tempo} bpm<pos=1010>{riff.genre}";
        }
    }
}
