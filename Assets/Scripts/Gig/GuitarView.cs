using System.Linq;
using Shredmancer.Characters;
using Shredmancer.Gear;
using Shredmancer.Windmill;
using UnityEngine;

namespace Shredmancer.Gig
{
    // You with a guitar in your hands, standing still, seen from your own eyes. You don't steer: whoever uses this says
    // what to look at. While you're losing the song, you look at your hands until you've got it back.
    // For the bridge in the park (Outdoors/Busking) and band practice (BandPractice). On stage it's StageEyes.
    public class GuitarView : MonoBehaviour
    {
        // Degrees, metres and seconds.
        const float EyesAboveNeck = 0.24f, EyesForward = 0.10f, LookBelow = 7f, TurnSmooth = 0.7f;
        const float LookDownAt = 0.4f, LookUpAt = 0.55f, DownYaw = -34f, DownPitch = 79f, OverGuitar = 0.30f, TowardsNeck = 0.14f;

        Transform spot;
        WindmillBody you;
        float eyeHeight, yaw, pitch, yawSpeed, pitchSpeed, leaning, leanSpeed, wantedYaw, wantedPitch;
        bool down;

        public Guitarist Yours { get; private set; } // null when there's nothing to make you from

        // How the playing goes, from 0 to 1, or null when you don't have to watch your hands.
        public float? Going { get; set; }

        public static GuitarView Create(Transform parent, Camera like)
        {
            var view = new GameObject("Your Eyes", typeof(Camera)).AddComponent<GuitarView>();
            view.transform.SetParent(parent, false);
            var camera = view.GetComponent<Camera>();
            camera.CopyFrom(like);
            camera.fieldOfView = 68f;
            view.tag = "MainCamera";
            view.gameObject.SetActive(false);
            return view;
        }

        public void Open(Transform place, GuitarModel guitar, Material strap, Material pick)
        {
            spot = place;
            you = PlayerFighter.Build(spot, 0); // the character you made, or null
            if (you == null && PersonBuilder.Ready)
            {
                you = PersonBuilder.Build(PersonRecipe.Random(1));
                you.transform.SetPositionAndRotation(spot.position, spot.rotation);
            }
            eyeHeight = 1.62f;
            if (you != null)
            {
                eyeHeight = you.hips.position.y + (you.neck.position - you.hips.position).magnitude + EyesAboveNeck * you.transform.lossyScale.y - spot.position.y;
                Yours = GuitaristBuilder.Build(you, strap, pick);
                Yours.Hold(guitar);
                // You can't see your own head, so it's as good as gone. The rest of you is still there when you look down.
                you.neck.localScale = Vector3.one * 0.0001f;
                foreach (Component hair in you.GetComponentsInChildren<HairStrands>().Cast<Component>().Concat(you.GetComponentsInChildren<HairLocks>()).Concat(you.GetComponentsInChildren<HairTail>()))
                    if (hair.TryGetComponent(out Renderer picture)) picture.enabled = false;
            }
            yaw = yawSpeed = pitchSpeed = leaning = leanSpeed = wantedYaw = 0f;
            pitch = wantedPitch = 4f;
            down = false;
            Going = null;
            gameObject.SetActive(true);
        }

        // The guitar goes back to where it was.
        public void Close(Transform rest, Transform shelf)
        {
            gameObject.SetActive(false);
            if (Yours != null) Yours.LetGo(rest, shelf);
            if (you != null) Destroy(you.gameObject);
            you = null;
            Yours = null;
        }

        // most: how far to the side you'd turn your head for it. highest: and up.
        public void LookAt(Vector3 point, float most, float highest)
        {
            Vector3 way = spot.InverseTransformDirection(point - Eyes);
            wantedYaw = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -most, most);
            wantedPitch = Mathf.Clamp(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -highest, 14f) + LookBelow; // the tab covers the bottom of the screen
        }

        Vector3 Eyes => spot.position + Vector3.up * eyeHeight;

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            down = Yours != null && Going is float going && going < (down ? LookUpAt : LookDownAt);
            leaning = Mathf.SmoothDamp(leaning, down ? 1f : 0f, ref leanSpeed, 0.5f, 10f, dt);
            yaw = Mathf.SmoothDamp(yaw, down ? DownYaw : wantedYaw, ref yawSpeed, TurnSmooth, 160f, dt);
            pitch = Mathf.SmoothDamp(pitch, down ? DownPitch : wantedPitch, ref pitchSpeed, TurnSmooth, 90f, dt);
            Vector3 eyes = Eyes + spot.rotation * (Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * EyesForward + new Vector3(-TowardsNeck, 0f, OverGuitar) * leaning);
            transform.SetPositionAndRotation(eyes, spot.rotation * Quaternion.Euler(Mathf.Min(pitch, 80f), yaw, 0f));
        }
    }
}
