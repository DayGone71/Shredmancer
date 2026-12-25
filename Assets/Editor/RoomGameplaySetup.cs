using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shredmancer.Characters;
using Shredmancer.Room;
using Shredmancer.Windmill;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shredmancer.EditorTools
{
    // Makes a room playable: the player, the HUD, Vargoth, and the things you press E on.
    // The room's own builder calls this. It finds the places by these object names.
    public static class RoomGameplaySetup
    {
        const string PlayerStart = "Player Start", GuitarPlace = "Guitar Spot", VargothPlace = "Vargoth Spot",
                     DuelPlace = "Duel Spot", CameraPlace = "Duel Camera";
        const float EyeHeight = 1.68f;

        // Call this just before saving the scene. Returns false, and says why, if a place is missing.
        public static bool AddTo(Scene scene)
        {
            string[] missing = new[] { PlayerStart, GuitarPlace, VargothPlace, DuelPlace, CameraPlace }
                .Where(name => Find(scene, name) == null).ToArray();
            if (missing.Length > 0)
            {
                Debug.LogError("[Room] The room needs empty objects with these names: " + string.Join(", ", missing));
                return false;
            }
            Transform guitar = Find(scene, GuitarPlace);

            foreach (Camera camera in All<Camera>(scene)) Object.DestroyImmediate(camera.gameObject);

            RoomHud hud = BuildHud();
            RoomPlayer player = BuildPlayer(Find(scene, PlayerStart), hud);

            var guitarSpot = guitar.gameObject.AddComponent<GuitarSpot>();
            guitarSpot.prompt = "write a riff";
            guitarSpot.boxCentre = new Vector3(0f, 0.75f, 0f);
            guitarSpot.boxSize = new Vector3(0.9f, 1.5f, 0.9f);

            VargothSpot vargoth = BuildVargoth(Find(scene, VargothPlace));
            BuildDuel(scene, player, vargoth);
            return true;
        }

        // Puts the room and the tab editor in the build list, so the game can go from one to another.
        // The room's builder calls this after saving the scene.
        [MenuItem("Shredmancer/Connect Room Scenes")]
        public static void ConnectScenes()
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            foreach (string name in new[] { RoomVisit.RoomScene, RoomVisit.TabEditorScene })
            {
                string path = $"Assets/Scenes/{name}.unity";
                scenes.RemoveAll(scene => scene.path == path);
                if (File.Exists(path)) scenes.Add(new EditorBuildSettingsScene(path, true));
                else Debug.LogWarning($"[Room] {path} doesn't exist yet. Make it from the Shredmancer menu, then run Shredmancer > Connect Room Scenes.");
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static IEnumerable<T> All<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        static Transform Find(Scene scene, string name) => All<Transform>(scene).FirstOrDefault(item => item.name == name);

        public static RoomPlayer BuildPlayer(Transform start, RoomHud hud)
        {
            var player = new GameObject("Player", typeof(CharacterController), typeof(RoomPlayer));
            player.transform.SetPositionAndRotation(start.position + Vector3.up * 0.05f, Quaternion.Euler(0f, start.eulerAngles.y, 0f));

            var body = player.GetComponent<CharacterController>();
            body.height = 1.75f;
            body.radius = 0.25f;
            body.center = new Vector3(0f, 0.9f, 0f);
            body.stepOffset = 0.2f;

            var eyes = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            eyes.transform.SetParent(player.transform, false);
            eyes.transform.localPosition = new Vector3(0f, EyeHeight, 0f);
            var camera = eyes.GetComponent<Camera>();
            camera.fieldOfView = 65f;
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.015f, 0.025f);

            var controls = player.GetComponent<RoomPlayer>();
            controls.eyes = eyes.transform;
            controls.hud = hud;
            return controls;
        }

        static VargothSpot BuildVargoth(Transform place)
        {
            WindmillBody body = CharacterFactory.Vargoth();
            body.transform.SetPositionAndRotation(place.position, place.rotation);
            body.GetComponentInChildren<HairLocks>().Restart(); // the hair was made at the old position

            var solid = body.gameObject.AddComponent<CapsuleCollider>(); // so you can't walk through them
            solid.height = 1.8f;
            solid.radius = 0.3f;
            solid.center = new Vector3(0f, 0.9f, 0f);

            var spot = body.gameObject.AddComponent<VargothSpot>();
            spot.body = body;
            spot.prompt = "duel " + body.name;
            spot.boxCentre = new Vector3(0f, 0.95f, 0f);
            spot.boxSize = new Vector3(1f, 1.9f, 1f);
            return spot;
        }

        // The windmill game, waiting in the room until you challenge Vargoth.
        static void BuildDuel(Scene scene, RoomPlayer player, VargothSpot vargoth)
        {
            Transform spot = Find(scene, DuelPlace), cameraPlace = Find(scene, CameraPlace);

            WindmillBody fighter = CharacterFactory.ChadLevi(); // stands in for you until you have a body of your own
            fighter.transform.SetPositionAndRotation(spot.position, spot.rotation);
            fighter.GetComponentInChildren<HairLocks>().Restart();

            var cameraObject = new GameObject("Duel View", typeof(Camera), typeof(AudioListener));
            cameraObject.transform.SetPositionAndRotation(cameraPlace.position, cameraPlace.rotation);
            var camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = 55f;
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.015f, 0.025f);

            WindmillHud hud = WindmillSceneSetup.BuildHud();
            hud.name = "Duel HUD";

            var duelObject = new GameObject("Room Duel", typeof(AudioSource));
            var metronome = duelObject.AddComponent<Metronome>();
            var show = duelObject.AddComponent<RoomShow>();
            show.sides = new[]
            {
                new RoomShow.Side { smoke = Smoke(scene, "Window Smoke", 55f), light = FindPart<Light>(scene, "Window Light"), screen = FindPart<Renderer>(scene, "Neon Sign") },
                new RoomShow.Side { smoke = Smoke(scene, "Pizza Steam", 0f), light = FindPart<Light>(scene, "TV Light"), screen = FindPart<Renderer>(scene, "TV Screen") },
            };
            show.roomLights = All<Light>(scene).Where(light => show.sides.All(side => side.light != light)).ToArray();

            show.pigeonHead = Find(scene, "Pigeon Head");

            var game = duelObject.AddComponent<WindmillGame>();
            var slots = new SerializedObject(game); // the game's private Inspector slots
            WindmillSceneSetup.SetArray(slots.FindProperty("bodies"), vargoth.body, fighter);
            slots.FindProperty("show").objectReferenceValue = show;
            slots.FindProperty("hud").objectReferenceValue = hud;
            slots.FindProperty("metronome").objectReferenceValue = metronome;
            slots.ApplyModifiedPropertiesWithoutUndo();

            var duel = duelObject.AddComponent<RoomDuel>();
            duel.game = game;
            duel.show = show;
            duel.player = player;
            duel.vargoth = vargoth;
            duel.duelHud = hud.gameObject;
            duel.duelCamera = cameraObject;
            duel.fighter = fighter;
            vargoth.duel = duel;
            duel.paused = show.sides.Where(side => side.light != null)
                .SelectMany(side => side.light.GetComponents<MonoBehaviour>()).ToArray();

            game.enabled = false;
            hud.gameObject.SetActive(false);
            cameraObject.SetActive(false);
            fighter.gameObject.SetActive(false);
        }

        // Blows up out of the marker, or leaning along its +Z by this many degrees.
        static ParticleSystem Smoke(Scene scene, string name, float leanDegrees)
        {
            Transform place = Find(scene, name);
            if (place == null)
            {
                Debug.LogWarning($"[Room] There's no \"{name}\" in the room, so that effect is left out of duels.");
                return null;
            }
            ParticleSystem smoke = WindmillSceneSetup.BuildSmoke(place, Vector3.zero, CharacterFactory.Glow("Smoke", "Assets/Stage/SmokePuff.png", false));
            smoke.transform.localRotation = Quaternion.Euler(leanDegrees - 90f, 0f, 0f);
            ParticleSystem.MainModule main = smoke.main;
            main.startSpeed = 2.2f; // gentler than the stage's smoke machines
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1f);
            return smoke;
        }

        static T FindPart<T>(Scene scene, string name) where T : Component
        {
            Transform place = Find(scene, name);
            T part = place == null ? null : place.GetComponentInChildren<T>(true);
            if (part == null) Debug.LogWarning($"[Room] There's no \"{name}\" with a {typeof(T).Name} in the room, so that effect is left out of duels.");
            return part;
        }

        public static RoomHud BuildHud()
        {
            var canvas = new GameObject("Room HUD", typeof(Canvas), typeof(CanvasScaler));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var middle = new Vector2(0.5f, 0.5f);
            var dot = Rect("Crosshair", canvas.transform, middle, Vector2.zero, new Vector2(5f, 5f)).gameObject.AddComponent<Image>();
            dot.color = new Color(1f, 1f, 1f, 0.6f);
            dot.raycastTarget = false;

            var hud = canvas.AddComponent<RoomHud>();
            hud.prompt = Text("Prompt", canvas.transform, middle, new Vector2(0f, -70f), new Vector2(900f, 50f), 32f, TextAlignmentOptions.Center);
            hud.speech = Text("Speech", canvas.transform, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1200f, 140f), 36f, TextAlignmentOptions.Center);
            hud.speech.color = new Color(0.86f, 0.83f, 0.76f);
            hud.wallet = Text("Wallet", canvas.transform, new Vector2(1f, 1f), new Vector2(-190f, -80f), new Vector2(300f, 110f), 44f, TextAlignmentOptions.TopRight);
            hud.wallet.color = new Color(1f, 0.76f, 0.25f);
            return hud;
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
