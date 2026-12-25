using System.IO;
using Shredmancer.Characters;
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
    // Menu: Shredmancer > Scenes > Create Character Creator Scene. It also makes the parts that random people are built from.
    public static class CharacterCreatorSetup
    {
        const string ScenePath = "Assets/Scenes/CharacterCreator.unity";

        [MenuItem("Shredmancer/Scenes/Create Character Creator Scene")]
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
                !EditorUtility.DisplayDialog("Replace the creator scene?",
                    ScenePath + " already exists. Replacing it loses any changes you made to it.",
                    "Replace", "Cancel")) return;

            PersonFactory.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.32f, 0.29f, 0.34f);

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.position = new Vector3(0f, -0.1f, 0f);
            floor.transform.localScale = new Vector3(20f, 0.2f, 14f);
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
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 1.3f, 4.5f), Quaternion.Euler(4.5f, 180f, 0f));

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvas = new GameObject("Creator Screen", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f; // the list of sliders needs the full height

            var creator = new GameObject("Character Creator").AddComponent<CharacterCreator>();
            creator.view = camera;
            creator.panel = canvas.AddComponent<CreatorPanel>();

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.Log("[Creator] Scene saved to " + ScenePath + ". Press Play: drag or Q/E to turn, scroll to zoom, hold Space to windmill.");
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
