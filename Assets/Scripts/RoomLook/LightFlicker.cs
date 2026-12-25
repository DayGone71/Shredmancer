using UnityEngine;

namespace Shredmancer.RoomLook
{
    // Makes a light, and the thing that glows with it, waver like a candle or buzz like bad neon.
    // To borrow the light for something else, disable this first and enable it again afterwards.
    [RequireComponent(typeof(Light))]
    public class LightFlicker : MonoBehaviour
    {
        public Renderer glow;                       // optional: dims together with the light
        [Range(0f, 1f)] public float waver = 0.25f; // how much it breathes all the time
        public float speed = 6f;
        [Range(0f, 1f)] public float dropouts;      // how often it nearly goes out (neon)

        Light lamp;
        float fullIntensity;
        Color normalColour, fullGlow;
        MaterialPropertyBlock block;

        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            lamp = GetComponent<Light>();
            fullIntensity = lamp.intensity;
            normalColour = lamp.color;
            block = new MaterialPropertyBlock();
            if (glow != null) fullGlow = glow.sharedMaterial.GetColor(EmissionColor);
        }

        void Update()
        {
            float seed = transform.position.x * 7.3f + transform.position.z * 3.1f; // so no two match
            float level = 1f - waver * Mathf.PerlinNoise(Time.time * speed, seed);

            // Now and then neon stutters: a slow noise picks the moment, a fast one does the buzzing.
            if (dropouts > 0f && Mathf.PerlinNoise(Time.time * 0.7f, seed + 50f) < dropouts &&
                Mathf.PerlinNoise(Time.time * 22f, seed + 90f) < 0.5f) level *= 0.25f;

            lamp.intensity = fullIntensity * level;
            lamp.color = normalColour; // in case a duel borrowed the light
            if (glow == null) return;
            block.SetColor(EmissionColor, fullGlow * level);
            glow.SetPropertyBlock(block);
        }
    }
}
