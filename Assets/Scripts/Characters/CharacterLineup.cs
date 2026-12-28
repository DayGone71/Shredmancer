using System.Collections.Generic;
using System.Text;
using Shredmancer.Drinks;
using Shredmancer.Hustle;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Characters
{
    // A place to look at the whole cast. A and D walk along the row, W and S move closer and back,
    // Q and E turn the character around, holding Space makes everyone windmill, 1 to 8 try on the mouths, and F the eyes.
    // The handmade ones are in the scene, placed by CharacterLineupSetup. Everybody with a name who is made while the game
    // runs joins them by themselves: the buyers in HustleRules and whoever is behind a counter in DrinkRules.
    public class CharacterLineup : MonoBehaviour
    {
        public const float Apart = 1.15f; // metres
        static readonly string[] Faces = { "Resting", "Closed", "Talk", "Ooh", "Ah", "Laugh", "Scream", "Hiss" };

        public WindmillBody[] cast;
        public string[] about;                // who they are, in the same order
        public TMP_Text label;                // name, what they do, and their faces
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
            Invite();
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
            Describe();
        }

        void Invite()
        {
            var everyone = new List<WindmillBody>(cast);
            var roles = new List<string>(about ?? new string[0]);
            while (roles.Count < everyone.Count) roles.Add("");
            if (PersonBuilder.Ready)
            {
                foreach (HustleRules.Customer customer in HustleRules.Customers)
                    if (customer.look != null) Add(customer.look(), "Semi-special, buys Js");
                foreach (DrinkRules.Counter counter in DrinkRules.Counters)
                    if (counter.look != null) Add(counter.look(), "Stand-in at the bar, no name yet");
            }
            else Debug.LogWarning("[Lineup] Only the handmade cast is here. For the others, run Shredmancer > Refresh Person Parts.");
            cast = everyone.ToArray();
            about = roles.ToArray();
            for (int i = 0; i < cast.Length; i++) cast[i].transform.position = Place(i, cast.Length);
            foreach (WindmillBody body in cast) // hair remembers where it grew
            {
                foreach (HairLocks hair in body.GetComponentsInChildren<HairLocks>()) hair.Restart();
                foreach (HairTail tail in body.GetComponentsInChildren<HairTail>()) tail.Restart();
                foreach (HairStrands hair in body.GetComponentsInChildren<HairStrands>()) hair.Restart();
            }

            void Add(PersonRecipe recipe, string role)
            {
                everyone.Add(PersonBuilder.Build(recipe));
                roles.Add(role);
            }
        }

        // From left to right on screen. The camera looks along -Z, so that is from +X to -X.
        public static Vector3 Place(int i, int of) => new Vector3(((of - 1) * 0.5f - i) * Apart, 0f, 0f);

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
            Describe();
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
            Describe();
        }

        void Choose(int next)
        {
            if (chosen >= 0) cast[chosen].transform.rotation = Quaternion.Euler(0f, facing[chosen], 0f);
            spin = 0f;
            chosen = Mathf.Clamp(next, -1, cast.Length - 1);
            Describe();
        }

        void Describe()
        {
            if (label == null) return;
            if (chosen < 0)
            {
                label.text = $"<size=140%>The cast</size>\n{cast.Length} people\n{FaceList(null)}";
                return;
            }
            string eyesNow = born[chosen] != null ? $"     Eyes: {born[chosen].look.family}" : "";
            label.text = $"<size=140%>{cast[chosen].name}</size>     {chosen + 1} of {cast.Length}\n{about[chosen]}{eyesNow}\n{FaceList(cast[chosen].GetComponentInChildren<Mouth>())}";
        }

        // Every face somebody has, by its own name, with the one they're making lit up. The names are those of the pictures:
        // "Lizzy Growl" is the growl of Lizzy.
        static string FaceList(Mouth mouth)
        {
            var list = new StringBuilder();
            for (int i = 0; i < Faces.Length; i++)
            {
                string face = Faces[i];
                if (mouth != null)
                {
                    Texture2D[] pictures = mouth.set.pictures;
                    if (i >= pictures.Length || pictures[i] == null) continue;
                    if (i > 0) face = pictures[i].name.Substring(pictures[i].name.LastIndexOf(' ') + 1);
                }
                if (list.Length > 0) list.Append("     ");
                bool now = mouth != null && (int)mouth.shape == i;
                list.Append(now ? "<color=#FFC857>" : "").Append(i + 1).Append("  ").Append(face).Append(now ? "</color>" : "");
            }
            return list.ToString();
        }

        void MoveCamera(float share)
        {
            // Face height when close, the middle of the body from further away.
            Vector3 aim = new Vector3(0f, 1.05f, 0f);
            // Far enough back for the whole row, however wide the window is.
            float back = Mathf.Max(7.4f, (cast.Length * 0.5f * Apart + 0.4f) / (Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * view.aspect));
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
