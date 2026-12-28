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

        // A shoulder (or both) against whatever comes. Raised at the last moment, it sends them reeling.
        public Shoulders Braced { get; private set; }
        public bool Guarding => Braced != Shoulders.None;
        float guardSince;
        const float JustInTime = 0.25f;

        protected void Guard(Shoulders with)
        {
            if ((with & ~Braced) != 0) guardSince = Time.time;
            Braced = with;
        }

        // Both together cover the front. One covers its own side, further round, and a little past the middle.
        public bool Blocks(PitPerson by)
        {
            if (!Guarding || IsDown) return false;
            float angle = Vector3.SignedAngle(Facing, MoshPit.Flat(by.position - position), Vector3.up); // + is to the right
            if (Braced == Shoulders.Both) return Mathf.Abs(angle) < 70f;
            if (Braced == Shoulders.Left) angle = -angle;
            return angle > -15f && angle < 110f;
        }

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
            balance -= change.magnitude * violence * Random.Range(0.75f, 1.25f) * (pit.tippiness + 0.05f * pit.Rowdy) / Footing * (by != null ? by.Roughness : 1f);
            if (balance > 0f) return;
            flooredBy = by;
            helper = null;
            Fall(change);
        }

        // 1 = average, more = harder to get off balance.
        protected virtual float Footing => 1f;

        // Their own feet, or somebody who's lying there. Usually it's only a stumble.
        protected void Stumble(float badly)
        {
            if (IsDown) return;
            Vector3 way = velocity.sqrMagnitude > 0.25f ? velocity.normalized : Facing;
            velocity += way * 1.1f;
            balance -= badly;
            if (balance > 0f) return;
            flooredBy = null;
            helper = null;
            Fall(way * Mathf.Max(1.5f, velocity.magnitude * 0.6f));
        }

        // Somebody on the floor, right where they're about to put their feet.
        protected bool SomebodyUnderfoot()
        {
            Vector3 ahead = position + Vector3.ClampMagnitude(velocity * 0.12f, 0.4f);
            foreach (PitPerson other in pit.active)
                if (other != this && other.IsDown && MoshPit.Flat(other.position - ahead).sqrMagnitude < 0.3f) return true;
            return false;
        }

        protected abstract void Fall(Vector3 push);

        // Somebody has hold of their hand and pulls.
        public abstract void PullUp(PitPerson by);

        // The strength of a two-handed shove. Big people shove harder, but not in proportion.
        public float ShovePower => pit.shoveStrength * 80f * Mathf.Sqrt(mass / 80f) * Mathf.Lerp(0.4f, 1f, Roughness) * Power;

        // 1 = as strong as you'd think from their size.
        protected virtual float Power => 1f;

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
                // It runs up against two forearms, and most of it comes back. One shoulder stops less of it.
                Stopped(target, direction, push, target.Braced == Shoulders.Both ? 0.3f : 0.5f);
                return;
            }
            target.Knock(direction * push, 1f, this);
            velocity -= direction * Mathf.Min(push * target.mass / mass, 3f) * 0.3f;
            pit.sounds.Play(PitSounds.Kind.Shove, target.position + Vector3.up * 1.2f, push / 5f);
        }

        // A shoulder check: your weight does it, not your arms. Standing still it isn't much, at a run it's
        // more than a shove. It moves people more than it floors them, and nobody takes it personally.
        public const float CheckReach = 0.32f; // between the two of you
        protected const float CheckViolence = 0.95f;

        public void Check(PitPerson target, Shoulders with)
        {
            Vector3 towards = MoshPit.Flat(target.position - position).normalized;
            Vector3 direction = (Facing + towards).normalized;
            float run = Mathf.Max(0f, Vector3.Dot(velocity - target.velocity, direction));
            float push = Mathf.Clamp(ShovePower * 0.55f / target.mass + run * 0.6f * Mathf.Sqrt(mass / target.mass), 1.2f, 6.5f);
            if (target.Blocks(this))
            {
                // Shoulder on shoulder is what a single block is for.
                Stopped(target, direction, push, 0.3f);
                return;
            }
            target.Knock(direction * push, CheckViolence, this);
            velocity -= direction * Mathf.Min(push * target.mass / mass, 3f) * 0.45f;
            pit.sounds.Play(PitSounds.Kind.Shove, target.position + Vector3.up * 1.2f, push / 6f);
        }

        void Stopped(PitPerson target, Vector3 direction, float push, float through)
        {
            bool perfect = Time.time - target.guardSince < JustInTime;
            target.Knock(direction * (push * through), 0.25f, this);
            Knock(-direction * (Mathf.Clamp(push * target.mass / mass, 1f, 5f) * (perfect ? 0.9f : 0.4f)), perfect ? 1f : 0.4f, target);
            pit.sounds.Play(PitSounds.Kind.Bump, target.position + Vector3.up * 1.2f, 1f);
        }
    }
}
