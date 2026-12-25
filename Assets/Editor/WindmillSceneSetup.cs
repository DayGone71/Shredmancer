using System.IO;
using Shredmancer.Characters;
using Shredmancer.Windmill;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Shredmancer.EditorTools
{
    // Adds the menu item  Shredmancer > Scenes > Create Windmill Scene.
    // It builds the characters, the stage and the HUD, connects them, and saves the scene.
    public static class WindmillSceneSetup
    {
        const string ScenePath = "Assets/Scenes/Windmill.unity";

        [MenuItem("Shredmancer/Scenes/Create Windmill Scene")]
        static void CreateScene()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Still playing", "Press Play again to stop, then run this menu item.", "OK");
                return;
            }
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                EditorUtility.DisplayDialog("Text package missing",
                    "Run Window > TextMeshPro > Import TMP Essential Resources first, then this menu item again.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Replace the windmill scene?",
                    ScenePath + " already exists. Replacing it loses any changes you made to it.",
                    "Replace", "Cancel")) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            WindmillBody vargoth = CharacterFactory.Vargoth();
            WindmillBody chad = CharacterFactory.ChadLevi();
            vargoth.transform.position = new Vector3(0.85f, 0f, 0f);
            chad.transform.position = new Vector3(-0.85f, 0f, 0f);
            foreach (HairLocks hair in Object.FindObjectsByType<HairLocks>(FindObjectsSortMode.None)) hair.Restart();

            StageShow show = BuildStage(vargoth.transform.position, chad.transform.position);
            WindmillCamera view = BuildCamera(vargoth.transform.position);
            WindmillHud hud = BuildHud();

            var gameObject = new GameObject("Windmill Game", typeof(AudioSource));
            var metronome = gameObject.AddComponent<Metronome>();

            // Fill in the game's private Inspector slots.
            var game = new SerializedObject(gameObject.AddComponent<WindmillGame>());
            SetArray(game.FindProperty("bodies"), vargoth, chad);
            game.FindProperty("show").objectReferenceValue = show;
            game.FindProperty("hud").objectReferenceValue = hud;
            game.FindProperty("view").objectReferenceValue = view;
            game.FindProperty("metronome").objectReferenceValue = metronome;
            game.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.Log("[Windmill] Scene saved to " + ScenePath + ". Press Play, click in the Game view, then press Space.");
        }

        public static void SetArray(SerializedProperty list, params Object[] items)
        {
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        static StageShow BuildStage(params Vector3[] characters)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.18f, 0.22f);

            Material floor = CharacterFactory.Plain("Stage Floor", new Color(0.13f, 0.10f, 0.10f), 0f, 0.35f);
            Material wall = CharacterFactory.Plain("Stage Wall", new Color(0.09f, 0.07f, 0.09f), 0f, 0.1f);
            Material amp = CharacterFactory.Plain("Amp Cabinet", new Color(0.05f, 0.05f, 0.055f), 0f, 0.3f);
            Material grille = CharacterFactory.Plain("Amp Grille", new Color(0.17f, 0.16f, 0.15f), 0f, 0.05f);

            Transform stage = new GameObject("Stage").transform;
            Box("Floor", stage, floor, new Vector3(0f, -0.1f, 0f), new Vector3(16f, 0.2f, 9f));
            Box("Wall", stage, wall, new Vector3(0f, 2.9f, -2.2f), new Vector3(16f, 6f, 0.2f));
            for (int stack = -1; stack <= 1; stack++)
            for (int cabinet = 0; cabinet < 2; cabinet++)
            {
                var position = new Vector3(stack * 1.7f, 0.4f + cabinet * 0.8f, -1.7f);
                Box("Cabinet", stage, amp, position, new Vector3(0.85f, 0.78f, 0.45f));
                Box("Grille", stage, grille, position + new Vector3(0f, 0f, 0.225f), new Vector3(0.75f, 0.68f, 0.02f));
            }

            var show = stage.gameObject.AddComponent<StageShow>();
            show.keyLight = Spot("Key light", stage, new Vector3(-0.8f, 3.4f, 4f), new Color(1f, 0.93f, 0.82f), 2.0f, true);
            show.leftLight = Spot("Left light", stage, new Vector3(3f, 3.2f, -0.8f), LightLooks.All[0].left, 4f, false);
            show.rightLight = Spot("Right light", stage, new Vector3(-3f, 3.2f, -0.8f), LightLooks.All[0].right, 4f, false);

            Material smoke = CharacterFactory.Glow("Smoke", "Assets/Stage/SmokePuff.png", false);
            Material beam = CharacterFactory.Glow("Light Beam", "Assets/Stage/LightBeam.png", true);
            Box("Light bar", stage, amp, new Vector3(0f, 3.62f, -1.95f), new Vector3(5f, 0.08f, 0.08f));

            show.sides = new StageShow.Side[characters.Length];
            for (int i = 0; i < characters.Length; i++)
                show.sides[i] = BuildSide(stage, characters[i], amp, smoke, beam);
            return show;
        }

        // One character's half of the effects: two smoke machines, five beams and a light.
        static StageShow.Side BuildSide(Transform stage, Vector3 character, Material box, Material smoke, Material beam)
        {
            var side = new StageShow.Side { smoke = new ParticleSystem[2], beams = new LineRenderer[5] };
            for (int i = 0; i < side.smoke.Length; i++)
            {
                Vector3 position = character + new Vector3(i == 0 ? -0.5f : 0.5f, 0.08f, -0.95f);
                Box("Smoke machine", stage, box, position, new Vector3(0.24f, 0.16f, 0.24f));
                side.smoke[i] = BuildSmoke(stage, position + Vector3.up * 0.1f, smoke);
            }
            for (int i = 0; i < side.beams.Length; i++)
                side.beams[i] = BuildBeam(stage, character + new Vector3((i - 2) * 0.32f, 3.55f, -1.85f), beam);

            side.wash = Spot("Wash light", stage, character + new Vector3(0f, 3.4f, -1.4f), Color.white, 0f, false);
            side.wash.transform.LookAt(character + new Vector3(0f, 0.8f, 0.2f));
            side.wash.spotAngle = 55f;
            return side;
        }

        public static ParticleSystem BuildSmoke(Transform stage, Vector3 position, Material material)
        {
            var smoke = new GameObject("Smoke", typeof(ParticleSystem)).GetComponent<ParticleSystem>();
            smoke.transform.SetParent(stage, false);
            smoke.transform.localPosition = position;
            smoke.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // blow straight up

            ParticleSystem.MainModule main = smoke.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3f);
            main.startSpeed = 5f; // StageShow changes this with the amount
            main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 250;

            ParticleSystem.EmissionModule emission = smoke.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 7f;
            shape.radius = 0.04f;

            // Shoots out fast, then hangs in the air.
            ParticleSystem.LimitVelocityOverLifetimeModule drag = smoke.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 0.35f;
            drag.dampen = 0.09f;

            ParticleSystem.SizeOverLifetimeModule size = smoke.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.15f, 1f, 1f));

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.7f, 0.45f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule color = smoke.colorOverLifetime;
            color.enabled = true;
            color.color = fade;

            ParticleSystem.RotationOverLifetimeModule spin = smoke.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);

            smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            return smoke;
        }

        static LineRenderer BuildBeam(Transform stage, Vector3 position, Material material)
        {
            var beam = new GameObject("Light beam").AddComponent<LineRenderer>();
            beam.transform.SetParent(stage, false);
            beam.transform.localPosition = position;
            beam.sharedMaterial = material;
            beam.positionCount = 24; // plenty of points keep the widening beam smooth
            for (int i = 0; i < beam.positionCount; i++) beam.SetPosition(i, position);
            beam.startWidth = 0.08f;
            beam.endWidth = 0.75f;
            beam.shadowCastingMode = ShadowCastingMode.Off;
            beam.receiveShadows = false;
            beam.enabled = false; // StageShow switches it on
            return beam;
        }

        static void Box(string name, Transform parent, Material material, Vector3 position, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
        }

        static Light Spot(string name, Transform parent, Vector3 position, Color color, float intensity, bool shadows)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.transform.LookAt(new Vector3(0f, 1f, 0f));
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = 12f;
            light.spotAngle = 75f;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            return light;
        }

        static WindmillCamera BuildCamera(Vector3 target)
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.015f, 0.025f);
            camera.fieldOfView = 40f;
            camera.nearClipPlane = 0.05f;
            // Both characters in frame until you press Play.
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 1.35f, 3.9f), Quaternion.Euler(5f, 180f, 0f));
            var view = cameraObject.AddComponent<WindmillCamera>();
            view.target = target;
            return view;
        }

        public static WindmillHud BuildHud()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var hud = canvas.AddComponent<WindmillHud>();
            var bottomRight = new Vector2(1f, 0f);
            RectTransform diamond = hud.diamond = Rect("Key Diamond", canvas.transform, bottomRight, new Vector2(-250f, 230f), new Vector2(300f, 300f));

            hud.marker = Square("Marker", diamond, Vector2.zero, 26f, new Color(1f, 0.76f, 0.25f)).rectTransform;
            hud.marker.localRotation = Quaternion.Euler(0f, 0f, 45f);
            hud.keys = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI / 2f;
                var position = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * hud.radius;
                hud.keys[i] = Square("Key " + WindmillJudge.Sequence[i], diamond, position, 78f, new Color(0.16f, 0.13f, 0.15f, 0.95f));
                TMP_Text letter = Text("Letter", hud.keys[i].transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(78f, 78f), 44f, TextAlignmentOptions.Center);
                letter.text = WindmillJudge.Sequence[i].ToString();
            }
            hud.marker.SetAsLastSibling(); // drawn over the keys

            var middle = new Vector2(0.5f, 0.5f);
            hud.centre = Text("Streak", diamond, middle, Vector2.zero, new Vector2(110f, 70f), 40f, TextAlignmentOptions.Center);
            hud.verdict = Text("Verdict", diamond, middle, new Vector2(0f, 205f), new Vector2(420f, 60f), 42f, TextAlignmentOptions.Center);
            hud.stats = Text("Stats", canvas.transform, Vector2.zero, new Vector2(340f, 150f), new Vector2(560f, 160f), 28f, TextAlignmentOptions.BottomLeft);
            hud.settings = Text("Settings", canvas.transform, new Vector2(0f, 1f), new Vector2(340f, -110f), new Vector2(560f, 140f), 30f, TextAlignmentOptions.TopLeft);
            hud.message = Text("Message", canvas.transform, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(1000f, 190f), 60f, TextAlignmentOptions.Top);

            BuildDuelHud(hud, canvas.transform);

            TMP_Text help = hud.help = Text("Controls", canvas.transform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1800f, 36f), 20f, TextAlignmentOptions.Center);
            help.color = new Color(1f, 1f, 1f, 0.55f); // WindmillGame writes the text
            return hud;
        }

        static void BuildDuelHud(WindmillHud hud, Transform canvas)
        {
            hud.panels = new WindmillHud.DuelPanel[2];
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0;
                TextAlignmentOptions alignment = left ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.TopRight;
                RectTransform panel = Rect(left ? "Left Duellist" : "Right Duellist", canvas,
                    new Vector2(left ? 0f : 1f, 0f), new Vector2(left ? 280f : -280f, 175f), new Vector2(440f, 230f));
                var middle = new Vector2(0.5f, 0.5f);
                hud.panels[i] = new WindmillHud.DuelPanel
                {
                    panel = panel.gameObject,
                    title = Text("Name", panel, middle, new Vector2(0f, 90f), new Vector2(440f, 40f), 30f, alignment),
                    rank = Text("Rank", panel, middle, new Vector2(0f, 25f), new Vector2(440f, 90f), 76f, alignment),
                    score = Text("Score", panel, middle, new Vector2(0f, -55f), new Vector2(440f, 70f), 26f, alignment),
                    verdict = Text("Verdict", panel, middle, new Vector2(0f, -105f), new Vector2(440f, 36f), 26f, alignment),
                };
            }

            // Slides towards whoever is ahead.
            RectTransform bar = Rect("Lead Bar", canvas, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(hud.leadBarWidth, 8f));
            bar.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.18f);
            hud.leadBar = bar.gameObject;
            hud.leadMarker = Square("Lead Marker", bar, Vector2.zero, 22f, new Color(1f, 0.76f, 0.25f)).rectTransform;
            hud.leadMarker.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static Image Square(string name, Transform parent, Vector2 position, float size, Color color)
        {
            var image = Rect(name, parent, new Vector2(0.5f, 0.5f), position, new Vector2(size, size)).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static TMP_Text Text(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
        {
            var text = Rect(name, parent, anchor, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }
    }
}
