using UnityEngine;

namespace Shredmancer.Pit
{
    // Anyone who can shove and be shoved: the crowd, and you. Seen from above, a person is a
    // circle with a weight, sliding over the floor. How they look while it happens is in PitFigure
    // for the crowd and in PitPlayer for you.
    public abstract class PitPerson : MonoBehaviour
    {
        [System.NonSerialized] public MoshPit pit;
        [System.NonSerialized] public Vector3 position; // on the floor
        [System.NonSerialized] public Vector3 velocity; // flat
        [System.NonSerialized] public float mass = 80f, radius = 0.25f, height = 1.75f;
        [System.NonSerialized] public float bounce = 0.35f;     // bellies bounce more
        [System.NonSerialized] public float balance = 1f;       // 0 = over you go
        [System.NonSerialized] public PitPerson flooredBy;      // who knocked them down last
        [System.NonSerialized] public PitPerson helper;         // who is on the way to pull them up

        public abstract bool IsDown { get; }
        public abstract bool InPit { get; } // up for being shoved
        public abstract bool NeedsHand { get; } // flat on the floor and not on the way up yet
        public virtual bool Present => true;     // false when you're off the floor, on the stage for example
        public abstract Vector3 Facing { get; }

        // How easily they knock others over. The crowd around the pit catches you more than it floors you.
        public virtual float Roughness => 1f;

        // Asleep and not being pushed around either, so nobody has to check what they bump into.
        public virtual bool Resting => false;
        public virtual void Pushed() { }

        // Arms up against whatever comes from the front. Raised at the last moment, it sends them reeling.
        public bool Guarding { get; private set; }
        float guardSince;
        const float JustInTime = 0.25f;

        protected void Guard(bool up)
        {
            if (up && !Guarding) guardSince = Time.time;
            Guarding = up;
        }

        public bool Blocks(PitPerson by) => Guarding && !IsDown && Vector3.Angle(Facing, MoshPit.Flat(by.position - position)) < 70f;

        // Where a helping hand grabs them while they're down.
        public abstract Vector3 Hand { get; }

        // Move by one short step of time.
        public abstract void Step(float dt);

        // Knocked by somebody. change is how much their speed just changed, already divided by their weight.
        // violence: 1 for a proper shove, less for a bump.
        public virtual void Knock(Vector3 change, float violence, PitPerson by)
        {
            velocity += change;
            if (IsDown) return;
            balance -= change.magnitude * violence * Random.Range(0.75f, 1.25f) * pit.tippiness * (by != null ? by.Roughness : 1f);
            if (balance > 0f) return;
            flooredBy = by;
            helper = null;
            Fall(change);
        }

        protected abstract void Fall(Vector3 push);

        // Somebody has hold of their hand and pulls.
        public abstract void PullUp(PitPerson by);

        // The strength of a two-handed shove. Big people shove harder, but not in proportion.
        public float ShovePower => pit.shoveStrength * 80f * Mathf.Sqrt(mass / 80f) * Mathf.Lerp(0.4f, 1f, Roughness);

        // Shoves whoever is there, and gets pushed back a little by it.
        public void Shove(PitPerson target)
        {
            Vector3 towards = MoshPit.Flat(target.position - position).normalized;
            // Mostly where you're looking, partly straight at them. Running into it adds to it.
            Vector3 direction = (Facing + towards * 0.7f).normalized;
            float run = Mathf.Max(0f, Vector3.Dot(velocity, direction));
            float push = Mathf.Clamp(ShovePower / target.mass, 1.5f, 6.5f) + run * 0.35f;
            if (target.Blocks(this))
            {
                // It runs up against two forearms, and most of it comes back.
                bool perfect = Time.time - target.guardSince < JustInTime;
                target.Knock(direction * (push * 0.3f), 0.25f, this);
                Knock(-direction * (Mathf.Clamp(push * target.mass / mass, 1f, 5f) * (perfect ? 0.9f : 0.4f)), perfect ? 1f : 0.4f, target);
                pit.sounds.Play(PitSounds.Kind.Bump, target.position + Vector3.up * 1.2f, 1f);
                return;
            }
            target.Knock(direction * push, 1f, this);
            velocity -= direction * Mathf.Min(push * target.mass / mass, 3f) * 0.3f;
            pit.sounds.Play(PitSounds.Kind.Shove, target.position + Vector3.up * 1.2f, push / 5f);
        }
    }
}
