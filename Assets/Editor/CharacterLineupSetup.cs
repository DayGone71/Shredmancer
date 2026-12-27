using System.IO;
using Shredmancer.Characters;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Shredmancer.EditorTools
{
    // Menu: Shredmancer > Scenes > Create Character Lineup Scene. Everyone in a row, to look at up close.
    public static class CharacterLineupSetup
    {
        const string ScenePath = "Assets/Scenes/CharacterLineup.unity";

        [MenuItem("Shredmancer/Scenes/Create Character Lineup Scene")]
        static void Create()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop the game first", "Press Play again to leave Play mode, then use this menu item.", "OK");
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
                !EditorUtility.DisplayDialog("Replace the lineup scene?",
                    ScenePath + " already exists. Replacing it loses any changes you made to it.",
                    "Replace", "Cancel")) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.30f, 0.27f, 0.33f);

            PersonFactory.Refresh(); // Sledge's and Lizzy's hair needs them

            // From left to right on screen. The camera looks along -Z, so that is from +X to -X.
            WindmillBody[] cast =
            {
                CharacterFactory.RavahNamah(), CharacterFactory.EtherAdah(), CharacterFactory.ChadLevi(),
                CharacterFactory.Vargoth(), CharacterFactory.MikeJubal(), CharacterFactory.SammieRockbottom(),
                CharacterFactory.UncleJay(), CharacterFactory.SledgeJackson(), CharacterFactory.LizzySparks(),
            };
            for (int i = 0; i < cast.Length; i++) cast[i].transform.position = new Vector3((cast.Length - 1) * 0.65f - i * 1.3f, 0f, 0f);
            foreach (HairLocks hair in Object.FindObjectsByType<HairLocks>(FindObjectsSortMode.None)) hair.Restart();
            foreach (HairTail tail in Object.FindObjectsByType<HairTail>(FindObjectsSortMode.None)) tail.Restart();

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.position = new Vector3(0f, -0.1f, 0f);
            floor.transform.localScale = new Vector3(20f, 0.2f, 12f);
            floor.GetComponent<Renderer>().sharedMaterial = CharacterFactory.Plain("Stage Floor", new Color(0.13f, 0.10f, 0.10f), 0f, 0.35f);

            Sun("Front light", new Vector3(38f, 160f, 0f), new Color(1f, 0.93f, 0.84f), 1.0f, true);
            Sun("Red edge", new Vector3(30f, 40f, 0f), new Color(1f, 0.25f, 0.35f), 0.6f, false);
            Sun("Blue edge", new Vector3(30f, -40f, 0f), new Color(0.35f, 0.45f, 1f), 0.6f, false);

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.04f, 0.06f);
            camera.fieldOfView = 34f;
            camera.nearClipPlane = 0.05f;
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 1.15f, 7.4f), Quaternion.Euler(0f, 180f, 0f));

            var lineup = new GameObject("Lineup").AddComponent<CharacterLineup>();
            lineup.cast = cast;
            lineup.view = camera;
            BuildControlsText();

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.Log("[Lineup] Scene saved to " + ScenePath + ". Press Play: A/D choose, W/S closer, Q/E turn, hold Space to windmill, 1-8 for the mouths, F for the eyes.");
        }

        // Along the bottom of the screen.
        static void BuildControlsText()
        {
            var canvas = new GameObject("Controls", typeof(Canvas), typeof(CanvasScaler));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var rect = (RectTransform)new GameObject("Text", typeof(RectTransform)).transform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 70f);
            rect.sizeDelta = new Vector2(1800f, 110f);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = "A / D  pick a character      W / S  zoom      Q / E  turn      Hold Space  windmill\n" +
                "Mouths:   1  resting     2  closed     3  talk     4  ooh     5  ah     6  laugh     7  scream     8  hiss (Ether, Ravah)     F  change eyes";
            text.fontSize = 32f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.86f, 0.83f, 0.76f);
            text.raycastTarget = false;
        }

        static void Sun(string name, Vector3 angles, Color color, float strength, bool shadows)
        {
            var sun = new GameObject(name).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(angles);
            sun.color = color;
            sun.intensity = strength;
            sun.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }
    }
}
