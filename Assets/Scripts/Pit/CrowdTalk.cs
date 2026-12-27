using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Shredmancer.Pit
{
    // Short lines over people's heads. Only what you're close enough to hear, and never too many at once.
    public class CrowdTalk : MonoBehaviour
    {
        const int MostAtOnce = 4;

        class Line
        {
            public TextMeshPro text;
            public PitMosher who;
            public float left, rise;
        }

        readonly List<Line> lines = new List<Line>();
        MoshPit pit;
        Transform view;

        public static CrowdTalk Make(MoshPit pit)
        {
            var talk = new GameObject("Crowd talk").AddComponent<CrowdTalk>();
            talk.transform.SetParent(pit.transform, false);
            talk.pit = pit;
            return talk;
        }

        // From the stage you have to hear them over everything else, so only the front rows count.
        float Hearing => pit.player.Present ? pit.hearing : pit.hearing * 1.4f;

        public bool Say(PitMosher who, string words)
        {
            if (!FindView() || (Mouth(who) - view.position).magnitude > Hearing) return false;
            Line line = lines.Find(other => other.left > 0f && other.who == who) ?? lines.Find(other => other.left <= 0f);
            if (line == null)
            {
                if (lines.Count >= MostAtOnce) return false;
                lines.Add(line = new Line { text = MakeText() });
            }
            line.who = who;
            line.text.text = words;
            line.left = 1.4f + words.Length * 0.06f;
            line.rise = 0f;
            Follow(line);
            line.text.gameObject.SetActive(true);
            return true;
        }

        static Vector3 Mouth(PitMosher who) => who.HeadPlace;

        bool FindView()
        {
            if (view != null && view.gameObject.activeInHierarchy) return true;
            Camera camera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
            view = camera != null ? camera.transform : null;
            return view != null;
        }

        TextMeshPro MakeText()
        {
            var text = new GameObject("Line").AddComponent<TextMeshPro>();
            text.transform.SetParent(transform, false);
            text.alignment = TextAlignmentOptions.Bottom;
            text.fontStyle = FontStyles.Bold;
            text.fontSize = 1.5f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(3f, 0.3f);
            text.rectTransform.pivot = new Vector2(0.5f, 0f);
            return text;
        }

        void LateUpdate()
        {
            if (!FindView()) return;
            foreach (Line line in lines)
            {
                if (line.left <= 0f) continue;
                line.left -= Time.deltaTime;
                line.rise += Time.deltaTime * 0.06f;
                if (line.left > 0f) Follow(line);
                else line.text.gameObject.SetActive(false);
            }
        }

        void Follow(Line line)
        {
            Vector3 place = Mouth(line.who) + Vector3.up * (0.34f + line.rise);
            Vector3 way = place - view.position;
            float distance = way.magnitude;
            line.text.transform.SetPositionAndRotation(place, Quaternion.LookRotation(way.sqrMagnitude > 0.001f ? way : Vector3.forward));
            line.text.transform.localScale = Vector3.one * Mathf.Clamp(distance / 2.5f, 0.6f, 3f); // far away it would be too small to read
            float seen = Mathf.Clamp01(line.left / 0.4f) * Mathf.Clamp01((Hearing + 1f - distance) * 1.5f);
            line.text.color = new Color(1f, 0.93f, 0.78f, seen);
        }
    }
}
