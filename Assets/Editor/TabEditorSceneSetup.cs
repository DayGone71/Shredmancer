using System.IO;
using Shredmancer.Characters;
using Shredmancer.Gear;
using Shredmancer.Tab;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Shredmancer.EditorTools
{
    // Adds the menu item  Shredmancer > Scenes > Create Tab Editor Scene.
    // It builds the guitarists and their stage, the Canvas, grid, readout and EventSystem,
    // connects them, and saves the scene. After that it's an ordinary scene you can edit by hand.
    public static class TabEditorSceneSetup
    {
        const float TabX = -254f; // the tab sits left of the middle, to leave room for the picture
        const string ScenePath = "Assets/Scenes/TabEditor.unity";

        [MenuItem("Shredmancer/Scenes/Create Tab Editor Scene")]
        static void CreateScene()
        {
#if !ENABLE_INPUT_SYSTEM
            EditorUtility.DisplayDialog("Input System is off",
                "The tab editor reads the keyboard through the Input System.\n\n" +
                "Go to Edit > Project Settings > Player > Other Settings, set Active Input Handling " +
                "to \"Input System Package (New)\", let Unity restart, then run this menu item again.", "OK");
#else
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Still playing", "Press Play again to stop, then run this menu item.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Replace the tab editor scene?",
                    ScenePath + " already exists. Replacing it loses any changes you made to it.",
                    "Replace", "Cancel")) return;

            // TextMeshPro needs its fonts and settings in the project before any text can be made.
            if (Resources.Load<TMP_Settings>("TMP Settings") != null)
            {
                BuildScene();
                return;
            }

            AssetDatabase.importPackageCompleted += OnTmpImported;
            AssetDatabase.importPackageFailed += OnTmpImportFailed;
            string uguiFolder = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_Text).Assembly).resolvedPath;
            AssetDatabase.ImportPackage(
                Path.Combine(uguiFolder, "Package Resources", "TMP Essential Resources.unitypackage"), false);
#endif
        }

        static void OnTmpImported(string packageName)
        {
            StopListening();
            EditorApplication.delayCall += BuildScene; // let the import finish first
        }

        static void OnTmpImportFailed(string packageName, string error)
        {
            StopListening();
            Debug.LogError("[Tab] Couldn't import TMP Essentials: " + error +
                           "\nTry Window > TextMeshPro > Import TMP Essential Resources, then run the menu item again.");
        }

        static void StopListening()
        {
            AssetDatabase.importPackageCompleted -= OnTmpImported;
            AssetDatabase.importPackageFailed -= OnTmpImportFailed;
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            TabStage stage = BuildStage();

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            stage.frame = CreateFrame(canvasObject.transform);

            RectTransform grid = CreateRect("TabGrid", canvasObject.transform);
            grid.anchoredPosition = new Vector2(TabX, 180f);
            var gridView = grid.gameObject.AddComponent<TabGridView>();

            TMP_Text readout = CreateText("Readout", canvasObject.transform, -230f, 420f, 18f);

            TMP_Text help = CreateText("Controls", canvasObject.transform, -490f, 40f, 18f);
            help.color = new Color(1f, 1f, 1f, 0.5f);
            help.text = "Arrows or click: move     0-9: fret     L: link     Delete: clear cell     R: rest whole column";

            // Fill in the controller's private Inspector slots.
            var controller = new SerializedObject(canvasObject.AddComponent<TabEditorController>());
            controller.FindProperty("gridView").objectReferenceValue = gridView;
            controller.FindProperty("readout").objectReferenceValue = readout;
            controller.FindProperty("stage").objectReferenceValue = stage;
            controller.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.Log("[Tab] Scene saved to " + ScenePath + ". Press Play, then click in the Game view.");
        }

        // ---------- The stage ----------

        static TabStage BuildStage()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.055f, 0.05f, 0.065f); // almost dark: the spotlight does the work

            Transform root = new GameObject("Stage").transform;
            var stage = root.gameObject.AddComponent<TabStage>();
            Box("Floor", root, CharacterFactory.Plain("Stage Floor", new Color(0.13f, 0.10f, 0.10f), 0f, 0.35f), new Vector3(0f, -0.1f, 0f), new Vector3(16f, 0.2f, 9f));
            Box("Wall", root, CharacterFactory.Plain("Stage Wall", new Color(0.09f, 0.07f, 0.09f), 0f, 0.1f), new Vector3(0f, 2.9f, -1.6f), new Vector3(16f, 6f, 0.2f));

            // The starter amp stands on a crate behind them, off to one side so it's in the picture.
            var ampSpot = new Vector3(0.40f, 0.5f, -0.62f);
            Material crate = CharacterFactory.Plain("Amp Cabinet", new Color(0.05f, 0.05f, 0.055f), 0f, 0.3f);
            Box("Crate", root, crate, new Vector3(ampSpot.x, ampSpot.y * 0.5f, ampSpot.z), new Vector3(0.62f, ampSpot.y, 0.42f));
            stage.amp = GearFactory.StarterAmp();
            stage.amp.transform.SetParent(root, false);
            stage.amp.transform.localPosition = ampSpot;

            Guitarist mike = GearFactory.Guitarist(CharacterFactory.MikeJubal());
            mike.headbang = 4f; // the most you'll get out of him
            mike.gentleNod = 2.5f;
            stage.guitarists = new[] { GearFactory.Guitarist(CharacterFactory.ChadLevi()), GearFactory.Guitarist(CharacterFactory.Vargoth()), mike,
                GearFactory.Guitarist(CharacterFactory.EtherAdah()), GearFactory.Guitarist(CharacterFactory.RavahNamah()) };
            stage.guitars = new GuitarModel[GuitarPresets.All.Length];
            for (int i = 0; i < stage.guitars.Length; i++)
            {
                stage.guitars[i] = GearFactory.Guitar(GuitarPresets.All[i]);
                stage.guitars[i].transform.SetParent(root, false);
                if (stage.guitars[i].frets == Riff.DefaultMaxFret) stage.guitarIndex = i;
            }
            stage.Prepare();
            foreach (HairLocks hair in Object.FindObjectsByType<HairLocks>(FindObjectsSortMode.None)) hair.Restart();

            // One spotlight, high up in front of them, and two dim coloured lights behind them for the edges.
            var lamp = new Vector3(0.35f, 3.5f, 2.9f);
            Light spotlight = Spot("Spotlight", root, lamp, new Vector3(0f, 0.8f, -0.1f), new Color(1f, 0.92f, 0.78f), 4.2f, 36f, true);
            stage.leftLight = Spot("Left light", root, new Vector3(1.8f, 2.4f, -1.2f), new Vector3(0f, 1.2f, 0f), Color.red, 1.6f, 60f, false);
            stage.rightLight = Spot("Right light", root, new Vector3(-1.8f, 2.4f, -1.2f), new Vector3(0f, 1.2f, 0f), Color.blue, 1.6f, 60f, false);
            BuildBeam(spotlight.transform);
            stage.view = BuildCamera();
            return stage;
        }

        static Camera BuildCamera()
        {
            // This one only fills the screen behind the tab. It sees nothing else.
            Camera backdrop = new GameObject("Background Camera").AddComponent<Camera>();
            backdrop.clearFlags = CameraClearFlags.SolidColor;
            backdrop.backgroundColor = new Color(0.05f, 0.04f, 0.05f);
            backdrop.cullingMask = 0;
            backdrop.depth = -10f;

            // And this one films the stage. TabStage moves it while the scene runs.
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.012f, 0.01f, 0.016f);
            camera.fieldOfView = 26f;
            camera.nearClipPlane = 0.05f;
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 0.75f, 4.6f), Quaternion.Euler(-3f, 180f, 0f));
            return camera;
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

        // The light you can see hanging in the air.
        static void BuildBeam(Transform lamp)
        {
            var beam = new GameObject("Light beam").AddComponent<LineRenderer>();
            beam.transform.SetParent(lamp, false);
            beam.useWorldSpace = false;
            beam.sharedMaterial = CharacterFactory.Glow("Light Beam", "Assets/Stage/LightBeam.png", true);
            beam.positionCount = 24; // plenty of points keep the widening beam smooth
            for (int i = 0; i < beam.positionCount; i++) beam.SetPosition(i, Vector3.forward * (4.2f * i / (beam.positionCount - 1)));
            beam.startWidth = 0.15f;
            beam.endWidth = 2.4f;
            beam.startColor = new Color(1f, 0.9f, 0.7f, 0.35f);
            beam.endColor = new Color(1f, 0.9f, 0.7f, 0.05f);
            beam.shadowCastingMode = ShadowCastingMode.Off;
            beam.receiveShadows = false;
        }

        static Light Spot(string name, Transform parent, Vector3 position, Vector3 target, Color color, float intensity, float angle, bool shadows)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.transform.LookAt(target);
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = 10f;
            light.spotAngle = angle;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            return light;
        }

        // ---------- The canvas ----------

        // The picture in the upper right corner. The camera draws inside it, so it's only an outline.
        static RectTransform CreateFrame(Transform parent)
        {
            var corner = new Vector2(1f, 1f);
            RectTransform frame = CreateRect("Picture Frame", parent);
            frame.anchorMin = frame.anchorMax = frame.pivot = corner;
            frame.anchoredPosition = new Vector2(-24f, -24f);
            frame.sizeDelta = new Vector2(480f, 640f);
            for (int side = 0; side < 4; side++)
            {
                RectTransform line = CreateRect("Edge", frame);
                bool upright = side < 2;
                float end = side % 2;
                line.anchorMin = upright ? new Vector2(end, 0f) : new Vector2(0f, end);
                line.anchorMax = upright ? new Vector2(end, 1f) : new Vector2(1f, end);
                line.sizeDelta = new Vector2(4f, 4f); // 4 thick, and 4 longer than the side it's on
                var image = line.gameObject.AddComponent<Image>();
                image.color = new Color(0.34f, 0.27f, 0.20f);
                image.raycastTarget = false;
            }
            return frame;
        }

        static RectTransform CreateRect(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        static TMP_Text CreateText(string name, Transform parent, float y, float height, float fontSize)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchoredPosition = new Vector2(TabX, y);
            rect.sizeDelta = new Vector2(1350f, height);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
