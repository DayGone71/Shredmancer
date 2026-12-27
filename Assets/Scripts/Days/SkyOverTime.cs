using System;
using System.Collections.Generic;
using Shredmancer.Room;
using Shredmancer.World;
using UnityEngine;

namespace Shredmancer.Days
{
    // Makes the light outside follow the clock: the sky, the sun and the moon, the fog, and the lamps on the street.
    // It only works while the game runs and changes nothing in the scene itself, so the street and the park stay built for night.
    // In the flat and in the coffee shop it's the view from the window.
    //
    // The sun comes up over the city and goes down over the field behind the house. The moon goes the same way.
    public class SkyOverTime : MonoBehaviour
    {
        // How it looks with the sun at a certain height. In between, one goes over into the other.
        struct Look
        {
            public float height; // of the sun, in degrees
            public Color top, horizon, glow, cloud, city, cityNear, fog, ambient, sun;
            public float sunlight, night, lamps; // night: how much of the painted night sky. lamps: 0 = off
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);

        // Lowest sun first. The first one is the night as the scene was built: its fog and ambient light come from there.
        static readonly Look[] Looks =
        {
            new Look { height = -9f, top = C(0.05f, 0.04f, 0.10f), horizon = C(0.16f, 0.08f, 0.18f), glow = C(0f, 0f, 0f), cloud = C(0.10f, 0.07f, 0.14f), city = C(0.08f, 0.05f, 0.12f), cityNear = C(0.05f, 0.04f, 0.07f), sun = C(1f, 0.4f, 0.2f), sunlight = 0f, night = 1f, lamps = 1f },
            new Look { height = -3f, top = C(0.13f, 0.10f, 0.26f), horizon = C(0.42f, 0.20f, 0.34f), glow = C(0.50f, 0.16f, 0.02f), cloud = C(0.30f, 0.15f, 0.28f), city = C(0.20f, 0.12f, 0.24f), cityNear = C(0.12f, 0.08f, 0.15f), fog = C(0.24f, 0.13f, 0.22f), ambient = C(0.40f, 0.32f, 0.44f), sun = C(1f, 0.40f, 0.18f), sunlight = 0f, night = 0.45f, lamps = 1f },
            new Look { height = 3f, top = C(0.26f, 0.24f, 0.46f), horizon = C(0.78f, 0.44f, 0.38f), glow = C(0.40f, 0.20f, 0.02f), cloud = C(0.66f, 0.36f, 0.38f), city = C(0.44f, 0.29f, 0.38f), cityNear = C(0.31f, 0.21f, 0.29f), fog = C(0.56f, 0.36f, 0.36f), ambient = C(0.46f, 0.37f, 0.44f), sun = C(1f, 0.52f, 0.26f), sunlight = 0.65f, night = 0f, lamps = 0.6f },
            new Look { height = 14f, top = C(0.36f, 0.45f, 0.62f), horizon = C(0.86f, 0.72f, 0.56f), glow = C(0.16f, 0.10f, 0.02f), cloud = C(0.90f, 0.76f, 0.66f), city = C(0.62f, 0.54f, 0.54f), cityNear = C(0.48f, 0.40f, 0.42f), fog = C(0.74f, 0.64f, 0.56f), ambient = C(0.60f, 0.53f, 0.54f), sun = C(1f, 0.78f, 0.52f), sunlight = 1.15f, night = 0f, lamps = 0f },
            new Look { height = 32f, top = C(0.33f, 0.50f, 0.66f), horizon = C(0.78f, 0.80f, 0.74f), glow = C(0.05f, 0.04f, 0.01f), cloud = C(0.92f, 0.90f, 0.86f), city = C(0.63f, 0.64f, 0.64f), cityNear = C(0.50f, 0.49f, 0.50f), fog = C(0.70f, 0.72f, 0.68f), ambient = C(0.74f, 0.72f, 0.71f), sun = C(1f, 0.93f, 0.80f), sunlight = 1.35f, night = 0f, lamps = 0f },
        };

        const float Tilt = 30f;                        // degrees: how far from straight overhead they pass
        const float MoonUp = 18f, MoonDown = 7f;       // hours
        const float CloudsPerHour = 0.012f;            // of the way around
        static readonly Color FlatByDay = C(0.42f, 0.40f, 0.38f);
        static readonly int FirstRoomLayer = 10, LastRoomLayer = 15; // inside the house, with lamps of their own

        // How much of it is left by day, of what glows on the street.
        static readonly Dictionary<string, float> GlowByDay = new Dictionary<string, float>
        {
            { "Streetlight Glow", 0.15f }, { "Park Lamp Glow", 0.2f }, { "Bulb Glow", 0.3f }, { "Window_0", 0.4f }, { "Window_1", 0.4f }, { "Window_2", 0.4f }, { "Window_3", 1.3f },
        };

        // The same for lamps. The neon keeps burning: nobody ever turned it off.
        static readonly Dictionary<string, float> LampByDay = new Dictionary<string, float>
        {
            { "Streetlight glow", 0f }, { "Park lamp light", 0f }, { "Porch light", 0f }, { "Back light", 0f }, { "Yard light", 0f }, { "Window light", 0f }, { "Door light", 0f },
            { "Marquee light", 0.3f }, { "Shop light", 0.4f }, { "Light from the machines", 0.4f },
        };

        static readonly Color EndByDay = C(0.52f, 0.46f, 0.49f); // the buildings past the barriers
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        class Glow { public Material material; public Color full; public float byDay; }
        class Lamp { public Light light; public float full, byDay; }

        readonly List<Material> made = new List<Material>();
        readonly List<Glow> glows = new List<Glow>();
        readonly List<Lamp> lamps = new List<Lamp>();
        Material sky, view, ends;
        Color endsAtNight, moonColor, nightAmbient, nightFog;
        Light big;             // the sun, or the moon
        float moonlight;
        double shown = double.NegativeInfinity;

        // Before anything in the scene starts.
        public static void Hang(string scene)
        {
            if (scene != Places.Street && scene != Places.Park && scene != Places.Room && scene != Places.Coffee) return;
            var over = new GameObject("Sky Over Time").AddComponent<SkyOverTime>();
            over.nightAmbient = RenderSettings.ambientLight;
            over.nightFog = RenderSettings.fogColor;
            if (scene == Places.Street || scene == Places.Park) over.TakeStreet();
            else over.TakeWindow();
            over.LateUpdate();
        }

        void TakeStreet()
        {
            sky = Make("Sky/SkyOverTime");
            if (sky != null)
            {
                Texture2D shapes = Resources.Load<Texture2D>("Sky/SkyShapes");
                sky.SetTexture("_NightTex", Resources.Load<Texture2D>("Sky/NightSky"));
                sky.SetTexture("_Shapes", shapes);
                sky.SetTexture("_MoonTex", Resources.Load<Texture2D>("Sky/Moon"));
                RenderSettings.skybox = sky;
                var player = FindFirstObjectByType<RoomPlayer>(FindObjectsInactive.Include);
                if (player != null) player.eyes.GetComponent<Camera>().clearFlags = CameraClearFlags.Skybox;

                // The sheets with a painted night city that stood at the ends. It's all in the sky now.
                GameObject old = GameObject.Find("Sky");
                if (old != null)
                    foreach (Transform sheet in old.transform)
                        if (sheet.GetComponent<Renderer>() != null) sheet.gameObject.SetActive(false);
            }

            foreach (Light light in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (light.name == "Moonlight")
                {
                    big = light;
                    moonlight = light.intensity;
                    moonColor = light.color;
                }
                else if (LampByDay.TryGetValue(light.name, out float byDay) && !IsRoom(light.gameObject)) lamps.Add(new Lamp { light = light, full = light.intensity, byDay = byDay });
            }

            // Copies of the materials, because the real ones are files in the project.
            var copies = new Dictionary<Material, Material>();
            foreach (Renderer thing in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (IsRoom(thing.gameObject)) continue;
                Material[] materials = thing.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material copy = CopyOf(materials[i], copies);
                    if (copy == null) continue;
                    materials[i] = copy;
                    changed = true;
                }
                if (changed) thing.sharedMaterials = materials;
            }
        }

        static bool IsRoom(GameObject thing) => thing.layer >= FirstRoomLayer && thing.layer <= LastRoomLayer;

        // Null for a material that stays the same all day.
        Material CopyOf(Material material, Dictionary<Material, Material> copies)
        {
            if (material == null) return null;
            if (copies.TryGetValue(material, out Material copy)) return copy;
            bool isEnd = material.name == "Street End";
            if (!GlowByDay.TryGetValue(material.name, out float byDay) && !isEnd) return null;
            copy = new Material(material);
            made.Add(copy);
            copies[material] = copy;
            if (isEnd)
            {
                ends = copy;
                endsAtNight = material.color;
            }
            else glows.Add(new Glow { material = copy, full = material.GetColor(Emission), byDay = byDay });
            return copy;
        }

        // The flat, and the coffee shop under it: what's painted behind the window.
        void TakeWindow()
        {
            foreach (Renderer thing in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                Material night = thing.sharedMaterial;
                if (night == null || night.name != "Street At Night") continue;
                view = Make("Sky/TwoPictures");
                if (view == null) return;
                view.mainTexture = night.GetTexture("_EmissionMap");
                view.SetTexture("_DayTex", Resources.Load<Texture2D>("Sky/WindowByDay"));
                thing.sharedMaterial = view;
                return;
            }
        }

        Material Make(string shader)
        {
            var found = Resources.Load<Shader>(shader);
            if (found == null)
            {
                Debug.LogWarning($"[Days] Assets/Resources/{shader}.shader is missing, so the sky stays as it was.");
                return null;
            }
            var material = new Material(found);
            made.Add(material);
            return material;
        }

        void OnDestroy()
        {
            foreach (Material material in made) Destroy(material);
        }

        // ---------- Following the clock ----------

        void LateUpdate()
        {
            double now = DayClock.Now;
            if (Math.Abs(now - shown) < 0.002) return; // a few seconds of game time
            shown = now;

            Vector3 sun = WayToSun(DayClock.Hour);
            float height = Mathf.Asin(sun.y) * Mathf.Rad2Deg;
            Look look = At(height);
            if (sky != null || big != null) LightStreet(now, look, sun, height);
            if (view != null)
            {
                float day = 1f - look.night;
                view.SetFloat("_Day", day);
                view.SetColor("_Tint", Color.Lerp(look.horizon, Color.white, Mathf.InverseLerp(3f, 25f, height)));
                RenderSettings.ambientLight = Color.Lerp(nightAmbient, FlatByDay, Mathf.InverseLerp(-6f, 20f, height));
            }
        }

        void LightStreet(double now, Look look, Vector3 sun, float height)
        {
            Vector3 moon = WayToMoon(DayClock.Hour);
            RenderSettings.ambientLight = look.ambient;
            RenderSettings.fogColor = look.fog;
            if (sky != null)
            {
                sky.SetColor("_Top", look.top);
                sky.SetColor("_Horizon", look.horizon);
                sky.SetColor("_Glow", look.glow);
                sky.SetColor("_Cloud", look.cloud);
                sky.SetColor("_City", look.city);
                sky.SetColor("_CityNear", look.cityNear);
                sky.SetColor("_Fog", look.fog);
                sky.SetColor("_SunColor", Color.Lerp(look.sun, Color.white, 0.35f));
                sky.SetFloat("_Night", look.night);
                sky.SetFloat("_Drift", Mathf.Repeat((float)(now * CloudsPerHour % 1.0), 1f));
                sky.SetVector("_SunWay", sun);
                sky.SetVector("_MoonWay", moon);
            }
            if (big != null)
            {
                bool isDay = height > -1f; // both are nearly out when they trade places
                big.transform.rotation = Quaternion.LookRotation(isDay ? -sun : -moon);
                big.color = isDay ? look.sun : moonColor;
                big.intensity = isDay ? look.sunlight : moonlight * Mathf.InverseLerp(-1f, -9f, height) * Mathf.InverseLerp(0f, 0.15f, moon.y);
                big.shadows = isDay ? LightShadows.Soft : LightShadows.None;
                big.shadowStrength = 0.7f;
            }
            foreach (Lamp lamp in lamps)
            {
                float share = Mathf.Lerp(lamp.byDay, 1f, look.lamps);
                lamp.light.enabled = share > 0.01f;
                lamp.light.intensity = lamp.full * share;
            }
            foreach (Glow glow in glows) glow.material.SetColor(Emission, glow.full * Mathf.Lerp(glow.byDay, 1f, look.lamps));
            if (ends != null) ends.color = Color.Lerp(endsAtNight, EndByDay, Mathf.InverseLerp(-6f, 14f, height));
        }

        // From the city (+X) over the street to the field (-X), a bit to the south (-Z). The hours around the stone in the
        // park are laid out with this too.
        public static Vector3 WayToSun(float hour)
        {
            float day = DayRules.Sunset - DayRules.Sunrise, since = Mathf.Repeat(hour - DayRules.Sunrise, 24f);
            float turn = since < day ? since / day : 1f + (since - day) / (24f - day); // 0 to 1 is above the horizon
            return Path(turn * 180f, -Tilt);
        }

        // Under the horizon by day. It passes on the other side of the street.
        public static Vector3 WayToMoon(float hour)
        {
            float night = Mathf.Repeat(MoonDown - MoonUp, 24f), since = Mathf.Repeat(hour - MoonUp, 24f);
            float turn = since < night ? since / night : 1f + (since - night) / (24f - night);
            return Path(turn * 180f, Tilt);
        }

        static Vector3 Path(float degrees, float tilt) => Quaternion.Euler(tilt, 0f, 0f) * (Quaternion.Euler(0f, 0f, degrees) * Vector3.right);

        Look At(float height)
        {
            Look low = Looks[0], high = Looks[Looks.Length - 1];
            for (int i = 0; i < Looks.Length - 1 && height > Looks[i].height; i++)
            {
                low = Looks[i];
                high = Looks[i + 1];
            }
            if (height <= Looks[0].height) high = low;
            float share = high.height > low.height ? Mathf.Clamp01((height - low.height) / (high.height - low.height)) : 0f;
            Color fogLow = low.height == Looks[0].height ? nightFog : low.fog, ambientLow = low.height == Looks[0].height ? nightAmbient : low.ambient;
            Color fogHigh = high.height == Looks[0].height ? nightFog : high.fog, ambientHigh = high.height == Looks[0].height ? nightAmbient : high.ambient;
            return new Look
            {
                height = height,
                top = Color.Lerp(low.top, high.top, share),
                horizon = Color.Lerp(low.horizon, high.horizon, share),
                glow = Color.Lerp(low.glow, high.glow, share),
                cloud = Color.Lerp(low.cloud, high.cloud, share),
                city = Color.Lerp(low.city, high.city, share),
                cityNear = Color.Lerp(low.cityNear, high.cityNear, share),
                fog = Color.Lerp(fogLow, fogHigh, share),
                ambient = Color.Lerp(ambientLow, ambientHigh, share),
                sun = Color.Lerp(low.sun, high.sun, share),
                sunlight = Mathf.Lerp(low.sunlight, high.sunlight, share),
                night = Mathf.Lerp(low.night, high.night, share),
                lamps = Mathf.Lerp(low.lamps, high.lamps, share),
            };
        }
    }
}
