using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shredmancer.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Shredmancer.EditorTools
{
    // Adds the menu item  Shredmancer > Play the Game, and keeps Unity's build list right by itself:
    // every scene in Places that exists is in it, in that order, so the game can go from any scene to any other.
    [InitializeOnLoad]
    public static class WorldSetup
    {
        const string OldComposer = "Assets/Scenes/Composer.unity"; // it's in the tab editor's scene now

        static WorldSetup()
        {
            EditorApplication.delayCall += TidyBuildList;
            EditorBuildSettings.sceneListChanged += TidyBuildList;
            EditorSceneManager.sceneSaved += scene => TidyBuildList();
        }

        static string PathOf(Places.Place place) => $"Assets/Scenes/{place.scene}.unity";

        // Builds the scenes that don't exist yet, then starts at the title.
        [MenuItem("Shredmancer/Play the Game", priority = 0)]
        static void Play()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Already playing", "Press F1 in the Game view for the menu.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            foreach (Places.Place place in Places.All)
            {
                if (File.Exists(PathOf(place))) continue;
                Debug.Log($"[World] Building {place.title}.");
                EditorApplication.ExecuteMenuItem("Shredmancer/Scenes/" + place.builder);
            }
            TidyBuildList();

            string first = PathOf(Places.All[0]);
            if (!File.Exists(first))
            {
                Debug.LogWarning($"[World] {first} couldn't be built. The messages above say why.");
                return;
            }
            EditorSceneManager.OpenScene(first);
            SessionState.SetBool(GameMenu.TitleKey, true);
            EditorApplication.isPlaying = true;
        }

        public static void TidyBuildList()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorBuildSettingsScene[] now = EditorBuildSettings.scenes;
            var wanted = new List<EditorBuildSettingsScene>();
            foreach (Places.Place place in Places.All)
            {
                string path = PathOf(place);
                if (File.Exists(path) && wanted.All(scene => scene.path != path)) wanted.Add(new EditorBuildSettingsScene(path, true));
            }
            // Anything else somebody put there stays, after ours.
            wanted.AddRange(now.Where(scene => scene.path != OldComposer && Places.All.All(place => PathOf(place) != scene.path)));

            // Changing the list calls this again, so only do it when something is different.
            if (now.Length == wanted.Count && now.Zip(wanted, (a, b) => a.path == b.path && a.enabled == b.enabled).All(same => same)) return;
            EditorBuildSettings.scenes = wanted.ToArray();
        }
    }
}
