using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Pit
{
    // One generic metalhead in every size, from beanpole to wrecking ball.
    public class MetalheadCast : PitCast
    {
        public Material head, skin, trousers, metal, boots, mouth;
        public Material[] shirts;
        public Mesh headMesh, mouthMesh;
        public MouthSet mouths;

        public override WindmillBody Make(int number)
        {
            WindmillBody body = MetalheadBuilder.Build(new MetalheadLook
            {
                name = "Metalhead " + (number + 1),
                head = head,
                skin = skin,
                clothes = shirts[number % shirts.Length],
                trousers = trousers,
                metal = metal,
                boots = boots,
                mouth = mouth,
                headMesh = headMesh,
                mouthMesh = mouthMesh,
                mouths = mouths,
                bareArms = true,
                shape = Shape(number),
                hairLength = 0f, // grown below, with fewer locks
            });
            Grow(body, Random.Range(0.3f, 0.6f));
            return body;
        }

        // Every fourth one is big, every fourth one is small, and nobody is quite average.
        static BodyShape Shape(int number)
        {
            float some = Random.value;
            switch (number % 4)
            {
                case 0: // the wrecking ball
                    return new BodyShape(height: Random.Range(1.05f, 1.25f), torso: Random.Range(1.25f, 1.55f), shoulders: Random.Range(1.3f, 1.65f),
                        arms: Random.Range(1.3f, 1.8f), legs: Random.Range(1.2f, 1.5f), belly: some, neck: 1.4f, head: Random.Range(0.85f, 1.1f));
                case 1: // the small one who goes anyway
                    return new BodyShape(height: Random.Range(0.78f, 0.92f), torso: Random.Range(0.8f, 1f), shoulders: Random.Range(0.75f, 1f),
                        arms: Random.Range(0.7f, 1f), legs: Random.Range(0.75f, 1f), belly: 0.4f * some, head: Random.Range(1.05f, 1.3f));
                case 2: // the beanpole
                    return new BodyShape(height: Random.Range(1.1f, 1.25f), torso: Random.Range(0.75f, 0.85f), shoulders: Random.Range(0.8f, 1f),
                        arms: 0.7f, legs: 0.75f, legLength: Random.Range(1.05f, 1.25f), neck: 0.8f);
                default: // gym on weekdays, or beer
                    return new BodyShape(height: Random.Range(0.95f, 1.1f), torso: Random.Range(1f, 1.2f), shoulders: 1f + 0.5f * some, waist: 1f - 0.25f * some,
                        arms: 1f + 0.7f * some, chest: some, abs: some, belly: 0.9f * (1f - some));
            }
        }

        // Twenty heads of hair move at once, so each gets a few wide locks instead of many thin ones.
        // PitMosher starts it, once they're standing in the right place.
        void Grow(WindmillBody body, float length)
        {
            var hairObject = new GameObject("Hair", typeof(MeshFilter), typeof(MeshRenderer));
            hairObject.transform.SetParent(body.transform, false);
            hairObject.GetComponent<MeshRenderer>().sharedMaterial = head; // the hair is painted on the head texture
            var hair = hairObject.AddComponent<HairLocks>();
            hair.head = body.neck.Find("Head");
            hair.torso = body.hips.Find("Torso");
            hair.length = length;
            hair.lockCount = 22;
            hair.rootWidth = 0.17f;
        }
    }
}
