using System.Collections.Generic;
using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Outdoors
{
    // Somebody out for a walk. They go round the two paths, take any turn they like where those cross, and stop on the
    // bridge when what they hear there is good enough. ParkPeople decides about that.
    [DefaultExecutionOrder(50)] // before the Stroll, which does the legs
    public class ParkWalker : MonoBehaviour
    {
        public const float FeetApart = 0.19f; // from the middle, standing around. On a stage it's more than twice that
        const float FeetApartWild = 0.42f;

        public enum Doing { Walking, Coming, Listening, Tipping }

        const float Corner = 210f, OtherCorner = 330f; // degrees where the paths cross, see ParkMap.OnPath
        const float Every = 5f;                        // degrees between two points of a path
        const float PoseWithin = 35f;                  // metres. Further away the arms move in steps
        const float TooClose = 1.05f, WaitsFor = 2.5f; // metres in front of them, and the seconds they give you to move
        const float WildFor = 6f, ClapFor = 3.5f;      // seconds

        public WindmillBody body;
        public Stroll stroll;
        public CapsuleCollider block;

        public Doing doing;
        public bool trees;        // which path
        public bool outer;        // the long way round, or the short one along the clearing
        public int way = 1;       // 1 = the degrees go up
        public float side;        // metres to the right of the middle of the path
        public int slot = -1;     // which place on the bridge
        public float mood, patience, listened, deafUntil;
        public bool paid;

        float wild, clap, blocked, bending;
        Transform eyes;
        ParkPeople people;

        public float Angle
        {
            get
            {
                Vector3 at = transform.position;
                float degrees = Mathf.Atan2(trees ? at.z - ParkMap.Apart : -ParkMap.Apart - at.z, at.x) * Mathf.Rad2Deg;
                return Mathf.Repeat(degrees + 90f, 360f) - 90f; // -90 to 270
            }
        }

        // Along the path, below 0 when they've gone past it.
        public float ToBridge => (90f - Angle) * way * Mathf.Deg2Rad * ParkMap.Radius;
        public bool OnPondPath => !trees && outer;

        public void Begin(ParkPeople from, Transform look, float speed)
        {
            people = from;
            eyes = look;
            stroll.speed = speed;
            stroll.waitFor = SomebodyInTheWay;
            foreach (HairLocks hair in GetComponentsInChildren<HairLocks>()) hair.Restart();
            foreach (HairStrands hair in GetComponentsInChildren<HairStrands>()) hair.Restart();
        }

        // ---------- Where they go ----------

        // The rest of this piece of path, from where they are.
        public void WalkOn()
        {
            doing = Doing.Walking;
            slot = -1;
            float now = outer ? Angle : Mathf.Repeat(Angle, 360f), to = outer ? (way > 0 ? Corner : OtherCorner - 360f) : (way > 0 ? OtherCorner : Corner);
            var points = new List<Vector3>();
            for (float at = now + way * Every; way > 0 ? at < to : at > to; at += way * Every) points.Add(On(at));
            points.Add(On(to));
            stroll.Go(points.ToArray(), HeadingAt(to), AtTheCorner);
        }

        // Everybody keeps to the right. Around the trees, with the degrees going up, that's the outside of the path.
        Vector3 On(float degrees)
        {
            float outwards = side * way * (trees ? 1f : -1f);
            if (OnPondPath && Mathf.Abs(degrees - 90f) < 14f && people.Listeners > 0) outwards = -1.55f; // behind the others
            return ParkMap.OnPath(trees, degrees, outwards);
        }

        float HeadingAt(float degrees)
        {
            Vector3 along = (ParkMap.OnPath(trees, degrees + way) - ParkMap.OnPath(trees, degrees)).normalized;
            return Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
        }

        void AtTheCorner()
        {
            bool west = transform.position.x < 0f;
            bool pondNext = people.CallsFrom(this);
            // Any of the other three pieces, or straight to the music.
            int from = (trees ? 0 : 2) + (outer ? 0 : 1), next = pondNext && from != 2 ? 2 : (from + 1 + people.Dice.Next(3)) % 4;
            trees = next < 2;
            outer = next % 2 == 0;
            way = west == outer ? -1 : 1; // the outer piece ends at 210 in the west, the inner one starts there
            WalkOn();
        }

        // Turns around on the path, because there's music that way.
        public void TurnBack()
        {
            way = -way;
            WalkOn();
        }

        public void ComeTo(Vector3 place, Vector3 lookAt, int which)
        {
            doing = Doing.Coming;
            slot = which;
            var points = new List<Vector3>();
            float to = 90f - ParkMap.AlongBridge(place.x, place.z) / ParkMap.Radius * Mathf.Rad2Deg;
            int direction = to > Angle ? 1 : -1;
            for (float at = Angle + direction * Every; direction > 0 ? at < to - 2f : at > to + 2f; at += direction * Every) points.Add(ParkMap.OnPath(false, at, -1.2f));
            points.Add(place);
            stroll.Go(points.ToArray(), Yaw(lookAt - place), () =>
            {
                doing = Doing.Listening;
                listened = 0f;
            });
        }

        public void GoAndTip(Vector3 box, Vector3 back, Vector3 lookAt, System.Action dropped, System.Action done)
        {
            doing = Doing.Tipping;
            stroll.Go(new[] { box }, Yaw(lookAt - box), () =>
            {
                bending = 1.3f;
                dropped();
                Invoke(nameof(Straight), 1.1f);
            });
            afterTip = () => stroll.Go(new[] { back }, Yaw(lookAt - back), () =>
            {
                doing = Doing.Listening;
                done();
            });
        }

        System.Action afterTip;

        void Straight()
        {
            System.Action then = afterTip;
            afterTip = null;
            then?.Invoke();
        }

        static float Yaw(Vector3 to) => Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;

        public void Clap() => clap = ClapFor;
        public void GoWild()
        {
            wild = WildFor;
            body.wideFeet = FeetApartWild;
        }

        // ---------- How they look ----------

        bool SomebodyInTheWay()
        {
            Vector3 to = eyes.position - transform.position;
            to.y = 0f;
            bool near = to.magnitude < TooClose && Vector3.Dot(transform.forward, to) > 0.2f * to.magnitude;
            if (near) blocked += Time.deltaTime;
            else if (to.magnitude > TooClose + 0.3f) blocked = 0f;
            block.enabled = blocked < WaitsFor; // then they squeeze past
            return near && block.enabled;
        }

        void Update()
        {
            wild -= Time.deltaTime;
            clap -= Time.deltaTime;
            bending -= Time.deltaTime;
            bool far = (eyes.position - transform.position).sqrMagnitude > PoseWithin * PoseWithin;
            if (far && (Time.frameCount + GetInstanceID()) % 5 != 0) return;
            float beat = Time.time * people.BeatsPerSecond * 0.5f;
            bool here = doing == Doing.Listening;
            if (wild <= 0f) body.wideFeet = FeetApart;
            if (here && wild > 0f) body.Pose(beat * 1.6f, Mathf.Clamp01(Mathf.Min(wild, WildFor - wild)), Mathf.Clamp01(Mathf.Min(wild, WildFor - wild) * 2f));
            else if (here && clap > 0f) PoseClapping(body, Time.time);
            else PosePerson(body, stroll.ArmSwing, here && people.MusicOn ? mood : 0f, beat, Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(bending / 1.3f) * Mathf.PI) * 1.3f));
        }

        void LateUpdate()
        {
            Vector3 at = transform.position;
            at.y = ParkMap.Height(at.x, at.z);
            transform.position = at;
        }

        // swing: -1 to 1, from the Stroll. sway: 0 to 1, with the music. bend: 0 to 1, down to the case.
        public static void PosePerson(WindmillBody body, float swing, float sway, float beat, float bend)
        {
            float rock = Mathf.Sin(beat * Mathf.PI) * sway, nod = 0.5f + 0.5f * Mathf.Cos(beat * 2f * Mathf.PI);
            body.Pose(0f, 0f, 0f);
            body.hips.localRotation = Quaternion.Euler(body.standingLean + 48f * bend + 1.2f * Mathf.Sin(Time.time * 1.5f), 0f, 5f * rock) * Quaternion.Euler(0f, 7f * swing, 0f);
            body.neck.localRotation = Quaternion.Euler(11f * nod * sway - 10f * bend, -7f * swing, -7f * rock);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f, ahead = side * swing;
                Vector3 hand = body.arms[i].end.localPosition;
                hand += new Vector3(0f, 0.05f * Mathf.Abs(ahead), 0.26f * ahead);
                if (i == 1 && bend > 0f) hand = Vector3.Lerp(hand, new Vector3(0.12f, 0.45f, 0.55f), bend);
                Reach(body, i, hand);
            }
        }

        public static void PoseClapping(WindmillBody body, float time)
        {
            PosePerson(body, 0f, 0.3f, time, 0f);
            float apart = 0.05f + 0.09f * Mathf.Abs(Mathf.Sin(time * 11f));
            for (int i = 0; i < 2; i++) Reach(body, i, new Vector3((i == 0 ? -1f : 1f) * apart, 1.22f + body.rise, 0.36f + body.bellyDepth + body.chestDepth));
        }

        public static void Reach(WindmillBody body, int arm, Vector3 hand)
        {
            float side = arm == 0 ? -1f : 1f;
            Vector3 shoulder = body.hips.localPosition + body.hips.localRotation * new Vector3(side * body.shoulderWidth, 0.60f, 0f);
            WindmillBody.PlaceLimb(body.arms[arm], shoulder, hand, WindmillBody.UpperArm, WindmillBody.Forearm, new Vector3(side, -0.2f, -0.6f));
        }
    }
}
