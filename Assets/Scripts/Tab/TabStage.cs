using Shredmancer.Characters;
using Shredmancer.Gear;
using Shredmancer.Windmill;
using UnityEngine;

namespace Shredmancer.Tab
{
    // The picture next to the tab: who is playing, on which guitar, and how the camera films them.
    // TabEditorController tells it what's going on.
    [DefaultExecutionOrder(50)] // after the guitarist has moved, so the close-up stays steady
    public class TabStage : MonoBehaviour
    {
        public Guitarist[] guitarists;
        public GuitarModel[] guitars;
        public AmpModel amp;
        public Light leftLight, rightLight;
        public Camera view;
        public RectTransform frame; // where on the screen the picture goes

        [Tooltip("Which guitar you start with: 0 is the first in the list.")]
        public int guitarIndex;
        public int guitaristIndex;

        [Header("Cinematic view")]
        public float pictureHeight = 2.3f; // metres of stage from the bottom to the top of the picture
        public float aimHeight = 1.06f;     // the middle of the picture
        public float cameraHeight = 0.75f;  // below the aim, so the camera looks up at them
        public float driftDegrees = 14f;    // how far the camera drifts to each side
        public float driftSeconds = 24f;    // there and back

        [Header("Close-up view")]
        public float closeUpHeight = 0.34f;

        Riff riff;
        TabPlayer player;
        bool closeUp;
        readonly Vector3[] corners = new Vector3[4];

        public Guitarist Current => guitarists[guitaristIndex];
        public GuitarModel Guitar => guitars[guitarIndex];

        void Awake() => Prepare();

        public void Show(Riff newRiff, TabPlayer newPlayer)
        {
            riff = newRiff;
            player = newPlayer;
            Current.Follow(riff, player);
            RiffChanged(0);
        }

        // Call this after every edit or cursor move.
        public void RiffChanged(int cursorStep)
        {
            Current.RiffChanged();
            Current.ShowStep(cursorStep);
            amp.SetPower(riff.ampOn);
            LightLook look = LightLooks.For(riff.genre);
            leftLight.color = look.left;
            rightLight.color = look.right;
        }

        public void SetAmp(AmpSettings settings) => amp.SetKnobs(settings);

        public void ChooseGuitar(int index)
        {
            guitarIndex = index;
            Prepare();
        }

        public void NextGuitarist(int cursorStep)
        {
            guitaristIndex = (guitaristIndex + 1) % guitarists.Length;
            Prepare();
            Current.Follow(riff, player);
            Current.ShowStep(cursorStep);
            Current.JumpToPose();
        }

        // While another screen covers it, nobody has to be drawn. The camera object stays, because it also does the listening.
        public void SetVisible(bool visible)
        {
            view.enabled = visible;
            gameObject.SetActive(visible);
            if (visible) Current.JumpToPose();
        }

        public void ToggleCloseUp() => closeUp = !closeUp;

        // The current guitar if it has enough frets, otherwise the first one that does, otherwise -1.
        public int GuitarWithFrets(int frets)
        {
            if (Guitar.frets >= frets) return guitarIndex;
            for (int i = 0; i < guitars.Length; i++)
                if (guitars[i].frets >= frets) return i;
            return -1;
        }

        // Also called when the scene is made, so it looks right outside Play mode.
        public void Prepare()
        {
            for (int i = 0; i < guitars.Length; i++) guitars[i].gameObject.SetActive(i == guitarIndex);
            for (int i = 0; i < guitarists.Length; i++) guitarists[i].gameObject.SetActive(i == guitaristIndex);
            Current.Hold(Guitar);
        }

        void LateUpdate()
        {
            FitToFrame();
            if (closeUp) FilmHands();
            else FilmStage();
        }

        // The camera only draws inside the frame, whatever size the window is.
        void FitToFrame()
        {
            frame.GetWorldCorners(corners); // in pixels, because the canvas is drawn straight on the screen
            Vector3 low = corners[0], high = corners[2];
            view.rect = new Rect(low.x / Screen.width, low.y / Screen.height,
                (high.x - low.x) / Screen.width, (high.y - low.y) / Screen.height);
        }

        // Drifts slowly from side to side, like a camera on a rail.
        void FilmStage()
        {
            float angle = driftDegrees * Mathf.Sin(Time.time * 2f * Mathf.PI / driftSeconds);
            float size = Mathf.Max(1f, Current.transform.localScale.y * (1f + Current.body.rise * 0.5f)); // step back for tall ones, long legs and heels
            Vector3 aim = Current.transform.position + Vector3.up * (aimHeight * size);
            Vector3 away = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * DistanceFor(pictureHeight * size);
            view.transform.position = aim + away + Vector3.up * (cameraHeight - aimHeight);
            view.transform.LookAt(aim);
        }

        // Follows the fretting hand up and down the neck, with the neck level in the picture.
        void FilmHands()
        {
            Transform guitar = Guitar.transform;
            Vector3 aim = guitar.TransformPoint(Current.FrettingHand + new Vector3(0.02f, 0.03f, 0f));
            view.transform.position = aim + guitar.forward * DistanceFor(closeUpHeight);
            view.transform.LookAt(aim, guitar.up);
        }

        // How far back the camera has to be to see this many metres from top to bottom.
        float DistanceFor(float height) => height * 0.5f / Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
    }
}
