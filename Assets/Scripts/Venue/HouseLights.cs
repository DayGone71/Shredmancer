using UnityEngine;

namespace Shredmancer.Venue
{
    // The big hall's own lights. Only the switches turn them on and off; the band has no say in it.
    public class HouseLights : MonoBehaviour
    {
        public Light[] lamps;
        public Renderer bulbs;
        public bool on = true;

        [Header("The light that is simply everywhere")]
        public Color ceilingOn = new Color(0.34f, 0.30f, 0.32f);
        public Color wallsOn = new Color(0.29f, 0.25f, 0.27f);
        public Color floorOn = new Color(0.19f, 0.16f, 0.17f);
        [Range(0f, 1f)] public float leftWhenOff = 0.45f; // never pitch black, or you'd walk into the bar

        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        void Start() => Apply();

        public void Toggle()
        {
            on = !on;
            Apply();
        }

        // Also called when the scene is made, so it looks right before you press Play.
        public void Apply()
        {
            foreach (Light lamp in lamps) lamp.enabled = on;
            float level = on ? 1f : leftWhenOff;
            RenderSettings.ambientSkyColor = ceilingOn * level;
            RenderSettings.ambientEquatorColor = wallsOn * level;
            RenderSettings.ambientGroundColor = floorOn * level;

            var block = new MaterialPropertyBlock();
            block.SetColor(EmissionColor, bulbs.sharedMaterial.GetColor(EmissionColor) * (on ? 1f : 0.03f));
            bulbs.SetPropertyBlock(block);
        }
    }
}
