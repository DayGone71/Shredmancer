using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Bodies
{
    // The little person on the screen, like the car in Destruction Derby. The outside is six parts that go from green to
    // yellow to red. Inside: the lungs are your breath, the stomach your food
    // (brown is junk, green is good), the heart your energy, and it
    // beats faster the less calm you are. The brain goes from pink to nearly black blue with the buzz.
    // Seen as in a mirror, or from behind: your left is on the left.
    public class BodyFigure : MonoBehaviour
    {
        static readonly string[] Pictures = { "Head", "Chest", "LeftArm", "RightArm", "LeftLeg", "RightLeg" }; // in the order of BodyPart
        static readonly Color Fine = new Color(0.36f, 0.62f, 0.27f), Worn = new Color(0.93f, 0.75f, 0.18f), Bad = new Color(0.80f, 0.13f, 0.09f), Wrecked = new Color(0.25f, 0.05f, 0.06f);
        static readonly Color Numb = new Color(0.30f, 0.30f, 0.31f, 0.85f);
        static readonly Color Empty = new Color(0f, 0f, 0f, 0.55f);
        static readonly Color Air = new Color(0.72f, 0.88f, 0.95f), Junk = new Color(0.52f, 0.30f, 0.12f), SoSo = new Color(0.90f, 0.62f, 0.22f), Good = new Color(0.45f, 0.78f, 0.28f), Blood = new Color(0.95f, 0.30f, 0.30f);
        static readonly Color Sober = new Color(1f, 0.62f, 0.74f), Buzzing = new Color(0.56f, 0.26f, 0.82f), Gone = new Color(0.10f, 0.07f, 0.36f);
        const float CoffeeHurries = 0.9f;
        static readonly Vector2 HeartAt = new Vector2(0.5f, 0.70f); // where the heart is in the picture, so it grows from there

        static readonly Dictionary<string, Sprite> loaded = new Dictionary<string, Sprite>();

        readonly Image[] parts = new Image[6];
        Image lungs, stomach, heart, brain, noLungs, noStomach, noHeart; // no...: the empty shape behind it
        RectTransform beating;
        float beat;

        // How much each part is calling, 0 to 1, in the order of BodySignal: the rest is grey. null: all of it in colour.
        public float[] calling;
        // And how much each part lights up right now, because it was hit this very moment.
        public float[] flashing;

        public static BodyFigure Create(Transform parent, Vector2 anchor, Vector2 position, float height)
        {
            var place = new GameObject("Body Figure", typeof(RectTransform)).GetComponent<RectTransform>();
            place.SetParent(parent, false);
            place.anchorMin = place.anchorMax = anchor;
            place.anchoredPosition = position;
            place.sizeDelta = new Vector2(height * 0.5f, height);
            var figure = place.gameObject.AddComponent<BodyFigure>();
            figure.Build(place);
            return figure;
        }

        void Build(RectTransform place)
        {
            Layer("Outline", place, new Color(0f, 0f, 0f, 0.7f));
            for (int i = 0; i < parts.Length; i++) parts[i] = Layer(Pictures[i], place, Fine);
            noLungs = Layer("Lungs", place, Empty);
            noStomach = Layer("Stomach", place, Empty);
            lungs = Filling("Lungs", place, Air);
            stomach = Filling("Stomach", place, SoSo);
            brain = Layer("Brain", place, Sober);

            beating = new GameObject("Beating", typeof(RectTransform)).GetComponent<RectTransform>();
            beating.SetParent(place, false);
            beating.anchorMin = Vector2.zero;
            beating.anchorMax = Vector2.one;
            beating.sizeDelta = Vector2.zero;
            beating.pivot = HeartAt;
            noHeart = Layer("Heart", beating, Empty);
            heart = Filling("Heart", beating, Blood);
        }

        void Update()
        {
            BodyState body = PlayerBody.State;
            for (int i = 0; i < parts.Length; i++)
            {
                Color colour = Color.Lerp(Numb, Colour(body.condition[i]), Calling((BodySignal)i));
                parts[i].color = Color.Lerp(colour, Color.white, flashing == null ? 0f : flashing[i] * 0.7f);
            }
            lungs.fillAmount = Within(0.53f, 0.76f, PlayerBody.Breath);
            stomach.fillAmount = Within(0.44f, 0.54f, body.food);
            heart.fillAmount = Within(0.64f, 0.76f, body.energy);
            Organ(BodySignal.Breath, lungs, noLungs, Air, Empty);
            Organ(BodySignal.Food, stomach, noStomach, FoodColour(body.foodQuality), Empty);
            Organ(BodySignal.Energy, heart, noHeart, Blood, Empty);
            brain.color = Color.Lerp(Numb, BuzzColour(body.buzz), Calling(BodySignal.Buzz));
            brain.color = Color.Lerp(brain.color, Color.white, flashing == null ? 0f : flashing[(int)BodySignal.Buzz] * 0.7f);

            // A coffee makes it race for as long as it works.
            float hurry = Mathf.Clamp01(1f - PlayerBody.CalmNow / 100f) + 1f - PlayerBody.Breath / 100f + (body.wiredLeft > 0f ? CoffeeHurries : 0f);
            beat += Time.deltaTime * Mathf.Lerp(0.8f, 2.4f, hurry * 0.6f);
            float t = beat % 1f; // two thumps and a rest
            beating.localScale = Vector3.one * (1f + 0.16f * Mathf.Exp(-t * 14f) + (t > 0.25f ? 0.10f * Mathf.Exp(-(t - 0.25f) * 14f) : 0f));
        }

        float Calling(BodySignal signal) => calling == null ? 1f : calling[(int)signal];

        // One that calls because it's nearly empty has little left to show, so its whole shape throbs.
        void Organ(BodySignal signal, Image filling, Image shape, Color colour, Color empty)
        {
            float call = Calling(signal);
            colour = Color.Lerp(colour, Color.white, flashing == null ? 0f : flashing[(int)signal] * 0.7f);
            filling.color = new Color(colour.r, colour.g, colour.b, call);
            Color throbbing = Bad;
            throbbing.a = 0.75f + 0.25f * Mathf.Sin(Time.time * 7f);
            shape.color = calling == null ? empty : Color.Lerp(empty, throbbing, call);
        }

        // Full isn't the same as fed: brown is junk, green is good.
        public static Color FoodColour(float quality) => quality < 50f ? Color.Lerp(Junk, SoSo, quality / 50f) : Color.Lerp(SoSo, Good, (quality - 50f) / 50f);

        // 0 is pink, 100 is a very dark blue.
        public static Color BuzzColour(float buzz) => buzz < 50f ? Color.Lerp(Sober, Buzzing, buzz / 50f) : Color.Lerp(Buzzing, Gone, (buzz - 50f) / 50f);

        public static Color Colour(float condition)
        {
            if (condition > 60f) return Color.Lerp(Worn, Fine, (condition - 60f) / 35f);
            if (condition > 25f) return Color.Lerp(Bad, Worn, (condition - 25f) / 35f);
            return Color.Lerp(Wrecked, Bad, condition / 25f);
        }

        // Every picture is of the whole figure, so filling a part means filling from its bottom to its top.
        static float Within(float bottom, float top, float value) => Mathf.Lerp(bottom, top, value / 100f);

        static Image Filling(string picture, Transform parent, Color colour)
        {
            Image image = Layer(picture, parent, colour);
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Vertical;
            image.fillOrigin = (int)Image.OriginVertical.Bottom;
            return image;
        }

        static Image Layer(string picture, Transform parent, Color colour)
        {
            var image = new GameObject(picture, typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.sizeDelta = Vector2.zero;
            image.sprite = Load(picture);
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        static Sprite Load(string picture)
        {
            if (loaded.TryGetValue(picture, out Sprite sprite) && sprite != null) return sprite;
            var texture = Resources.Load<Texture2D>("Body/" + picture);
            if (texture == null) return null;
            return loaded[picture] = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        }
    }
}
