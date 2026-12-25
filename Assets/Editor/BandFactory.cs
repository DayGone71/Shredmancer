using Shredmancer.Characters;
using Shredmancer.Gear;
using UnityEngine;

namespace Shredmancer.EditorTools
{
    // The band, each with their own instrument. Everybody faces +Z, and every origin is on the floor.
    // Call these from any scene setup script and move the result wherever it should go.
    public static class BandFactory
    {
        // The guitarists stand on their origin. Follow(riff, player) makes them play.
        public static Guitarist Chad() => WithGuitar(CharacterFactory.ChadLevi(), Preset("Flying Wedge"));
        public static Guitarist Mike() => WithGuitar(CharacterFactory.MikeJubal(), Preset("Bloodhorn"));
        public static Guitarist Ether() => WithGuitar(CharacterFactory.EtherAdah(), GuitarPresets.Bass);

        // The origin is the middle of the kit. Pose(beat, groove) makes him play.
        public static Drummer Vargoth()
        {
            WindmillBody body = CharacterFactory.Vargoth();
            DrumKitModel kit = GearFactory.DrumKit();
            kit.name = "Vargoth's Drum Kit";
            body.transform.SetParent(kit.transform, false);

            var drummer = kit.gameObject.AddComponent<Drummer>();
            drummer.body = body;
            drummer.kit = kit;
            drummer.sticks = new[] { GearFactory.DrumStick(kit.transform), GearFactory.DrumStick(kit.transform) };
            drummer.Pose(0f, 0f);
            Regrow(body);
            return drummer;
        }

        // The origin is the foot of the mic stand. Pose(beat, groove) makes her move.
        public static Singer Ravah()
        {
            WindmillBody body = CharacterFactory.RavahNamah();
            var root = new GameObject("Ravah at the Mic").transform;
            body.transform.SetParent(root, false);

            var singer = root.gameObject.AddComponent<Singer>();
            singer.body = body;
            singer.head = body.GetComponentInChildren<HairLocks>().head;
            singer.mouth = body.GetComponentInChildren<Mouth>();
            ThrowHorns(body.arms[0]);

            // The stand is made to fit her.
            singer.stand = GearFactory.MicStand(singer.LeanIn().y);
            singer.stand.transform.SetParent(root, false);
            singer.Pose(0f, 0f);
            Regrow(body);
            return singer;
        }

        static Guitarist WithGuitar(WindmillBody body, GuitarPreset preset)
        {
            Guitarist guitarist = GearFactory.Guitarist(body);
            guitarist.Hold(GearFactory.Guitar(preset));
            Regrow(body);
            return guitarist;
        }

        static GuitarPreset Preset(string name) => System.Array.Find(GuitarPresets.All, preset => preset.name == name);

        // The index finger and the little finger up, the thumb across.
        static void ThrowHorns(WindmillBody.Limb arm)
        {
            Material skin = arm.end.GetComponent<Renderer>().sharedMaterial;
            Finger(new Vector3(-0.32f, -0.62f, 0f), new Vector3(0.20f, 0.36f, 0.20f), 4f);
            Finger(new Vector3(0.32f, -0.56f, 0f), new Vector3(0.17f, 0.30f, 0.17f), -4f);
            Finger(new Vector3(0f, -0.18f, 0.44f), new Vector3(0.20f, 0.28f, 0.20f), 72f);

            void Finger(Vector3 position, Vector3 size, float angle)
            {
                GameObject finger = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(finger.GetComponent<Collider>());
                finger.name = "Horns finger";
                finger.GetComponent<Renderer>().sharedMaterial = skin;
                finger.transform.SetParent(arm.end, false);
                finger.transform.localPosition = position;
                finger.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                finger.transform.localScale = size;
            }
        }

        // Hair hangs from wherever the head was, so it has to grow again after posing.
        static void Regrow(WindmillBody body)
        {
            foreach (HairLocks hair in body.GetComponentsInChildren<HairLocks>()) hair.Restart();
            foreach (HairTail tail in body.GetComponentsInChildren<HairTail>()) tail.Restart();
        }
    }
}
