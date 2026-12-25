using UnityEngine;

namespace Shredmancer.Characters
{
    // Everything that makes one metalhead different from another.
    public class MetalheadLook
    {
        public string name;
        public Material head, clothes, skin, metal, boots;
        public Material trousers;       // leave empty to match the clothes
        public Material torso;          // leave empty to match the clothes; the skin = no shirt
        public Mesh headMesh, spikeMesh;
        public Mesh flatTopMesh;        // leave empty for long, loose hair
        public BodyShape shape = new BodyShape();
        public float hairLength = 0.5f; // metres, for loose hair
        public float standingLean = 6f; // degrees forward, 0 = straight as a post
        public bool spikedGauntlets;
        public bool bareArms;
        public bool workClothes;        // pressed shirt, rolled sleeves and a plain belt instead of bullets
        public bool noBelt;             // no bullets
        public MouthSet mouths;         // leave empty when the mouth is painted on the head
        public Mesh mouthMesh;
        public Material mouth;
        public EyeLook eyes;
        public Mesh eyeMesh;            // leave empty when the eyes are painted on the head
        public Material eye;
        public float irisSize = 26f;    // see Eyes
        public Vector2 eyeOffset;
        public Outfit outfit;           // corsets, skirts, heels, jewellery, tied-up hair; empty for none
        public Material ring;           // leave empty for no ring
    }
}
