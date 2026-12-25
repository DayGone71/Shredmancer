using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Shredmancer.World;

namespace Shredmancer.Characters
{
    // The character creator, one step at a time: body, face, hair, clothes. The right mouse button looks around
    // and never does anything else, scroll to zoom, hold Space to windmill.
    // The random button is the same one that fills the club, and "Show a crowd" lines up twelve of its people.
    public class CharacterCreator : MonoBehaviour, IBeforeLeaving
    {
        public Camera view;
        public CreatorPanel panel;
        public float whirlsPerSecond = 1.6f;

        const int CrowdSize = 12;
        const float Lowest = -4f, Highest = 72f; // degrees the camera looks down

        PersonRecipe recipe;
        WindmillBody body;
        HairChair chair;
        float facing, distance = 3.6f, wanted = 3.6f, turn, whirl, lookDown = 4.5f;
        bool changed, dragging;
        readonly List<WindmillBody> crowd = new List<WindmillBody>();

        static string SavePath => Path.Combine(Application.persistentDataPath, "my-character.json");

        void Start()
        {
            if (!PersonBuilder.Ready)
            {
                Debug.LogError("[Creator] The parts are missing. Use the menu item Shredmancer > Refresh Person Parts, then press Play again.");
                enabled = false;
                return;
            }
            chair = gameObject.AddComponent<HairChair>();
            chair.Open(view, panel.transform);
            panel.Build(PersonParts.Loaded, chair,
                ("Random person", RollAll), ("Random this step", RollTab), ("New name", RollName), ("Show a crowd", ToggleCrowd), ("Save as me", Save), ("Load me", Load));
            panel.Changed += () => changed = true;
            panel.HairChanged += () => chair.Regrow();
            panel.Opened += step => wanted = step == CreatorControls.FaceStep ? 1.25f : step == CreatorControls.HairStep ? 1.55f : 3.6f;
            panel.Finished += Save;
            if (!TakeBack() && !TryLoad()) RollAll();
        }

        static PersonDice Dice() => new PersonDice(Environment.TickCount ^ UnityEngine.Random.Range(0, int.MaxValue));

        void Become(PersonRecipe person)
        {
            recipe = person;
            chair.Forget();
            panel.Show(recipe);
            changed = true;
        }

        void RollAll() => Become(Dice().Roll());

        void RollName()
        {
            recipe.name = Dice().RollName();
            Become(recipe);
        }

        void RollTab()
        {
            PersonDice dice = Dice();
            switch (panel.Step)
            {
                case 0: dice.RollBody(recipe); break;
                case 1: dice.RollFace(recipe); break;
                case 2: dice.RollHair(recipe); break;
                default: dice.RollClothes(recipe); break;
            }
            Become(recipe);
        }

        // ---------- Saving ----------

        void Save()
        {
            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(recipe, true));
                File.Delete(UnfinishedPath); // or an older one would come back next time
                Debug.Log("[Creator] Saved " + recipe.name + " to " + SavePath);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[Creator] Couldn't save: " + e.Message);
            }
        }

        // Leaving through the menu doesn't touch "Save as me", but whoever was in the chair is still there next time.
        static string UnfinishedPath => Path.Combine(Application.persistentDataPath, "unfinished-character.json");

        public void BeforeLeaving(Action leave)
        {
            try
            {
                if (recipe != null) File.WriteAllText(UnfinishedPath, JsonUtility.ToJson(recipe, true));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[Creator] Couldn't keep the unfinished character: " + e.Message);
            }
            leave();
        }

        bool TakeBack()
        {
            PersonRecipe unfinished = Read(UnfinishedPath);
            if (unfinished == null) return false;
            Become(unfinished);
            return true;
        }

        void Load() => TryLoad();

        bool TryLoad()
        {
            PersonRecipe saved = Saved();
            if (saved == null) return false;
            Become(saved);
            return true;
        }

        // The character you saved as yourself, or null. Other scenes can use this too.
        public static PersonRecipe Saved() => Read(SavePath);

        static PersonRecipe Read(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                string text = File.ReadAllText(path);
                PersonRecipe saved = JsonUtility.FromJson<PersonRecipe>(text);
                if (saved == null) return null;
                if (text.Contains("\"lengths\"") && (saved.hair.Fits || saved.hair.Modernise())) return saved;
                // Saved when hair still had no lengths of its own. Long hair can become anything.
                saved.hair = new HairStyle { roots = saved.hair.roots, tips = saved.hair.tips };
                saved.hair.Set(null, 0.45f);
                return saved;
            }
            catch (Exception e) when (e is ArgumentException || e is IOException)
            {
                Debug.LogWarning("[Creator] Couldn't read " + path + ": " + e.Message);
            }
            return null;
        }

        // ---------- The crowd ----------

        void ToggleCrowd()
        {
            if (crowd.Count > 0)
            {
                foreach (WindmillBody someone in crowd) Destroy(someone.gameObject);
                crowd.Clear();
                return;
            }
            for (int i = 0; i < CrowdSize; i++)
            {
                WindmillBody someone = PersonBuilder.Build(Dice().Roll(), true);
                someone.transform.position = new Vector3((i % 6 - 2.5f) * 1.25f, 0f, -1.9f - i / 6 * 1.4f);
                crowd.Add(someone);
            }
        }

        // ---------- Every frame ----------

        void Update()
        {
            if (changed)
            {
                changed = false;
                if (body != null) Destroy(body.gameObject);
                body = PersonBuilder.Build(recipe);
                body.transform.rotation = Quaternion.Euler(0f, facing, 0f);
                var hair = body.GetComponent<Hairdo>();
                hair.Strands.Turn(body.transform.rotation);
                chair.Sit(hair, recipe.hair);
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                bool overPanel = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                bool cutting = panel.Step == CreatorControls.HairStep && chair.tool != HairChair.Tool.None;
                chair.Work(mouse, cutting, overPanel);
                if (mouse.rightButton.wasPressedThisFrame) dragging = !overPanel;
                if (!mouse.rightButton.isPressed) dragging = false;
                if (dragging)
                {
                    Vector2 moved = mouse.delta.ReadValue();
                    facing -= moved.x * 0.4f;
                    lookDown = Mathf.Clamp(lookDown - moved.y * 0.3f, Lowest, Highest);
                }
                if (!overPanel) wanted = Mathf.Clamp(wanted - Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f) * 0.35f, 1.1f, 5.5f);
            }
            distance = Mathf.Lerp(distance, wanted, 1f - Mathf.Exp(-7f * Time.deltaTime));
            Keyboard keys = Keyboard.current;
            bool windmill = keys != null && keys.spaceKey.isPressed;
            if (keys != null) facing += ((keys.qKey.isPressed ? 1f : 0f) - (keys.eKey.isPressed ? 1f : 0f)) * 120f * Time.deltaTime;

            whirl = Mathf.MoveTowards(whirl, windmill ? 1f : 0f, Time.deltaTime * 2f);
            if (whirl > 0f) turn = Mathf.Repeat(turn + whirlsPerSecond * Time.deltaTime, 1f);
            body.transform.rotation = Quaternion.Euler(0f, facing, 0f);
            body.Pose(turn, whirl, whirl);
            foreach (WindmillBody someone in crowd) someone.Pose(turn, whirl, whirl);

            PlaceCamera();
        }

        // Looks at the face from close by, and at the whole body from further away. The panel covers
        // the left third of the screen, so the person stands a little to the right.
        void PlaceCamera()
        {
            float tall = body.GetComponent<Person>().height;
            float aim = Mathf.Lerp(tall * 0.86f, tall * 0.55f, Mathf.InverseLerp(1.1f, 3.4f, distance));
            float across = distance * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * view.aspect * 0.34f;
            // It goes around the point it looks at. It looks along -Z, so its own right is -X.
            Quaternion look = Quaternion.Euler(lookDown, 180f, 0f);
            view.transform.SetPositionAndRotation(new Vector3(0f, aim, 0f) - look * new Vector3(across, 0f, distance + 0.9f), look);
        }
    }
}
