using UnityEngine;

namespace Shredmancer.Characters
{
    // Gives a story character the same living hair that people from the character creator have. The hair itself can't be
    // saved in a scene, so it grows when the scene opens. In the Scene view they're bald until you press Play.
    public class GrowHair : MonoBehaviour
    {
        public WindmillBody body;
        public HairStyle style;

        Material colours;
        Texture2D picture;

        void Awake() => Grow();

        public void Grow()
        {
            PersonParts parts = PersonParts.Loaded;
            if (parts == null)
            {
                Debug.LogWarning($"[People] {name} has no hair without the person parts: run Shredmancer > Refresh Person Parts.");
                return;
            }
            picture = PersonFace.PaintHair(style, parts);
            colours = new Material(parts.cloth) { mainTexture = picture };
            colours.SetFloat("_Glossiness", 0.4f);
            body.gameObject.AddComponent<Hairdo>().Build(body, body.neck.Find("Head"), style, colours, false);
        }

        void OnDestroy()
        {
            if (colours != null) Destroy(colours);
            if (picture != null) Destroy(picture);
        }
    }
}
