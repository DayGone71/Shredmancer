using Shredmancer.Bodies;
using UnityEngine;

namespace Shredmancer.Room
{
    // Seeing double when you've had too much: two pictures that slide apart and together, and neither of them sharp.
    // RoomPlayer puts it on your eyes. How much of it is in BodyRules (BlurFrom).
    [RequireComponent(typeof(Camera))]
    public class DrunkView : MonoBehaviour
    {
        const float Apart = 0.018f, Soft = 0.006f; // at its worst, in shares of the screen's width
        const float ComesIn = 0.35f;               // a second

        static readonly int ApartId = Shader.PropertyToID("_Apart"), SoftId = Shader.PropertyToID("_Soft");

        Material material;
        float amount;

        void Awake()
        {
            var shader = Resources.Load<Shader>("DrunkView");
            if (shader != null && shader.isSupported) material = new Material(shader);
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }

        void Update() => amount = Mathf.MoveTowards(amount, PlayerBody.Blur, ComesIn * Time.deltaTime);

        void OnRenderImage(RenderTexture picture, RenderTexture screen)
        {
            if (material == null || amount <= 0f)
            {
                Graphics.Blit(picture, screen);
                return;
            }
            float time = Time.time;
            float slides = 0.65f + 0.35f * Mathf.Sin(time * 0.9f);
            material.SetVector(ApartId, new Vector4(slides, 0.3f * Mathf.Sin(time * 0.57f)) * (Apart * amount));
            material.SetFloat(SoftId, Soft * amount * (0.8f + 0.2f * Mathf.Sin(time * 1.3f)));
            Graphics.Blit(picture, screen, material);
        }
    }
}
