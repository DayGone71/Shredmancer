using System.Collections.Generic;
using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Bodies
{
    // One of the dudes from the old woodcut: paper skin and ink lines, a tall ringed horn, big ears, claws and a tail.
    // The body is one of PersonBuilder's, so it walks and talks like everybody else. This dresses it down.
    public class MirrorDemon : MonoBehaviour
    {
        public WindmillBody body;

        const int TailBones = 9;
        const float TailBone = 0.115f;

        readonly List<Object> made = new List<Object>();
        readonly List<(Material material, Color colour)> skins = new List<(Material, Color)>();
        Material eyes;
        Transform[] tail;
        Transform head;
        float breathing;

        public Transform Head => head;

        public static MirrorDemon Create()
        {
            var recipe = new PersonRecipe
            {
                name = "Mirror demon",
                height = 1.02f, head = 1.0f, torso = 0.86f, shoulders = 0.98f, waist = 0.82f, hips = 0.9f, arms = 0.82f, legs = 0.9f, legLength = 1.08f, neck = 1.1f,
                belly = 0.22f,
                cut = PersonRecipe.Cut.Shirtless,
                eyeColour = new Color(0.10f, 0.05f, 0.04f),
            };
            WindmillBody body = PersonBuilder.Build(recipe);
            var demon = body.gameObject.AddComponent<MirrorDemon>();
            demon.body = body;
            demon.Dress();
            return demon;
        }

        void Dress()
        {
            PersonParts parts = PersonParts.Loaded;
            head = body.neck.Find("Head");
            Material hide = Skin(parts.cloth, "DemonHide", Color.white), shag = Skin(parts.cloth, "DemonShag", Color.white), horn = Skin(parts.cloth, "DemonHorn", new Color(0.75f, 0.68f, 0.60f)),
                     claw = Skin(parts.cloth, "DemonHorn", new Color(0.32f, 0.27f, 0.25f)), face = Skin(parts.faceCutout, "DemonHead", Color.white), beard = Skin(parts.cloth, "DemonShag", new Color(0.42f, 0.33f, 0.27f));
            eyes = Own(new Material(parts.eye));
            eyes.EnableKeyword("_EMISSION");

            foreach (MeshRenderer part in GetComponentsInChildren<MeshRenderer>())
            {
                if (part.GetComponent<Mouth>() != null) part.sharedMaterial = Tinted(part.sharedMaterial);
                else if (part.GetComponent<Eyes>() != null) part.sharedMaterial = eyes;
                else if (part.transform == head) part.sharedMaterial = face;
                else if (part.gameObject.name == "Ear") part.enabled = false;
                else if (part.gameObject.name.EndsWith("thigh") || part.gameObject.name.EndsWith("shin") || part.gameObject.name == "Pelvis" || part.gameObject.name == "Glute") part.sharedMaterial = shag;
                else part.sharedMaterial = hide;
            }

            var mouths = Own(ScriptableObject.CreateInstance<MouthSet>());
            Texture2D rest = Picture("DemonMouthRest"), talk = Picture("DemonMouthTalk");
            mouths.pictures = new[] { rest, Picture("DemonMouthClosed"), talk, Picture("DemonMouthOoh"), talk, talk, talk }; // in the order of MouthShape
            var mouth = GetComponentInChildren<Mouth>();
            mouth.set = mouths;
            mouth.Show(MouthShape.Rest);
            var look = GetComponentInChildren<Eyes>();
            look.irisSize = 17f;
            look.Show(look.look);

            // The horn, ring by ring, bending over at the top.
            var at = new Vector3(0.02f, 0.47f, 0.06f);
            Vector3 way = Quaternion.Euler(-8f, 0f, 6f) * Vector3.up;
            for (int i = 0; i < 11; i++)
            {
                float thick = Mathf.Lerp(0.27f, 0.045f, i / 10f), high = Mathf.Lerp(0.125f, 0.09f, i / 10f);
                Transform ring = MetalheadBuilder.Part(PrimitiveType.Sphere, "Horn", head, horn, at, new Vector3(thick, high * 1.5f, thick));
                ring.localRotation = Quaternion.FromToRotation(Vector3.up, way);
                at += way * high;
                way = Quaternion.Euler(-9f + i * 3.1f, 0f, -7f - i * 0.6f) * way;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                // Ears like a goat's, standing out.
                Transform ear = MetalheadBuilder.Part(PrimitiveType.Sphere, "Goat ear", head, hide, new Vector3(side * 0.60f, 0.10f, -0.03f), new Vector3(0.10f, 0.46f, 0.22f));
                ear.localRotation = Quaternion.Euler(-12f, side * 25f, side * -52f);
                Transform tip = MetalheadBuilder.MeshPart(parts.spike, "Goat ear tip", head, hide, new Vector3(side * 0.70f, 0.18f, -0.04f), new Vector3(0.09f, 0.32f, 0.19f));
                tip.localRotation = ear.localRotation;
                // Small tusks of beard on the jaw.
                Beard(parts, beard, new Vector3(side * 0.15f, -0.40f, 0.25f), 0.13f, 0.28f, side * 9f);
            }
            Beard(parts, beard, new Vector3(0f, -0.43f, 0.27f), 0.19f, 0.44f, 0f);

            // A long nose that hangs over the grin.
            MetalheadBuilder.Part(PrimitiveType.Capsule, "Nose", head, hide, new Vector3(0f, -0.035f, 0.535f), new Vector3(0.105f, 0.155f, 0.12f)).localRotation = Quaternion.Euler(-24f, 0f, 0f);
            MetalheadBuilder.Part(PrimitiveType.Sphere, "Nose", head, hide, new Vector3(0f, -0.155f, 0.615f), new Vector3(0.135f, 0.12f, 0.15f));

            for (int i = 0; i < 2; i++)
            {
                Transform hand = Even(body.arms[i].end), foot = Even(body.legs[i].end);
                for (int k = 0; k < 4; k++) // fingers hang down, away from the elbow
                    Claw(parts, hide, claw, hand, new Vector3((k - 1.5f) * 0.030f, -0.045f, 0.01f), Quaternion.Euler(0f, 0f, 180f + (k - 1.5f) * 9f), 0.075f, 0.055f, 0.024f);
                body.legs[i].end.GetComponent<Renderer>().enabled = false;
                for (int k = -1; k <= 1; k++) // the foot of a bird: three toes and a spur. The top of a boot points forwards.
                    Claw(parts, shag, claw, foot, new Vector3(k * 0.022f, -0.01f, 0.015f), Quaternion.Euler(0f, 0f, k * -27f), 0.15f, 0.085f, 0.058f);
                Claw(parts, shag, claw, foot, new Vector3(0f, -0.05f, 0.015f), Quaternion.Euler(0f, 0f, 180f), 0.05f, 0.05f, 0.045f);
            }

            tail = new Transform[TailBones];
            Transform from = body.transform;
            for (int i = 0; i < TailBones; i++)
            {
                Transform bone = MetalheadBuilder.Pivot("Tail", from, i == 0 ? new Vector3(0f, 0.86f + body.rise, -0.13f) : new Vector3(0f, 0f, -TailBone));
                float thick = Mathf.Lerp(0.055f, 0.026f, i / (TailBones - 1f));
                MetalheadBuilder.Part(PrimitiveType.Capsule, "Tail skin", bone, shag, new Vector3(0f, 0f, -TailBone * 0.5f), new Vector3(thick, TailBone * 0.5f + thick * 0.3f, thick)).localRotation = Quaternion.Euler(90f, 0f, 0f);
                tail[i] = from = bone;
            }
            MetalheadBuilder.MeshPart(parts.spike, "Tail tip", from, claw, new Vector3(0f, 0f, -TailBone), new Vector3(0.075f, 0.12f, 0.03f)).localRotation = Quaternion.Euler(-90f, 0f, 0f);

            foreach (MeshRenderer part in GetComponentsInChildren<MeshRenderer>()) part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Sway(0f);
        }

        // Points down from the jaw.
        void Beard(PersonParts parts, Material fur, Vector3 at, float wide, float down, float aside)
            => MetalheadBuilder.MeshPart(parts.spike, "Beard", head, fur, at, new Vector3(wide, down, wide * 0.7f)).localRotation = Quaternion.Euler(158f, 0f, aside);

        static void Claw(PersonParts parts, Material skin, Material nail, Transform on, Vector3 at, Quaternion turned, float bone, float sharp, float thick)
        {
            Transform finger = MetalheadBuilder.Pivot("Claw", on, at);
            finger.localRotation = turned;
            MetalheadBuilder.Part(PrimitiveType.Capsule, "Finger", finger, skin, new Vector3(0f, bone * 0.5f, 0f), new Vector3(thick, bone * 0.5f + thick * 0.2f, thick));
            MetalheadBuilder.MeshPart(parts.spike, "Nail", finger, nail, new Vector3(0f, bone, 0f), new Vector3(thick * 0.9f, sharp, thick * 0.9f));
        }

        // Hands and feet are stretched balls. In here everything has its own size again.
        static Transform Even(Transform part)
        {
            Transform even = MetalheadBuilder.Pivot("Even", part, Vector3.zero);
            Vector3 size = part.localScale;
            even.localScale = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
            return even;
        }

        // ---------- Every frame ----------

        // 0 = nothing but eyes in the dark, 1 = in the light by the glass.
        public void Light(float near)
        {
            foreach ((Material material, Color colour) in skins) material.color = Color.Lerp(Color.black, colour, near);
            float glow = Mathf.Lerp(0.75f, 0.12f, near);
            eyes.color = Color.Lerp(new Color(0.25f, 0.25f, 0.25f), Color.white, near);
            eyes.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.42f) * glow);
        }

        // They never take a step. MirrorGuest moves them, so they drift through the dark.
        void Update()
        {
            breathing += Time.deltaTime;
            body.Pose(0f, 0.02f + 0.02f * Mathf.Sin(breathing * 1.3f), 0f);
            Sway(breathing);
        }

        // It hangs down, curls up at the end, and is never quite still.
        void Sway(float time)
        {
            tail[0].localRotation = Quaternion.Euler(-52f, 16f * Mathf.Sin(time * 1.1f), 0f);
            for (int i = 1; i < tail.Length; i++)
                tail[i].localRotation = Quaternion.Euler(i < 3 ? 4f : 21f, 9f + 7f * Mathf.Sin(time * 1.7f - i * 0.7f), 0f);
        }

        void OnDestroy()
        {
            foreach (Object thing in made) Destroy(thing);
        }

        // ---------- Materials ----------

        T Own<T>(T thing) where T : Object
        {
            made.Add(thing);
            return thing;
        }

        static Texture2D Picture(string name) => Resources.Load<Texture2D>("Body/" + name);

        Material Skin(Material like, string picture, Color colour)
        {
            Material material = Own(new Material(like) { mainTexture = Picture(picture), color = colour });
            material.SetFloat("_Glossiness", 0.08f);
            skins.Add((material, colour));
            return material;
        }

        Material Tinted(Material like)
        {
            Material material = Own(new Material(like));
            skins.Add((material, material.color));
            return material;
        }
    }
}
