using UnityEngine;

namespace Shredmancer.Characters
{
    // The eyeballs: a layer just behind the face, which has holes where its eyelids are open.
    // The lids, lashes and makeup belong to the face, so any eyes fit any face.
    [ExecuteAlways] // so the eyes also show in the Scene view, outside Play mode
    [RequireComponent(typeof(MeshRenderer))]
    public class Eyes : MonoBehaviour
    {
        public EyeLook look;
        public float irisSize = 26f; // radius, in pixels of the 2048 x 1024 face texture
        public Vector2 offset;       // from the usual spot, in the same pixels: x to the right, y down

        MaterialPropertyBlock block;

        void OnEnable()
        {
            if (look.iris.a > 0f) Show(look);
        }

        public void Show(EyeLook newLook)
        {
            look = newLook;
            Show(look.Picture());
        }

        // closed: 0 = wide open, 1 = shut. The lids need to know the colour of the skin.
        public void Lower(float closed, Color skin) => Show(closed <= 0f ? look.Picture() : look.PictureWithLids(skin, closed));

        void Show(Texture2D picture)
        {
            // Everyone shares one material. This changes the picture for this character only.
            if (block == null) block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex", picture);
            // The mesh counts in hundreds of face pixels, and the picture is four irises across.
            float across = 4f * irisSize;
            block.SetVector("_MainTex_ST", new Vector4(100f / across, 100f / across, 0.5f - offset.x / across, 0.5f + offset.y / across));
            GetComponent<MeshRenderer>().SetPropertyBlock(block);
        }

        // Same colour, different blood. This is what a bite does.
        public void Turn(EyeFamily family) => Show(new EyeLook(family, look.iris, look.white));
    }
}
