using Shredmancer.Tab;
using UnityEngine;

namespace Shredmancer.Gear
{
    // An amp you can see. The middle of its underside is at the origin and the front faces +Z.
    public class AmpModel : MonoBehaviour
    {
        public Transform[] knobs;    // gain, bass, mid, treble, volume
        public GameObject powerGlow; // the lit part of the power light

        // Turns the knobs to match. Volume has no setting of its own, so it stays on 10.
        public void SetKnobs(AmpSettings settings)
        {
            float[] values = { settings.gain, settings.bass, settings.mid, settings.treble, 10f };
            for (int i = 0; i < knobs.Length; i++)
                knobs[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-140f, 140f, values[i] / 10f));
        }

        public void SetPower(bool on) => powerGlow.SetActive(on);
    }
}
