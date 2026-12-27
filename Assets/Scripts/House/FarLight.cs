using UnityEngine;

namespace Shredmancer.House
{
    // The red light on the tower in the field. It swells and fades like a warning light for planes.
    // It's only there while you're outside (see UncleJaysHouse), and it always starts out dark,
    // so it never pops into view: you notice it once you've stood in the yard for a moment.
    public class FarLight : MonoBehaviour
    {
        public float wait = 1.2f;      // seconds of dark after you come outside
        public float every = 3.6f;     // seconds from one flash to the next
        public float dimmest = 0.12f;  // how much stays on in between, once it has started

        Material lamp;
        Color full;
        float since;

        void Awake()
        {
            lamp = GetComponent<Renderer>().material; // a copy for this light alone
            full = lamp.color;
        }

        void OnEnable()
        {
            since = 0f;
            Show(0f);
        }

        void OnDestroy() => Destroy(lamp);

        void Update()
        {
            since += Time.deltaTime;
            float on = since - wait;
            if (on < 0f) return;
            float swell = 0.5f - 0.5f * Mathf.Cos(on / every * 2f * Mathf.PI);
            Show(Mathf.Lerp(dimmest * Mathf.Clamp01(on), 1f, swell * swell));
        }

        void Show(float share) => lamp.color = new Color(full.r, full.g, full.b, full.a * share);
    }
}
