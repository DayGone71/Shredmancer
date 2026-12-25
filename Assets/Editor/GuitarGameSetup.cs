using System.IO;
using Shredmancer.Playing;
using Shredmancer.Songs;
using Shredmancer.Windmill;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Shredmancer.EditorTools
{
    // Adds the menu item  Shredmancer > Scenes > Create Guitar Game Scene.
    // The scene only holds the game itself. GuitarGame draws its screen when it starts, so changes to how it
    // looks don't need a new scene.
    public static class GuitarGameSetup
    {
        const string ScenePath = "Assets/Scenes/GuitarGame.unity";

        [MenuItem("Shredmancer/Scenes/Create Guitar Game Scene")]
        static void CreateScene()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Still playing", "Press Play again to stop, then run this menu item.", "OK");
                return;
            }
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                EditorUtility.DisplayDialog("Tab editor first", "Run Shredmancer > Scenes > Create Tab Editor Scene once. It brings in the letters this scene needs.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Replace the guitar game scene?", ScenePath + " already exists. Replacing it loses any changes you made to it.", "Replace", "Cancel")) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.04f, 0.05f);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var metronome = new GameObject("Metronome", typeof(AudioSource)).AddComponent<Metronome>();

            var canvasObject = new GameObject("Guitar Game", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            MusicScreens.FitCanvas(canvasObject.GetComponent<CanvasScaler>());
            var game = new SerializedObject(canvasObject.AddComponent<GuitarGame>());
            game.FindProperty("metronome").objectReferenceValue = metronome;
            game.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (EditorSceneManager.SaveScene(scene, ScenePath)) Debug.Log("[Guitar] Scene saved to " + ScenePath + ". Press Play, then click in the Game view.");
        }
    }
}
