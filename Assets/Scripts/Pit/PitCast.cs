using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Pit
{
    // Where the crowd's people come from. To fill the pit with other people, write another one
    // of these and put it on the Mosh Pit object instead.
    public abstract class PitCast : MonoBehaviour
    {
        // Called once for everyone while the scene starts. Returns somebody built by MetalheadBuilder,
        // standing upright, with no colliders.
        public abstract WindmillBody Make(int number);

        // The one who's always at the bar. Null = there isn't one.
        public virtual WindmillBody MakeBarGuy() => null;

        // Kilograms. A guess from the size of the body, where Chad's build at height 1 is 75.
        public virtual float MassOf(WindmillBody body)
        {
            float height = body.transform.localScale.y;
            float mass = 75f * height * height * body.torsoWidth
                         * Mathf.Sqrt(body.shoulderWidth / 0.23f) * (1f + 1.5f * body.bellyDepth);
            return Mathf.Clamp(mass, 42f, 190f);
        }

        // Metres from the middle of the body to where others bump into it.
        public virtual float RadiusOf(WindmillBody body) =>
            Mathf.Max(0.21f, body.shoulderWidth, 0.2f * body.torsoWidth + 0.6f * body.bellyDepth) * body.transform.localScale.y;
    }
}
