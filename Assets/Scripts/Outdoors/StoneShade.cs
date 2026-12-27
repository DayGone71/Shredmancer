using Shredmancer.Days;
using UnityEngine;

namespace Shredmancer.Outdoors
{
    // The shadow of the stone at night. A shadow points away from the light, but this one goes to the moon.
    // By day it isn't there, and the real one does what shadows do.
    public class StoneShade : MonoBehaviour
    {
        Renderer picture;
        Material material;
        Color full;

        void Start()
        {
            picture = GetComponent<Renderer>();
            material = picture.material; // its own copy
            full = material.color;
            LateUpdate();
        }

        void LateUpdate()
        {
            float hour = DayClock.Hour;
            Vector3 moon = SkyOverTime.WayToMoon(hour);
            float dark = Mathf.InverseLerp(0.02f, -0.18f, SkyOverTime.WayToSun(hour).y) * Mathf.InverseLerp(0.03f, 0.25f, moon.y);
            picture.enabled = dark > 0.01f;
            if (!picture.enabled) return;
            transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(moon.x, moon.z) * Mathf.Rad2Deg, 0f);
            Color now = full;
            now.a *= dark;
            material.color = now;
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
