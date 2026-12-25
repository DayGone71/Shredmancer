using UnityEngine;

namespace Shredmancer.Gear
{
    // A microphone on a stand. Its origin is on the floor under the foot, and the mic points at someone
    // who stands behind it (-Z) and looks along +Z, at the crowd.
    public class MicStandModel : MonoBehaviour
    {
        public Vector3 mouth; // where the singer's mouth goes, in the stand's own space
        public Vector3 grip;  // where a hand can hold the pole
    }
}
