using Shredmancer.Songs;
using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Pit
{
    // What you see of your own shoulder check, besides the shoulder: a crescent on that side that drives in towards
    // the middle, and streaks rushing past. Bigger with a bigger run-up. It flashes white when you get somebody.
    [RequireComponent(typeof(CanvasRenderer))]
    public class CheckSign : MaskableGraphic
    {
        const float Fades = 0.22f; // seconds
        const int Streaks = 26, Steps = 18;
        static readonly Color Orange = new Color(1f, 0.55f, 0.1f);

        float side = 1f, power, lasts = 0.3f, age = 9f, hitAge = 9f;

        public static CheckSign Create(Transform owner)
        {
            var canvas = new GameObject("Check Sign", typeof(Canvas), typeof(CanvasScaler));
            canvas.transform.SetParent(owner, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = -1; // behind the words
            MusicScreens.FitCanvas(canvas.GetComponent<CanvasScaler>());
            var sign = new GameObject("Sign", typeof(RectTransform)).AddComponent<CheckSign>();
            sign.transform.SetParent(canvas.transform, false);
            sign.rectTransform.anchorMin = Vector2.zero;
            sign.rectTransform.anchorMax = Vector2.one;
            sign.rectTransform.sizeDelta = Vector2.zero;
            sign.raycastTarget = false;
            sign.enabled = false;
            return sign;
        }

        // side: -1 = left, 1 = right. power: 0..1. lasts: seconds the lunge takes.
        public void Begin(float side, float power, float lasts)
        {
            this.side = side;
            this.power = Mathf.Clamp01(power);
            this.lasts = lasts;
            age = 0f;
            hitAge = 9f;
            enabled = true;
            SetVerticesDirty();
        }

        public void Hit() => hitAge = 0f;

        void Update()
        {
            age += Time.deltaTime;
            hitAge += Time.deltaTime;
            if (age > lasts + Fades && hitAge > Fades) enabled = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float there = Mathf.Clamp01(age / lasts);
            float flash = Mathf.Clamp01(1f - hitAge / Fades);
            float seen = Mathf.Max(flash, Mathf.Clamp01(age / 0.04f) * Mathf.Clamp01(1f - (age - lasts) / Fades));
            if (seen <= 0f) return;
            Crescent(mesh, there, flash, seen);
            Rush(mesh, there, seen);
        }

        // Thick in the middle, pointed at both ends.
        void Crescent(VertexHelper mesh, float there, float flash, float seen)
        {
            Color color = Color.Lerp(Orange, Color.white, flash);
            float size = Mathf.Lerp(150f, 260f, power) * (1f + 0.35f * flash);
            float thick = Mathf.Lerp(26f, 62f, power) * (1f + 0.5f * flash);
            float out_ = Mathf.Lerp(330f, 20f, 1f - (1f - there) * (1f - there));
            var middle = new Vector2(side * out_, -40f);
            int first = mesh.currentVertCount;
            for (int i = 0; i <= Steps; i++)
            {
                float along = i / (float)Steps * 2f - 1f; // -1 = the bottom end, 1 = the top end
                float angle = along * 62f * Mathf.Deg2Rad;
                var way = new Vector2(side * Mathf.Cos(angle), Mathf.Sin(angle));
                float half = thick * (1f - along * along) * 0.5f;
                Color bright = color, faint = color;
                bright.a = 0.85f * seen;
                faint.a = 0.15f * seen; // it trails off outwards
                mesh.AddVert(middle + way * (size - half), bright, Vector2.zero);
                mesh.AddVert(middle + way * (size + half * 2f), faint, Vector2.zero);
                if (i == 0) continue;
                int at = first + i * 2;
                mesh.AddTriangle(at - 2, at - 1, at);
                mesh.AddTriangle(at - 1, at + 1, at);
            }
        }

        // From the edges of the screen, most of them on the side you throw forwards.
        void Rush(VertexHelper mesh, float there, float seen)
        {
            float far = rectTransform.rect.size.magnitude * 0.5f;
            for (int i = 0; i < Streaks; i++)
            {
                float chance = Mathf.Repeat(i * 0.618f, 1f), other = Mathf.Repeat(i * 0.381f + 0.2f, 1f);
                float angle = (i + other * 0.7f) / Streaks * Mathf.PI * 2f;
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float mine = way.x * side > 0f ? 1f : 0.4f;
                float inner = far * Mathf.Lerp(0.72f, 0.5f, chance * power) + far * 0.25f * there;
                var across = new Vector2(-way.y, way.x) * (Mathf.Lerp(5f, 13f, other) * (0.5f + power));
                Color edge = new Color(1f, 0.86f, 0.7f, Mathf.Lerp(0.12f, 0.45f, power) * mine * seen), tip = edge;
                tip.a = 0f;
                int at = mesh.currentVertCount;
                mesh.AddVert(way * inner, tip, Vector2.zero);
                mesh.AddVert(way * far * 1.05f + across, edge, Vector2.zero);
                mesh.AddVert(way * far * 1.05f - across, edge, Vector2.zero);
                mesh.AddTriangle(at, at + 1, at + 2);
            }
        }
    }
}
