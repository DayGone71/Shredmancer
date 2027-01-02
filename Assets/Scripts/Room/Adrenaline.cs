using UnityEngine;

namespace Shredmancer.Room
{
    // What a rush does to your eyes: everything comes a little closer, and the edges bend and darken.
    // Goes on a camera. Set Goal and the view glides there. PitPlayer does that when you get near the crowd.
    // The player can switch it off in the menu (F1), because some people get sick from this.
    [RequireComponent(typeof(Camera))]
    public class Adrenaline : MonoBehaviour
    {
        [Header("At its strongest")]
        [Range(0f, 15f)] public float tighter = 5f;       // degrees off the field of view
        [Range(0f, 0.3f)] public float bulge = 0.10f;     // how much the middle grows and the edges bend
        [Range(0f, 0.6f)] public float darkEdges = 0.22f;
        [Header("Seconds")]
        public float comesIn = 0.9f;
        public float goesAway = 1.8f;

        const string Setting = "Shredmancer.AdrenalineView";
        static readonly int Bulge = Shader.PropertyToID("_Bulge"), Dark = Shader.PropertyToID("_Dark");

        static bool? wanted;
        public static bool Wanted
        {
            get => wanted ?? (wanted = PlayerPrefs.GetInt(Setting, 1) == 1).Value;
            set
            {
                wanted = value;
                PlayerPrefs.SetInt(Setting, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public float Goal { get; set; }           // 0..1
        public float Amount { get; private set; } // where it is now
        public float Wider { get; set; }          // degrees on top, for as long as you throw yourself at somebody

        Camera view;
        Material material;
        float usual, speed;

        void Awake()
        {
            view = GetComponent<Camera>();
            usual = view.fieldOfView;
            var shader = Resources.Load<Shader>("Adrenaline");
            if (shader != null && shader.isSupported) material = new Material(shader);
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            float goal = Wanted ? Mathf.Clamp01(Goal) : 0f;
            Amount = Mathf.SmoothDamp(Amount, goal, ref speed, goal > Amount ? comesIn : goesAway);
            if (goal == 0f && Amount < 0.002f) Amount = speed = 0f;
            view.fieldOfView = usual - tighter * Amount + (Wanted ? Wider : 0f);
        }

        void OnRenderImage(RenderTexture picture, RenderTexture screen)
        {
            if (material == null || Amount <= 0f)
            {
                Graphics.Blit(picture, screen);
                return;
            }
            material.SetFloat(Bulge, bulge * Amount);
            material.SetFloat(Dark, darkEdges * Amount);
            Graphics.Blit(picture, screen, material);
        }
    }
}
