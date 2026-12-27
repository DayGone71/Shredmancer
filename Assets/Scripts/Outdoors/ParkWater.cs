using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.Outdoors
{
    // The pond: it drifts a little, and has some of the colour of the sky in it. Nobody should be able to get in, but if
    // the player does, it puts them back where they last stood on dry ground.
    public class ParkWater : MonoBehaviour
    {
        const float Drift = 0.012f, SkyInIt = 0.5f;
        static readonly int Bump = Shader.PropertyToID("_BumpMap"), Emission = Shader.PropertyToID("_EmissionColor");

        const float TooDeep = ParkMap.WaterLevel - 0.25f; // the player's feet, in metres
        const float InFor = 0.6f;                         // seconds until you're out again

        Material material;
        RoomPlayer player;
        CharacterController body;
        Vector3 dry;
        bool hasDry;
        float inWater;

        void Start()
        {
            material = GetComponent<Renderer>().material; // its own copy
            material.EnableKeyword("_EMISSION");
            player = FindFirstObjectByType<RoomPlayer>();
            if (player != null) body = player.GetComponent<CharacterController>();
        }

        void Update()
        {
            float t = Time.time * Drift;
            var way = new Vector2(Mathf.Repeat(t, 1f), Mathf.Repeat(t * 0.6f, 1f) + 0.03f * Mathf.Sin(Time.time * 0.4f));
            material.mainTextureOffset = way;
            material.SetTextureOffset(Bump, way);
            material.SetColor(Emission, RenderSettings.fogColor * SkyInIt);
            if (body != null && body.enabled) KeepDry();
        }

        void KeepDry()
        {
            Vector3 feet = player.transform.position;
            if (feet.y > TooDeep)
            {
                inWater = 0f;
                // Close to where the ground should be, so not while falling through something.
                if (body.isGrounded && feet.y > ParkMap.Height(feet.x, feet.z) - 0.2f)
                {
                    dry = feet;
                    hasDry = true;
                }
                return;
            }
            inWater += Time.deltaTime;
            if (inWater < InFor) return;

            inWater = 0f;
            body.enabled = false; // otherwise it moves the player straight back
            player.transform.position = (hasDry ? dry : ParkMap.OnPath(true, 210f)) + Vector3.up * 0.05f;
            body.enabled = true;
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
