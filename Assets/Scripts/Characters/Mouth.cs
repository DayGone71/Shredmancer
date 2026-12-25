using UnityEngine;

namespace Shredmancer.Characters
{
    // The mouth on a face: a see-through layer just in front of the head that shows one picture of a MouthSet.
    [ExecuteAlways] // so the mouth also shows in the Scene view, outside Play mode
    [RequireComponent(typeof(MeshRenderer))]
    public class Mouth : MonoBehaviour
    {
        public MouthSet set;
        public MouthShape shape;
        public Transform lipRing; // hangs from the middle of the head, so turning it moves the ring along the face

        MaterialPropertyBlock block;
        float shownAt;

        void OnEnable()
        {
            if (set != null) Show(shape);
        }

        public void Show(MouthShape newShape)
        {
            shape = newShape;
            shownAt = Time.time;
            // Every mouth shares one material. This changes the picture for this character only.
            if (block == null) block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex", set.Picture(shape));
            GetComponent<MeshRenderer>().SetPropertyBlock(block);
            Bob(0f);
        }

        // A laugh with its teeth together only reads as one when it moves: four quick chuckles, then a breath.
        void Update()
        {
            if (!Application.isPlaying || shape != MouthShape.Laugh || set == null || set.chuckle == 0f) return;
            float beat = Mathf.Repeat((Time.time - shownAt) * 5f, 8f);
            Bob(beat < 4f ? set.chuckle * Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) : 0f);
        }

        void Bob(float degrees)
        {
            transform.localRotation = Quaternion.Euler(degrees, 0f, 0f);
            if (lipRing != null) lipRing.localRotation = Quaternion.Euler(set.LipDrop(shape) + degrees, 0f, 0f);
        }
    }
}
