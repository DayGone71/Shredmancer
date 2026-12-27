using UnityEngine;

namespace Shredmancer.Outdoors
{
    // Six ducks going round and round the pond, each on a loop of their own. They never swim under the bridge.
    public class Ducks : MonoBehaviour
    {
        const float Speed = 0.35f; // metres per second

        void Update()
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                Vector3 now = At(i, Time.time), next = At(i, Time.time + 0.5f);
                now.y += 0.012f * Mathf.Sin(Time.time * 1.7f + i * 2f);
                next.y = now.y;
                transform.GetChild(i).SetPositionAndRotation(now, Quaternion.LookRotation(next - now) * Quaternion.Euler(3f * Mathf.Sin(Time.time * 1.3f + i), 0f, 0f));
            }
        }

        public static Vector3 At(int i, float time)
        {
            float size = 1.6f + 0.5f * i, turn = time * Speed / size * (i % 2 == 0 ? 1f : -1f) + i * 2.1f;
            var middle = new Vector3(ParkMap.Water.x - 6f + i * 2.4f, ParkMap.WaterLevel, ParkMap.Water.z + 6f + 2f * (i % 3));
            return middle + new Vector3(Mathf.Cos(turn) * size * 1.4f, 0f, Mathf.Sin(turn) * size + 0.4f * Mathf.Sin(turn * 2f));
        }
    }
}
