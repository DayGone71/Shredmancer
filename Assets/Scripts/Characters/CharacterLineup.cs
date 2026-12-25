using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Characters
{
    // A place to look at the whole cast. A and D walk along the row, W and S move closer and back,
    // Q and E turn the character around, holding Space makes everyone windmill, 1 to 8 try on the mouths, and F the eyes.
    public class CharacterLineup : MonoBehaviour
    {
        public WindmillBody[] cast;
        public Camera view;
        public int chosen = -1;               // -1 = the whole row
        public float whirlsPerSecond = 1.6f;

        float turn, whirl, spin;
        float distance = 3.2f;
        float[] facing;
        Eyes[] born;
        EyeFamily[] bornWith;
        int eyes; // 0 = their own

        void Start()
        {
            facing = new float[cast.Length];
            for (int i = 0; i < cast.Length; i++) facing[i] = cast[i].transform.eulerAngles.y;
            born = new Eyes[cast.Length];
            bornWith = new EyeFamily[cast.Length];
            for (int i = 0; i < cast.Length; i++)
            {
                born[i] = cast[i].GetComponentInChildren<Eyes>();
                if (born[i] != null) bornWith[i] = born[i].look.family;
            }
            MoveCamera(1f);
        }

        void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null) return;

            // The row is seen from the front, so the next one to the right on screen is the next in the list.
            if (keys.dKey.wasPressedThisFrame) Choose(chosen + 1);
            if (keys.aKey.wasPressedThisFrame) Choose(chosen - 1);
            float closer = (keys.wKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed ? 1f : 0f);
            distance = Mathf.Clamp(distance - closer * 2.5f * Time.deltaTime, 1f, 5f);
            if (chosen >= 0)
            {
                spin += ((keys.qKey.isPressed ? 1f : 0f) - (keys.eKey.isPressed ? 1f : 0f)) * 120f * Time.deltaTime;
                cast[chosen].transform.rotation = Quaternion.Euler(0f, facing[chosen] + spin, 0f);
            }

            for (int i = 0; i < 8; i++)
                if (keys[Key.Digit1 + i].wasPressedThisFrame) ShowMouth((MouthShape)i);

            if (keys.fKey.wasPressedThisFrame) NextEyes();

            whirl = Mathf.MoveTowards(whirl, keys.spaceKey.isPressed ? 1f : 0f, Time.deltaTime * 2f);
            if (whirl > 0f) turn = Mathf.Repeat(turn + whirlsPerSecond * Time.deltaTime, 1f);
            foreach (WindmillBody body in cast) body.Pose(turn, whirl, whirl);
            MoveCamera(1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        // On the chosen character, or on everyone when the whole row is in view.
        void ShowMouth(MouthShape shape)
        {
            for (int i = 0; i < cast.Length; i++)
            {
                if (chosen >= 0 && i != chosen) continue;
                var mouth = cast[i].GetComponentInChildren<Mouth>();
                if (mouth != null) mouth.Show(shape);
            }
        }

        // Goes through every bloodline, and then back to the eyes they were born with.
        void NextEyes()
        {
            int families = System.Enum.GetValues(typeof(EyeFamily)).Length;
            eyes = (eyes + 1) % (families + 1);
            for (int i = 0; i < cast.Length; i++)
            {
                if (born[i] == null || chosen >= 0 && i != chosen) continue;
                born[i].Turn(eyes == 0 ? bornWith[i] : (EyeFamily)(eyes - 1));
            }
        }

        void Choose(int next)
        {
            if (chosen >= 0) cast[chosen].transform.rotation = Quaternion.Euler(0f, facing[chosen], 0f);
            spin = 0f;
            chosen = Mathf.Clamp(next, -1, cast.Length - 1);
        }

        void MoveCamera(float share)
        {
            // Face height when close, the middle of the body from further away.
            Vector3 aim = new Vector3(0f, 1.05f, 0f);
            float back = 7.4f;
            if (chosen >= 0)
            {
                WindmillBody body = cast[chosen];
                float face = body.transform.TransformPoint(new Vector3(0f, 1.85f + body.rise, 0f)).y;
                aim = body.transform.position;
                aim.y = Mathf.Lerp(face, face * 0.55f, Mathf.InverseLerp(1f, 3.2f, distance));
                back = distance + 0.8f;
            }
            view.transform.position = Vector3.Lerp(view.transform.position, aim + new Vector3(0f, 0.1f, back), share);
            view.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }
    }
}
