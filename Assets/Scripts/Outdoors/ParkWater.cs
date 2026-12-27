using UnityEngine;

namespace Shredmancer.Outdoors
{
    // The pond: it drifts a little, and has some of the colour of the sky in it.
    public class ParkWater : MonoBehaviour
    {
        const float Drift = 0.012f, SkyInIt = 0.5f;
        static readonly int Bump = Shader.PropertyToID("_BumpMap"), Emission = Shader.PropertyToID("_EmissionColor");

        Material material;

        void Start()
        {
            material = GetComponent<Renderer>().material; // its own copy
            material.EnableKeyword("_EMISSION");
        }

        void Update()
        {
            float t = Time.time * Drift;
            var way = new Vector2(Mathf.Repeat(t, 1f), Mathf.Repeat(t * 0.6f, 1f) + 0.03f * Mathf.Sin(Time.time * 0.4f));
            material.mainTextureOffset = way;
            material.SetTextureOffset(Bump, way);
            material.SetColor(Emission, RenderSettings.fogColor * SkyInIt);
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
