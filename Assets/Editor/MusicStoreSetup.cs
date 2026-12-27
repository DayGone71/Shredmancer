using System.IO;
using Shredmancer.Characters;
using Shredmancer.Room;
using Shredmancer.Store;
using Shredmancer.Windmill;
using Shredmancer.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Shredmancer.EditorTools
{
    // Adds the menu item  Shredmancer > Scenes > Create Music Store Scene. The store is Jubilation, one building with
    // all its rooms: Jubilation.cs has the plan, MusicStoreProps the shop, MusicStoreRooms the other rooms.
    // The shelves are in ShelfFactory and what's on them in StoreGoods, so other places can use them too.
    public static class MusicStoreSetup
    {
        const string ScenePath = "Assets/Scenes/MusicStore.unity";

        [MenuItem("Shredmancer/Scenes/Create Music Store Scene")]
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
                !EditorUtility.DisplayDialog("Replace the music store scene?",
                    ScenePath + " already exists. Replacing it loses any changes you made to it.",
                    "Replace", "Cancel")) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Jubilation.Build();
            RoomGameplaySetup.BuildPlayer(GameObject.Find("Player Start").transform, RoomGameplaySetup.BuildHud());
            BuildWindmillWall();

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.Log("[Music Store] Scene saved to " + ScenePath + ".");
        }

        // The windmill game in the basement: you, a camera, and the rig that's already there.
        static void BuildWindmillWall()
        {
            var rig = Object.FindFirstObjectByType<AvRig>();
            var wall = Object.FindFirstObjectByType<WindmillWall>();
            Transform place = GameObject.Find("Windmill Place").transform, cameraPlace = GameObject.Find("Windmill Camera").transform;

            WindmillBody fighter = CharacterFactory.ChadLevi(); // stands in for you until you have a body of your own
            fighter.transform.SetPositionAndRotation(place.position, place.rotation);
            fighter.GetComponentInChildren<HairLocks>().Restart();
            SceneMerger.SetLayer(fighter.transform, Jubilation.BasementLayer);

            var view = new GameObject("Windmill View", typeof(Camera), typeof(AudioListener));
            view.transform.SetPositionAndRotation(cameraPlace.position, cameraPlace.rotation);
            var camera = view.GetComponent<Camera>();
            camera.fieldOfView = 55f;
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.015f, 0.025f);

            WindmillHud hud = WindmillSceneSetup.BuildHud();
            hud.name = "Windmill HUD";

            var gameObject = new GameObject("Windmill Wall Game", typeof(AudioSource));
            var metronome = gameObject.AddComponent<Metronome>();
            var game = gameObject.AddComponent<WindmillGame>();
            var slots = new SerializedObject(game); // the game's private Inspector slots
            WindmillSceneSetup.SetArray(slots.FindProperty("bodies"), fighter);
            slots.FindProperty("show").objectReferenceValue = rig;
            slots.FindProperty("hud").objectReferenceValue = hud;
            slots.FindProperty("metronome").objectReferenceValue = metronome;
            slots.ApplyModifiedPropertiesWithoutUndo();

            wall.game = game;
            wall.rig = rig;
            wall.gameHud = hud.gameObject;
            wall.view = view;
            wall.fighter = fighter;

            game.enabled = false;
            hud.gameObject.SetActive(false);
            view.SetActive(false);
            fighter.gameObject.SetActive(false);
        }
    }
}
