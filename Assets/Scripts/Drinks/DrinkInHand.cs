using System;
using Shredmancer.Characters;
using Shredmancer.Room;
using Shredmancer.Talk;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shredmancer.Drinks
{
    // You, drinking. It comes up in your right hand, waits there while they say something, and goes down in a few gulps.
    //   DrinkInHand hand = DrinkInHand.Take(drink);
    //   hand.Sip(then);        // then: what happens once it's empty and your hand is down again
    // What the drink does to you comes with the last gulp, and always exactly once: also when you walk out of the
    // conversation (you drink it on your way), take another one, or leave.
    public class DrinkInHand : MonoBehaviour
    {
        const float Comes = 0.4f, ToMouth = 0.38f, Back = 0.32f, Goes = 0.3f; // seconds
        const int Layer = 31;                 // like the notepad's, but it's far away from that one
        static readonly Vector3 FarAway = new Vector3(0f, -600f, 0f); // so no wall or lamp of the room gets to it
        static readonly Vector3 HeldAt = new Vector3(0.085f, -0.005f, 0.30f), Below = new Vector3(0.20f, -0.42f, 0.30f), Mouth = new Vector3(0.012f, -0.052f, 0.09f);

        // How each one goes down.
        class Way { public int gulps; public float gulp, tilt; }

        static Way WayOf(Vessel vessel) => vessel switch
        {
            Vessel.Bottle => new Way { gulps = 4, gulp = 0.42f, tilt = 98f },
            Vessel.StoutGlass => new Way { gulps = 5, gulp = 0.46f, tilt = 82f },
            Vessel.ShotGlass => new Way { gulps = 1, gulp = 0.45f, tilt = 112f },
            Vessel.Cup => new Way { gulps = 3, gulp = 0.55f, tilt = 66f },
            Vessel.LittleCup => new Way { gulps = 2, gulp = 0.42f, tilt = 78f },
            _ => new Way { gulps = 4, gulp = 0.44f, tilt = 80f },
        };

        public static DrinkInHand Current { get; private set; }

        DrinkRules.Drink drink;
        Way way;
        DrinkModel model;
        Camera view;
        float age, sipAge = -1f; // seconds. Below 0: not drinking yet.
        bool swallowed;
        Action afterwards;

        public static DrinkInHand Take(DrinkRules.Drink drink)
        {
            if (Current != null) Current.Finish(); // down with the last one
            var hand = new GameObject("Drink in hand").AddComponent<DrinkInHand>();
            DontDestroyOnLoad(hand.gameObject);
            hand.drink = drink;
            hand.way = WayOf(drink.vessel);
            hand.Build();
            Current = hand;
            return hand;
        }

        public void Sip(Action then = null)
        {
            afterwards = then;
            if (sipAge < 0f) sipAge = 0f;
        }

        void Build()
        {
            transform.position = FarAway;
            var player = FindFirstObjectByType<RoomPlayer>();
            Camera eyes = player != null ? player.eyes.GetComponent<Camera>() : Camera.main;

            view = new GameObject("Drink Camera").AddComponent<Camera>();
            view.transform.SetParent(transform, false);
            view.clearFlags = CameraClearFlags.Depth; // on top of the picture that's there
            view.cullingMask = 1 << Layer;
            view.fieldOfView = 55f;
            view.nearClipPlane = 0.01f;
            view.farClipPlane = 3f;
            view.depth = (eyes != null ? eyes.depth : 0f) + 2f;
            view.allowHDR = view.allowMSAA = false;

            Lamp(new Vector3(-0.5f, 0.6f, -0.1f), new Color(1f, 0.93f, 0.80f), 1.5f);
            Lamp(new Vector3(0.7f, 0.2f, 0.9f), new Color(0.70f, 0.55f, 0.85f), 1.1f);

            PersonRecipe you = CharacterCreator.Saved();
            model = new DrinkModel(drink.vessel, you != null ? you.skin : new PersonRecipe().skin, transform, Layer);
            Pose(0f, -1f);
            SceneManager.sceneLoaded += Moved;
        }

        void Lamp(Vector3 place, Color colour, float strength)
        {
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.localPosition = place;
            lamp.type = LightType.Point;
            lamp.color = colour;
            lamp.intensity = strength;
            lamp.range = 2.5f;
            lamp.cullingMask = 1 << Layer;
            lamp.renderMode = LightRenderMode.ForcePixel;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (sipAge < 0f && TalkScreen.Current == null) Sip(); // you left with it
            if (sipAge >= 0f && age >= Comes) sipAge += Time.deltaTime;
            Pose(age, sipAge);
            if (sipAge >= EmptyAt) Swallow();
            if (sipAge < EmptyAt + Back + Goes) return;
            Action then = afterwards;
            afterwards = null;
            Finish();
            if (then != null) then();
            else if (Drinking.TooMuch) Blackout.Begin(FindFirstObjectByType<RoomPlayer>());
        }

        float EmptyAt => ToMouth + way.gulps * way.gulp;

        // The foot of the drink, seen from your eyes. The top always meets your mouth.
        void Pose(float age, float sipAge)
        {
            float up = Mathf.SmoothStep(0f, 1f, age / Comes);
            float atMouth = 0f, left = 1f, gulping = 0f;
            if (sipAge >= 0f)
            {
                atMouth = Mathf.SmoothStep(0f, 1f, sipAge / ToMouth) * (1f - Mathf.SmoothStep(0f, 1f, (sipAge - EmptyAt) / Back));
                up *= 1f - Mathf.SmoothStep(0f, 1f, (sipAge - EmptyAt - Back * 0.6f) / Goes);
                float gulps = Mathf.Clamp((sipAge - ToMouth) / way.gulp, 0f, way.gulps);
                left = 1f - gulps / way.gulps;
                if (gulps > 0f && gulps < way.gulps) gulping = Mathf.Sin(gulps * Mathf.PI * 2f);
            }
            // The emptier it is, the further back it goes.
            float tilt = atMouth * (way.tilt * Mathf.Lerp(1f, 0.72f, left) + gulping * 4f);
            Quaternion turn = Quaternion.Euler(-tilt, 0f, 0f) * Quaternion.Euler(6f * (1f - atMouth), 0f, -5f * (1f - atMouth));
            Vector3 held = Vector3.Lerp(Below, HeldAt, up) + Vector3.down * (model.height * 0.5f);
            held.y += Mathf.Sin(age * 1.5f) * 0.0015f;
            Vector3 mouth = Mouth + Vector3.up * (gulping * 0.003f) - turn * (Vector3.up * model.height);
            model.root.localPosition = Vector3.Lerp(held, mouth, atMouth);
            model.root.localRotation = turn;
            model.Fill(left);
        }

        void Swallow()
        {
            if (swallowed) return;
            swallowed = true;
            Drinking.Drink(drink);
            PlayerSave.Current.Save();
        }

        // Another place loaded, so there's nobody left to go on with.
        void Moved(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive) return;
            afterwards = null;
            Finish();
        }

        void Finish()
        {
            Swallow();
            if (Current == this) Current = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= Moved;
            model?.Destroy();
            if (Current == this) Current = null;
        }

        // Unity can keep this between two plays.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Current = null;
    }
}
