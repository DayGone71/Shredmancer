using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Windmill
{
    // The W-D-X-A diamond with the marker running round it, the duel scores, and all the text.
    public class WindmillHud : MonoBehaviour
    {
        [Serializable]
        public class DuelPanel
        {
            public GameObject panel;
            public TMP_Text title, rank, score, verdict;
        }

        public RectTransform diamond;
        public Image[] keys;            // W, D, X, A
        public RectTransform marker;
        public TMP_Text centre, verdict, stats, settings, message, help;
        public float radius = 105f;

        [Header("Duel")]
        public DuelPanel[] panels;      // left and right, same order as the characters
        public GameObject leadBar;
        public RectTransform leadMarker;
        public float leadBarWidth = 600f;

        static readonly Color Idle = new Color(0.16f, 0.13f, 0.15f, 0.95f);
        static readonly Color Gold = new Color(1f, 0.76f, 0.25f);
        static readonly Color Bone = new Color(0.86f, 0.83f, 0.76f);
        static readonly Color Rust = new Color(0.85f, 0.42f, 0.15f);
        static readonly Color Blood = new Color(0.75f, 0.06f, 0.08f);

        float leadShown;

        // The keys sit in the corner when you're alone, and between the characters in a duel.
        public void SetLayout(bool duel)
        {
            diamond.anchorMin = diamond.anchorMax = new Vector2(duel ? 0.5f : 1f, 0f);
            diamond.anchoredPosition = new Vector2(duel ? 0f : -250f, 230f);
            stats.gameObject.SetActive(!duel);
            leadBar.SetActive(duel);
            foreach (DuelPanel panel in panels) panel.panel.SetActive(duel);
        }

        // The marker passes W exactly when W should be pressed, and so on round the circle.
        public void MoveMarker(bool visible, double steps)
        {
            if (marker.gameObject.activeSelf != visible) marker.gameObject.SetActive(visible);
            if (!visible) return;
            float angle = (float)((steps / 4.0 - Math.Floor(steps / 4.0)) * 2.0 * Math.PI);
            marker.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
        }

        // Your own presses: light up the key and say how it was.
        public void Show(Hit hit, int step)
        {
            keys[step % 4].color = ColorOf(hit);
            Write(verdict, hit);
        }

        public void ShowDuellist(int side, string title, WindmillJudge judge)
        {
            DuelPanel panel = panels[side];
            panel.title.text = title;
            panel.rank.text = judge == null ? "" : WindmillRank.Name(judge);
            panel.score.text = judge == null ? "" : $"{Percent(judge.Steadiness)} steady\n{Percent(judge.LockedShare)} locked";
        }

        public void ShowDuellistHit(int side, Hit hit) => Write(panels[side].verdict, hit);

        // -1 = the left character is miles ahead, 1 = the right one is.
        public void ShowLead(float lead)
        {
            leadShown = Mathf.Lerp(leadShown, Mathf.Clamp(lead, -1f, 1f), 1f - Mathf.Exp(-Time.deltaTime * 4f));
            leadMarker.anchoredPosition = new Vector2(leadShown * leadBarWidth * 0.5f, 0f);
        }

        public void ClearVerdicts()
        {
            verdict.text = "";
            foreach (DuelPanel panel in panels) panel.verdict.text = "";
        }

        // Rounds down, so 100% only ever means perfect. The nudge is for tiny rounding errors.
        public static string Percent(float share) => Mathf.FloorToInt(share * 100f + 0.001f) + "%";

        static void Write(TMP_Text text, Hit hit)
        {
            text.color = ColorOf(hit);
            text.text = hit == Hit.WrongKey ? "WRONG KEY" : hit.ToString().ToUpperInvariant();
        }

        static Color ColorOf(Hit hit) =>
            hit == Hit.Locked ? Gold : hit == Hit.Steady ? Bone : hit == Hit.Missed || hit == Hit.WrongKey ? Blood : Rust;

        void Update()
        {
            float fade = 1f - Mathf.Exp(-Time.deltaTime * 7f);
            foreach (Image key in keys) key.color = Color.Lerp(key.color, Idle, fade);
        }
    }
}
