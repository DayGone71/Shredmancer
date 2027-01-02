using Shredmancer.Drinks;
using Shredmancer.Characters;
using Shredmancer.Room;
using Shredmancer.Talk;
using Shredmancer.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Outdoors
{
    // The bread in your hands. It comes up by itself when you're near the pond, and stays in your pocket otherwise.
    // Click: tear it in half. Click again: throw that half. The other half goes the same way, so there are three throws.
    public class BreadInHand : MonoBehaviour
    {
        const float NearWater = 5f;                                       // metres from the shore
        const float Comes = 0.35f, Tears = 0.4f, Throws = 0.28f;          // seconds
        const float LeavesAt = 0.45f;                                     // of the throw, when it's out of your hand
        const int Layer = 31;                                             // like the drinks, but somewhere else
        static readonly Vector3 FarAway = new Vector3(40f, -600f, 0f);
        static readonly Vector3 Held = new Vector3(0.045f, -0.085f, 0.36f), Below = new Vector3(0.10f, -0.42f, 0.34f);

        public Ducks ducks;

        RoomPlayer player;
        Camera view;
        Transform right, left, inRight, inLeft, leftHand;
        int shownBread = -1;
        bool shownTorn;

        bool torn, thrown, leftThrows, hadMouse;
        float up, tearing, throwing = -1f; // tearing: 0 to 1. throwing: seconds, below 0 when not

        void Start()
        {
            player = FindFirstObjectByType<RoomPlayer>(FindObjectsInactive.Include);
            transform.position = FarAway;
            Camera eyes = player != null ? player.eyes.GetComponent<Camera>() : Camera.main;
            view = new GameObject("Bread Camera").AddComponent<Camera>();
            view.transform.SetParent(transform, false);
            view.clearFlags = CameraClearFlags.Depth;
            view.cullingMask = 1 << Layer;
            view.fieldOfView = 55f;
            view.nearClipPlane = 0.01f;
            view.farClipPlane = 3f;
            view.depth = (eyes != null ? eyes.depth : 0f) + 2f;
            view.allowHDR = view.allowMSAA = false;
            view.enabled = false;
            Lamp(new Vector3(-0.5f, 0.6f, -0.1f), new Color(1f, 0.93f, 0.80f), 1.5f);
            Lamp(new Vector3(0.7f, 0.2f, 0.9f), new Color(0.70f, 0.55f, 0.85f), 1.1f);

            PersonRecipe you = CharacterCreator.Saved();
            Color skin = you != null ? you.skin : new PersonRecipe().skin;
            right = DuckParts.Group("Right", transform);
            left = DuckParts.Group("Left", transform);
            Hand(right, skin, 1f);
            leftHand = Hand(left, skin, -1f);
            Pose();
        }

        void Lamp(Vector3 place, Color colour, float strength)
        {
            var lamp = DuckParts.Group("Lamp", transform).gameObject.AddComponent<Light>();
            lamp.transform.localPosition = place;
            lamp.type = LightType.Point;
            lamp.color = colour;
            lamp.intensity = strength;
            lamp.range = 2.5f;
            lamp.cullingMask = 1 << Layer;
            lamp.renderMode = LightRenderMode.ForcePixel;
        }

        // Around the lower corner of the slice: thumb in front, fingers behind it. side: 1 = right, -1 = left.
        static Transform Hand(Transform parent, Color skin, float side)
        {
            Transform hand = DuckParts.Group("Hand", parent);
            Vector3 P(float x, float y, float z) => new Vector3(x * side, y, z);
            void Limb(string name, Vector3 from, Vector3 to, float thick, Color colour) => DuckParts.Limb(name, hand, from, to, thick, colour, 0.25f, Layer);
            Color nail = Color.Lerp(skin, new Color(1f, 0.86f, 0.80f), 0.45f);

            Limb("Thumb", P(0.062f, -0.060f, -0.018f), P(0.034f, -0.036f, -0.024f), 0.0105f, skin);
            Limb("Thumb nail", P(0.036f, -0.037f, -0.0315f), P(0.029f, -0.031f, -0.0315f), 0.0052f, nail);
            for (int i = 0; i < 4; i++)
            {
                float y = -0.012f - i * 0.019f;
                Limb("Finger", P(0.066f, y - 0.012f, 0.016f), P(i == 3 ? 0.030f : 0.018f, y, 0.022f), 0.0092f, skin);
                Limb("Knuckle", P(0.066f, y - 0.012f, 0.016f), P(0.072f, y - 0.018f, 0f), 0.0102f, skin);
            }
            Limb("Palm", P(0.074f, -0.040f, -0.004f), P(0.074f, -0.078f, -0.004f), 0.019f, skin);
            Limb("Heel", P(0.066f, -0.068f, -0.010f), P(0.084f, -0.100f, -0.012f), 0.020f, skin);
            Limb("Arm", P(0.084f, -0.100f, -0.012f), P(0.200f, -0.400f, -0.100f), 0.0235f, skin);
            Limb("Wristband", P(0.101f, -0.144f, -0.025f), P(0.110f, -0.166f, -0.032f), 0.0275f, new Color(0.07f, 0.065f, 0.08f));
            return hand;
        }

        void Update()
        {
            if (player == null) return;
            // Nothing else has your hands or your mouse. The click that grabs the mouse isn't a throw.
            bool mouse = Cursor.lockState == CursorLockMode.Locked, clicked = mouse && hadMouse && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            hadMouse = mouse;
            bool free = player.isActiveAndEnabled && !player.hud.Panel.IsOpen && TalkScreen.Current == null && !Notepad.IsOut && DrinkInHand.Current == null;
            Vector3 eyes = player.eyes.position;
            bool wanted = free && (throwing >= 0f || PlayerSave.Current.bread > 0 && ParkMap.FromShore(eyes.x, eyes.z) < NearWater);

            up = Mathf.MoveTowards(up, wanted ? 1f : 0f, Time.deltaTime / Comes);
            if (torn) tearing = Mathf.MoveTowards(tearing, 1f, Time.deltaTime / Tears);
            if (clicked && up >= 1f && throwing < 0f && PlayerSave.Current.bread > 0) Click();
            if (throwing >= 0f) Throwing();
            Pose();
        }

        void Click()
        {
            bool last = PlayerSave.Current.bread == 1;
            if (!last && !torn)
            {
                torn = true;
                tearing = 0f;
            }
            else if (last || tearing >= 1f)
            {
                if (!ducks.Reaches(From, player.eyes.forward))
                {
                    player.hud.Say("Aim at the water."); // CLAUDE WROTE THIS: a placeholder
                    return;
                }
                throwing = 0f;
                thrown = false;
                leftThrows = !last;
            }
        }

        Vector3 From => player.eyes.position + player.eyes.rotation * new Vector3(PlayerSave.Current.bread == 1 ? 0.2f : -0.2f, -0.1f, 0.4f);

        void Throwing()
        {
            throwing += Time.deltaTime;
            if (!thrown && throwing >= Throws * LeavesAt)
            {
                thrown = true;
                ducks.Throw(Next, From, player.eyes.forward);
                PlayerSave.Current.bread--;
                PlayerSave.Current.Save();
            }
            if (throwing < Throws) return;
            throwing = -1f;
            torn = false;
            tearing = 0f;
        }

        // The piece that flies next.
        static DuckParts.Slice Next => PlayerSave.Current.bread >= 3 ? DuckParts.Slice.LeftHalf : PlayerSave.Current.bread == 2 ? DuckParts.Slice.TopQuarter : DuckParts.Slice.LastQuarter;

        // ---------- What you see ----------

        void Pose()
        {
            view.enabled = up > 0f;
            if (up <= 0f)
            {
                if (PlayerSave.Current.bread <= 0 || throwing < 0f) torn = false;
                return;
            }
            Fill();
            float rise = Mathf.SmoothStep(0f, 1f, up), sway = Mathf.Sin(Time.time * 1.5f) * 0.0015f;
            Vector3 middle = Vector3.Lerp(Below, Held, rise) + Vector3.up * sway;
            float grab = Mathf.SmoothStep(0f, 1f, tearing / 0.45f), pull = Mathf.SmoothStep(0f, 1f, (tearing - 0.45f) / 0.55f);
            float swing = throwing < 0f ? 0f : Mathf.Sin(Mathf.Clamp01(throwing / Throws) * Mathf.PI);
            float rightSwing = leftThrows ? 0f : swing, leftSwing = leftThrows ? swing : 0f;

            right.localPosition = middle + new Vector3(0.030f * pull, -0.004f * pull, 0f) + new Vector3(-0.02f, 0.07f, 0.16f) * rightSwing;
            right.localRotation = Quaternion.Euler(50f * rightSwing, 0f, -7f * pull);
            // The other hand comes up, takes hold of its half and pulls.
            left.gameObject.SetActive(torn || throwing >= 0f && leftThrows);
            left.localPosition = middle + Vector3.Lerp(new Vector3(-0.12f, -0.34f, 0f), Vector3.zero, grab) + new Vector3(-0.075f * pull, 0.006f * pull, 0f) + new Vector3(0.02f, 0.07f, 0.16f) * leftSwing;
            left.localRotation = Quaternion.Euler(50f * leftSwing, 0f, 16f * pull);
            // Until it's torn off, that half is still part of what the right hand has.
            if (inLeft != null)
            {
                inLeft.gameObject.SetActive(!(throwing >= 0f && thrown));
                Transform with = pull > 0f ? left : right;
                if (inLeft.parent != with) inLeft.SetParent(with, false);
            }
        }

        // The pieces that belong to how much is left.
        void Fill()
        {
            if (throwing >= 0f && thrown)
            {
                if (!leftThrows && inRight != null) inRight.gameObject.SetActive(false);
                return;
            }
            int bread = PlayerSave.Current.bread;
            if (bread == shownBread && torn == shownTorn) return;
            shownBread = bread;
            shownTorn = torn;
            if (inRight != null) Destroy(inRight.gameObject);
            if (inLeft != null) Destroy(inLeft.gameObject);
            inRight = inLeft = null;
            if (bread <= 0) return;
            DuckParts.Slice kept = bread >= 3 ? (torn ? DuckParts.Slice.RightHalf : DuckParts.Slice.Whole)
                : bread == 2 && !torn ? DuckParts.Slice.RightHalf : DuckParts.Slice.LastQuarter;
            inRight = DuckParts.Bread(kept, right, Layer);
            if (!torn) return;
            inLeft = DuckParts.Bread(Next, right, Layer);
            // The left hand holds its half at the lower left corner, and the quarter at the upper one.
            leftHand.localPosition = bread >= 3 ? Vector3.zero : new Vector3(0.045f, 0.055f, 0f);
        }
    }
}
