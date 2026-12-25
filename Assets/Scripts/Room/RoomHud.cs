using Shredmancer.Tab;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Room
{
    // The text on screen while you walk around: money, the E prompt, and what people say.
    public class RoomHud : MonoBehaviour
    {
        public TMP_Text wallet, prompt, speech;

        public SongPartPanel Panel { get; private set; } // the tab editor's own riff list

        static readonly Vector2 PromptOffset = new Vector2(0f, -70f);
        static readonly Color HeldColor = new Color(1f, 0.55f, 0.1f);

        float speechLeft;
        Graphic reticle;
        Color reticleColor;

        void Awake()
        {
            reticle = transform.Find("Crosshair").GetComponent<Graphic>();
            reticleColor = reticle.color;
            Panel = SongPartPanel.Create(transform);
            prompt.text = speech.text = "";
            ShowWallet();
        }

        public void ShowWallet()
        {
            PlayerSave save = PlayerSave.Current;
            wallet.text = $"${save.cash}\n<size=70%>Rep {save.rep}";
        }

        public void ShowPrompt(string text)
        {
            if (prompt.text != text) prompt.text = text;
        }

        // Keeps the reticle and its prompt on a point in the world. If that's out of view,
        // they wait at the edge of the screen on that side.
        public void PinReticle(Camera view, Vector3 point)
        {
            Vector3 seen = view.transform.InverseTransformPoint(point);
            float halfHeight = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            // Where it is on the screen: -1 to 1 in both directions.
            var place = new Vector2(seen.x / view.aspect, seen.y) / (halfHeight * Mathf.Max(seen.z, 0.001f));
            float tooFar = Mathf.Max(Mathf.Abs(place.x) / 0.9f, Mathf.Abs(place.y) / 0.8f);
            if (tooFar > 1f) place /= tooFar;

            Vector2 half = ((RectTransform)transform).rect.size * 0.5f;
            place = Vector2.Scale(place, half);
            reticle.rectTransform.anchoredPosition = place;
            reticle.rectTransform.localScale = Vector3.one * 2.5f;
            reticle.color = HeldColor;

            float room = Mathf.Max(0f, half.x - prompt.rectTransform.rect.width * 0.5f); // keeps the words on screen
            prompt.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(place.x, -room, room), place.y) + PromptOffset;
        }

        public void CentreReticle()
        {
            reticle.rectTransform.anchoredPosition = Vector2.zero;
            reticle.rectTransform.localScale = Vector3.one;
            reticle.color = reticleColor;
            prompt.rectTransform.anchoredPosition = PromptOffset;
        }

        public void Say(string line)
        {
            speech.text = line;
            speechLeft = 2f + line.Length * 0.07f; // time to read it
        }

        void Update()
        {
            if (speechLeft <= 0f || Panel.IsOpen) return;
            speechLeft -= Time.deltaTime;
            if (speechLeft <= 0f) speech.text = "";
        }
    }
}
