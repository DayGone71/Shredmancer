using System;
using System.Collections.Generic;
using Shredmancer.Characters;
using Shredmancer.Controls;
using Shredmancer.Room;
using Shredmancer.Songs;
using Shredmancer.World;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Shredmancer.Talk
{
    // What the game does and knows during a conversation. See TalkScript for how the text uses it.
    public class TalkGuide
    {
        public readonly Dictionary<string, Action> actions = new Dictionary<string, Action>();        // for "-> !name"
        public readonly Dictionary<string, Func<bool>> conditions = new Dictionary<string, Func<bool>>(); // for "[name]"
        public readonly Dictionary<string, Func<string>> words = new Dictionary<string, Func<string>>();  // for "{name}"
    }

    // A conversation: you stand still and look at them, their words are at the bottom, and you pick answers.
    //   E, Space, Enter or a click   the rest of the line, or the next one
    //   1 to 6                       an answer
    //   Esc                          walk away
    public class TalkScreen : MonoBehaviour
    {
        class Choice { public string text; public Action chosen; }

        const float LettersPerSecond = 48f, MouthSeconds = 0.09f, TurnSpeed = 6f;
        const int MostAnswers = 6;

        public static TalkScreen Current { get; private set; } // null when you're not talking

        public static bool IsShown => Current != null && !Current.hidden && !Current.closing; // not while a lesson has the screen

        RoomPlayer player;
        TalkScript script;
        TalkGuide guide;
        string speaker;
        Transform face;
        Mouth mouth;

        GameObject plate, more;
        TMP_Text nameText, words;
        readonly List<KeyButton> buttons = new List<KeyButton>();

        readonly List<TalkScript.Line> lines = new List<TalkScript.Line>();
        readonly List<Choice> choices = new List<Choice>();
        int line;
        float shown;          // letters of this line so far
        Action afterLines;
        Action walkAway;      // what Esc does, or null for just leaving
        int changedFrame;
        bool hidden, closing;
        Action afterClosing;

        Vector3 eyesPlace;    // where your eyes were, on whatever carries them: you, or in a crowd your neck (see PitPlayer)
        Quaternion eyesTurn;
        Transform seat;       // look from here instead

        // face is who you're talking to, or null for a thing.
        public static TalkScreen Open(RoomPlayer player, string file, string speaker, Transform face, TalkGuide guide)
        {
            var canvas = new GameObject("Talk", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 5;
            MusicScreens.FitCanvas(canvas.GetComponent<CanvasScaler>());

            var talk = canvas.AddComponent<TalkScreen>();
            talk.player = player;
            talk.script = TalkScript.Load(file);
            talk.guide = guide;
            talk.speaker = speaker;
            talk.face = face;
            talk.mouth = face == null ? null : face.GetComponentInChildren<Mouth>();
            talk.eyesPlace = player.eyes.localPosition;
            talk.eyesTurn = player.eyes.localRotation;
            talk.Build(Draw.NewScreen("Screen", canvas.transform));
            if (FindFirstObjectByType<EventSystem>() == null) // the answers can be clicked too
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(canvas.transform, false);

            player.enabled = false; // nobody walks off in the middle of a sentence
            player.hud.ShowPrompt("");
            player.hud.Say("");
            Current = talk;
            return talk;
        }

        void Build(RectTransform root)
        {
            plate = Draw.NewImage("Plate", root, 260f, 720f, 1400f, 330f, new Color(0.05f, 0.04f, 0.05f, 0.9f)).gameObject;
            Draw.NewImage("Edge", plate.transform, 0f, 0f, 1400f, 3f, Draw.Orange);
            nameText = Draw.NewText("Name", plate.transform, 34f, 14f, 900f, 38f, 28f, TextAlignmentOptions.Left);
            nameText.color = Draw.Orange;
            words = Draw.ShrinkToFit(Draw.NewText("Words", plate.transform, 34f, 56f, 1332f, 112f, 30f, TextAlignmentOptions.TopLeft), 20f);
            words.textWrappingMode = TextWrappingModes.Normal;
            words.color = Draw.Bone;
            TMP_Text hint = Draw.NewText("More", plate.transform, 1066f, 288f, 300f, 28f, 20f, TextAlignmentOptions.Right);
            hint.text = "E: go on     Esc: leave";
            hint.color = Draw.Faint;
            more = hint.gameObject;

            for (int i = 0; i < MostAnswers; i++)
            {
                int index = i;
                KeyButton button = KeyButton.Create(plate.transform, 34f + i % 2 * 672f, 176f + i / 2 * 49f, 660f, 44f, (i + 1).ToString(), "", () => Pick(index));
                button.key = Key.Digit1 + i;
                button.otherKey = Key.Numpad1 + i;
                buttons.Add(button);
            }
        }

        // ---------- What's said ----------

        // Says a part of the file. If it ends without answers or a next part, then is what happens after it.
        public void Go(string part, Action then = null)
        {
            if (part.StartsWith("!"))
            {
                Do(part.Substring(1));
                return;
            }
            if (part == "end")
            {
                if (then != null) then();
                else Close();
                return;
            }

            TalkScript.Part found = script.Get(part);
            Clear();
            lines.AddRange(found.lines);
            foreach (TalkScript.Answer answer in found.answers)
                if (IsOffered(answer) && choices.Count < MostAnswers) choices.Add(new Choice { text = FillIn(answer.text), chosen = () => Go(answer.target, then) });
            afterLines = found.next != "" ? () => Go(found.next, then) : then ?? (() => Close());
            Begin();
        }

        // For words that aren't in the file. leave is what Esc does.
        public void Ask(string text, Action leave, params (string text, Action chosen)[] answers)
        {
            Clear();
            lines.Add(new TalkScript.Line { text = text });
            foreach ((string answer, Action chosen) in answers) choices.Add(new Choice { text = answer, chosen = chosen });
            walkAway = leave;
            Begin();
        }

        public string Text(string part) => FillIn(string.Join(" ", script.Get(part).lines.ConvertAll(item => item.text)));

        void Clear()
        {
            lines.Clear();
            choices.Clear();
            afterLines = walkAway = null;
            hidden = false;
        }

        void Begin()
        {
            changedFrame = Time.frameCount;
            line = 0;
            shown = 0f;
            Cursor.visible = true;
            if (lines.Count == 0 && choices.Count == 0) afterLines?.Invoke();
            else ShowLine();
        }

        void Do(string action)
        {
            if (guide.actions.TryGetValue(action, out Action does)) does();
            else Ask($"(The game doesn't know how to do \"!{action}\".)", null, ("Leave", () => Close()));
        }

        bool IsOffered(TalkScript.Answer answer)
        {
            if (answer.condition == "") return true;
            bool isTrue = guide.conditions.TryGetValue(answer.condition, out Func<bool> check) && check();
            return isTrue != answer.opposite;
        }

        string FillIn(string text)
        {
            foreach (KeyValuePair<string, Func<string>> word in guide.words)
                if (text.Contains("{" + word.Key + "}")) text = text.Replace("{" + word.Key + "}", word.Value());
            return text;
        }

        void ShowLine()
        {
            TalkScript.Line now = line < lines.Count ? lines[line] : new TalkScript.Line { text = "" };
            nameText.text = now.speaker ?? speaker;
            words.text = FillIn(now.text);
            words.maxVisibleCharacters = 0;
            shown = 0f;
            ShowChoices();
        }

        bool LineIsDone => shown >= words.text.Length;
        bool IsAsking => choices.Count > 0 && line >= lines.Count - 1;

        void ShowChoices()
        {
            bool ask = IsAsking && LineIsDone;
            for (int i = 0; i < buttons.Count; i++)
            {
                bool used = ask && i < choices.Count;
                buttons[i].gameObject.SetActive(used);
                if (used) buttons[i].SetLabel(choices[i].text);
            }
            more.SetActive(!ask);
        }

        void Pick(int index)
        {
            if (index < choices.Count) choices[index].chosen();
        }

        // ---------- Every frame ----------

        void Update()
        {
            if (closing)
            {
                FinishClosing();
                return;
            }
            Keyboard kb = Keyboard.current;
            bool listOpen = player.hud.Panel.IsOpen; // a list of riffs, picked in the middle of a conversation
            plate.SetActive(!hidden && !listOpen);
            if (hidden || kb == null || GameMenu.IsOpen) return;
            if (listOpen)
            {
                player.hud.Panel.HandleKeys(kb);
                changedFrame = Time.frameCount; // the key that closes the list isn't for us
                return;
            }

            if (!LineIsDone)
            {
                shown += Time.deltaTime * LettersPerSecond;
                words.maxVisibleCharacters = LineIsDone ? int.MaxValue : (int)shown;
                if (LineIsDone) ShowChoices();
            }
            MoveMouth();
            if (Time.frameCount == changedFrame) return; // that key press already did something

            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (walkAway != null) walkAway();
                else Close();
                return;
            }
            if (IsAsking && LineIsDone)
            {
                KeyButton.HandleKeys(kb, buttons);
                return;
            }
            bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            if (click || kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) GoOn();
        }

        void GoOn()
        {
            if (!LineIsDone)
            {
                shown = words.text.Length;
                words.maxVisibleCharacters = int.MaxValue;
                ShowChoices();
            }
            else if (++line < lines.Count) ShowLine();
            else afterLines?.Invoke();
        }

        // There's no voice yet, so the mouth goes by the letters.
        void MoveMouth()
        {
            if (mouth == null) return;
            bool theyTalk = !LineIsDone && line < lines.Count && lines[line].speaker == null;
            MouthShape shape = MouthShape.Rest;
            if (theyTalk)
            {
                int at = Mathf.Min(words.text.Length - 1, (int)(Mathf.Floor(shown / LettersPerSecond / MouthSeconds) * MouthSeconds * LettersPerSecond));
                char letter = char.ToLowerInvariant(words.text[at]);
                shape = "ouw".IndexOf(letter) >= 0 ? MouthShape.Ooh : "bmp .,!?".IndexOf(letter) >= 0 ? MouthShape.Closed : MouthShape.Talk;
            }
            if (mouth.shape != shape) mouth.Show(shape);
        }

        // After the animations, so you look at where their face really is.
        void LateUpdate()
        {
            if (closing) return;
            Transform eyes = player.eyes;
            Vector3 place = eyes.parent.TransformPoint(eyesPlace);
            Quaternion turn = eyes.parent.rotation * eyesTurn;
            if (seat != null)
            {
                place = seat.position;
                turn = seat.rotation;
            }
            else if (face != null)
            {
                Vector3 at = mouth != null ? mouth.transform.position : face.position + Vector3.up * 1.55f;
                turn = Quaternion.LookRotation(at - place);
            }
            float keepUp = 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime);
            eyes.position = Vector3.Lerp(eyes.position, place, keepUp);
            eyes.rotation = Quaternion.Slerp(eyes.rotation, turn, keepUp);
        }

        // ---------- Around it ----------

        // Look from another place, like the chair in front of the teacher. null is from where you stand.
        public void SitAt(Transform place) => seat = place;

        // While something else has the screen, like a lesson. Go and Ask bring the words back.
        public void Hide()
        {
            Clear();
            hidden = true;
            if (mouth != null) mouth.Show(MouthShape.Rest);
            plate.SetActive(false);
        }

        // You walk again from the next frame on, so the key that ended this doesn't start it again.
        public void Close(Action then = null)
        {
            if (closing) return;
            Clear();
            closing = true;
            afterClosing = then;
            plate.SetActive(false);
            if (mouth != null) mouth.Show(MouthShape.Rest);
        }

        void FinishClosing()
        {
            Current = null;
            player.eyes.localPosition = eyesPlace;
            player.eyes.localRotation = eyesTurn;
            player.hud.ShowWallet();
            player.enabled = true;
            gameObject.SetActive(false);
            Destroy(gameObject);
            afterClosing?.Invoke();
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Current = null;
    }
}
