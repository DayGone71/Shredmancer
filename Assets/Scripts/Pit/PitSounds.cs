using UnityEngine;

namespace Shredmancer.Pit
{
    // Thuds and slaps, made from scratch when the scene starts.
    public class PitSounds : MonoBehaviour
    {
        public enum Kind { Bump, Shove, Floor }

        [Range(0f, 1f)] public float volume = 0.7f;

        const int Rate = 44100, Voices = 10;
        AudioClip[] clips;
        AudioSource[] voices;
        int next;
        float quietUntil;

        void Awake()
        {
            clips = new[]
            {
                Thud("Bump", 0.16f, 95f, 28f, 0.35f),
                Thud("Shove", 0.18f, 130f, 24f, 0.9f),
                Thud("Floor", 0.45f, 55f, 9f, 0.5f),
            };
            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                voices[i] = new GameObject("Thud " + i).AddComponent<AudioSource>();
                voices[i].transform.SetParent(transform, false);
                voices[i].spatialBlend = 1f; // comes from where it happens
                voices[i].minDistance = 1.5f;
                voices[i].maxDistance = 20f;
            }
        }

        // A low note that drops, with some cloth and leather over it.
        static AudioClip Thud(string name, float seconds, float pitch, float fade, float slap)
        {
            var samples = new float[(int)(seconds * Rate)];
            var random = new System.Random(name.Length);
            float phase = 0f, noise = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate;
                phase += pitch * (1f + 1.5f * Mathf.Exp(-t * 40f)) / Rate;
                noise += ((float)random.NextDouble() * 2f - 1f - noise) * 0.25f; // dull, not hissy
                float end = Mathf.Clamp01((seconds - t) * 100f);
                samples[i] = end * (0.75f * Mathf.Sin(2f * Mathf.PI * phase) * Mathf.Exp(-t * fade) + slap * noise * Mathf.Exp(-t * 55f));
            }
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // strength: about 1 for a good hit.
        public void Play(Kind kind, Vector3 place, float strength)
        {
            if (kind == Kind.Bump) // a dozen people touch all the time, so leave some out
            {
                if (Time.time < quietUntil) return;
                quietUntil = Time.time + 0.06f;
            }
            AudioSource voice = voices[next];
            next = (next + 1) % Voices;
            voice.transform.position = place;
            voice.pitch = Random.Range(0.85f, 1.15f);
            voice.PlayOneShot(clips[(int)kind], volume * Mathf.Clamp(strength, 0.15f, 1f));
        }
    }
}
