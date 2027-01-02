using Shredmancer.Gear;
using Shredmancer.Tab;
using UnityEngine;

namespace Shredmancer.Characters
{
    // A character who plays the guitar or the bass. Both hands follow a riff: the fretting hand puts its fingers
    // on the frets in the tab, and the picking hand picks down on 8ths and up on the 16ths in between.
    // Works in any scene: Hold a guitar, then Follow a riff and whatever plays it (a TabPlayer, or SongPartHands
    // for a whole song).
    public class Guitarist : MonoBehaviour
    {
        public WindmillBody body;
        public WindmillBody.Limb[] fingers; // fretting hand, index finger first
        public WindmillBody.Limb thumb;
        public WindmillBody.Limb[] pickFingers; // the finger and thumb that hold the pick
        public Transform pick;
        public Transform[] strap;
        public GuitarModel guitar;
        public Vector3 fist, palm; // the size of the left hand without and with a guitar

        [Header("How the guitar hangs")]
        public Vector3 guitarPosition = new Vector3(0.05f, 0.15f, 0.235f); // measured from the hips
        public Vector3 guitarTilt = new Vector3(0f, 9f, -14f);

        [Header("How they move (degrees)")]
        public float lean = 6f;
        public float headbang = 15f;     // with the amp on
        public float halfTimeAbove = 130f; // faster riffs get one nod every two beats
        public float gentleNod = 5f;     // on a clean riff

        const float FingerUpper = 0.056f, FingerLower = 0.05f;
        const float StrokeTime = 0.05f;  // seconds for the pick to cross the strings
        const float ChangeTime = 0.05f;  // fingers start moving this long before the next note

        Riff riff;
        IRiffClock player;
        FingerPlan plan;
        int stillStep;        // the step to show while nothing is playing
        bool wasPlaying;
        int playedStep;
        float sinceStep;      // seconds since playedStep began
        float groove;         // 0 = standing still, 1 = into it
        float? bandNods;      // set by NodTo

        // Where things are now, in the guitar's own space. They glide towards where they should be.
        readonly Vector3[] tips = new Vector3[FingerPlan.Fingers];
        Vector3 hand; // the palm of the fretting hand
        float pickY;

        float PickX => guitar.bridgeX - 0.075f;

        // In the guitar's own space, so a camera can follow it. The height stays the same.
        public Vector3 FrettingHand => new Vector3(hand.x, 0f, GuitarModel.StringHeight);

        // The last few steps of a guitar on its way from somewhere to these hands, or back.
        Transform rest;          // where it stands when nobody has it, or null when it isn't on its way
        float moved, moveTime;   // seconds
        bool puttingDown;
        System.Action whenMoved;

        public bool Busy => rest != null;

        // Takes the guitar from where it stands. The hands go to it, and it comes along with them.
        public void PickUp(GuitarModel from, float seconds, System.Action done = null)
        {
            Transform place = new GameObject("Where the guitar was").transform;
            place.SetPositionAndRotation(from.transform.position, from.transform.rotation);
            Hold(from);
            StartMove(place, seconds, false, () =>
            {
                Destroy(place.gameObject);
                done?.Invoke();
            });
        }

        // Puts it back there and lets go of it.
        public void PutDown(Transform place, Transform parent, float seconds, System.Action done = null)
        {
            StartMove(place, seconds, true, () =>
            {
                LetGo(place, parent);
                done?.Invoke();
            });
        }

        // In one go. The arms are free again.
        public void LetGo(Transform place, Transform parent)
        {
            if (guitar == null) return;
            rest = null;
            guitar.transform.SetParent(parent, true);
            guitar.transform.SetPositionAndRotation(place.position, place.rotation);
            guitar.transform.localScale = Vector3.one;
            guitar = null;
            HandsFor(false);
        }

        void StartMove(Transform place, float seconds, bool down, System.Action done)
        {
            rest = place;
            moved = 0f;
            moveTime = Mathf.Max(0.01f, seconds);
            puttingDown = down;
            whenMoved = done;
            foreach (Transform piece in strap) piece.gameObject.SetActive(false); // it goes over the head last
            MoveGuitar(0f);
        }

        void MoveGuitar(float deltaTime)
        {
            moved += deltaTime;
            float share = Mathf.SmoothStep(0f, 1f, moved / moveTime);
            if (puttingDown) share = 1f - share;
            Transform held = guitar.transform;
            Vector3 there = body.hips.TransformPoint(HangsAt);
            Quaternion turned = body.hips.rotation * Quaternion.Euler(guitarTilt);
            held.SetPositionAndRotation(Vector3.Lerp(rest.position, there, share) + Vector3.up * (0.12f * Mathf.Sin(share * Mathf.PI)), Quaternion.Slerp(rest.rotation, turned, share));
            if (moved < moveTime) return;

            System.Action done = whenMoved;
            rest = null;
            whenMoved = null;
            if (!puttingDown)
            {
                held.localPosition = HangsAt;
                held.localRotation = Quaternion.Euler(guitarTilt);
                foreach (Transform piece in strap) piece.gameObject.SetActive(true);
            }
            done?.Invoke();
        }

        Vector3 HangsAt => guitarPosition + Vector3.forward * body.bellyDepth;

        // Fingers and a pick are only there while there's something to play.
        public void HandsFor(bool playing)
        {
            body.arms[0].end.localScale = playing ? palm : fist;
            pick.gameObject.SetActive(playing);
            foreach (Transform piece in strap) piece.gameObject.SetActive(playing);
            foreach (WindmillBody.Limb finger in fingers) Show(finger);
            foreach (WindmillBody.Limb finger in pickFingers) Show(finger);
            Show(thumb);

            void Show(WindmillBody.Limb finger)
            {
                finger.upper.gameObject.SetActive(playing);
                finger.lower.gameObject.SetActive(playing);
                finger.end.gameObject.SetActive(playing);
            }
        }

        public void Hold(GuitarModel newGuitar)
        {
            guitar = newGuitar;
            if (palm != Vector3.zero) HandsFor(true); // scenes from before this have their hands ready already
            guitar.transform.SetParent(body.hips, false);
            guitar.transform.localPosition = HangsAt;
            // Tall and short characters play the same size of guitar.
            guitar.transform.localScale = Vector3.one / transform.localScale.x;
            guitar.transform.localRotation = Quaternion.Euler(guitarTilt);
            PlaceStrap();
            JumpToPose();
        }

        public void Follow(Riff newRiff, IRiffClock newPlayer)
        {
            riff = newRiff;
            player = newPlayer;
            stillStep = 0;
            wasPlaying = false;
            RiffChanged();
        }

        // Call this after editing the riff, so the fingers are worked out again.
        public void RiffChanged() => plan = new FingerPlan(riff);

        // While nothing is playing, the hand holds whatever is on this step.
        public void ShowStep(int step) => stillStep = step;

        // Keeps a whole band nodding together: counts nods, with the head down on every whole number.
        // Call it every frame. Without it, the nods are worked out from the tab.
        public void NodTo(float nods) => bandNods = nods;

        // Goes straight to the right pose instead of gliding there.
        public void JumpToPose()
        {
            if (guitar != null) Animate(0f, true);
        }

        void LateUpdate()
        {
            if (guitar != null && rest != null) MoveGuitar(Time.deltaTime);
            if (guitar != null) Animate(Time.deltaTime, false);
        }

        void Animate(float deltaTime, bool jump)
        {
            bool playing = plan != null && player != null && player.IsPlaying;
            float stepTime = 0.125f;
            if (playing)
            {
                FollowPlayer(deltaTime);
                stepTime = TimeOf(playedStep);
            }
            wasPlaying = playing;

            groove = jump ? 0f : Glide(groove, playing ? 1f : 0f, 5f, deltaTime);
            PoseBody(playing, stepTime);

            FingerPlan.Step fretted = null;
            if (playing)
            {
                bool changing = sinceStep > stepTime - Mathf.Min(ChangeTime, stepTime * 0.5f);
                fretted = plan.steps[changing ? NextStep(playedStep) : playedStep];
            }
            else if (plan != null) fretted = plan.steps[Mathf.Clamp(stillStep, 0, plan.steps.Length - 1)];

            PoseFrettingHand(fretted, deltaTime, jump);
            PosePickingHand(playing, stepTime, deltaTime, jump);
        }

        void FollowPlayer(float deltaTime)
        {
            int step = Mathf.Clamp(player.CurrentStep, 0, plan.steps.Length - 1);
            sinceStep += deltaTime;
            if (wasPlaying && step == playedStep) return;

            playedStep = step;
            sinceStep = 0f;
            for (int s = 0; s < riff.StringCount; s++)
                if (riff.Get(s, step).type == CellType.Fret) guitar.Pluck(OnGuitar(s));
        }

        // How long a step takes, in seconds.
        float TimeOf(int step) => (float)(riff.BeatsOf(step) * 60.0 / riff.tempo);

        int NextStep(int step)
        {
            if (step + 1 < plan.steps.Length) return step + 1;
            return player.Loop ? 0 : step;
        }

        // ---------- Body ----------

        void PoseBody(bool playing, float stepTime)
        {
            float beat = 0f;   // counted in nods
            float amount = 0f;
            if (riff != null)
            {
                if (playing) beat = (float)(riff.BeatOf(playedStep) + riff.BeatsOf(playedStep) * Mathf.Min(sinceStep / stepTime, 1f));
                if (riff.tempo > halfTimeAbove) beat *= 0.5f;
                beat = bandNods ?? beat;
                amount = (riff.ampOn ? headbang : gentleNod) * groove;
            }
            float down = 0.5f + 0.5f * Mathf.Cos(beat * 2f * Mathf.PI); // 1 on the beat

            body.hips.localRotation = Quaternion.Euler(lean + amount * 0.25f * down, 0f, 0f);
            // Looks down at the fretting hand, less so while headbanging.
            body.neck.localRotation = Quaternion.Euler(8f + amount * (down * 1.6f - 0.4f), Mathf.Lerp(-16f, -7f, groove), 0f);
            body.PoseLegs();
        }

        Vector3 Shoulder(int arm)
        {
            float side = arm == 0 ? -1f : 1f;
            return body.hips.localPosition + body.hips.localRotation * new Vector3(side * body.shoulderWidth, 0.60f, 0f);
        }

        // ---------- Fretting hand ----------

        void PoseFrettingHand(FingerPlan.Step step, float deltaTime, bool jump)
        {
            int position = step == null ? 5 : step.position;

            // The hand moves up a little to reach the thick strings.
            float reach = 0f;
            int down = 0;
            if (step != null)
                foreach (FingerPlan.Finger finger in step.fingers)
                    if (finger.down)
                    {
                        reach += guitar.StringY(OnGuitar(finger.stringIndex), guitar.PressX(finger.fret), guitar.StringCount);
                        down++;
                    }
            if (down > 0) reach /= down;

            float middle = (guitar.PressX(position) + guitar.PressX(position + FingerPlan.Fingers - 1)) * 0.5f;
            var handTarget = new Vector3(middle, -0.085f + reach * 0.35f, GuitarModel.NeckMiddle - 0.012f);
            hand = jump ? handTarget : Glide(hand, handTarget, 32f, deltaTime);

            Quaternion toRoot = Quaternion.Inverse(transform.rotation) * guitar.transform.rotation;
            Vector3 towardsBody = toRoot * Vector3.right, up = toRoot * Vector3.up, forward = toRoot * Vector3.forward;

            // Hands stay the same size on every body, because frets do too.
            float size = transform.localScale.x;
            for (int i = 0; i < fingers.Length; i++)
            {
                bool pressing = step != null && step.fingers[i].down;
                Vector3 target;
                if (pressing)
                    target = guitar.OnString(OnGuitar(step.fingers[i].stringIndex), guitar.PressX(step.fingers[i].fret)) + Vector3.forward * 0.006f;
                else // hover over the strings, ready to go
                    target = new Vector3(guitar.PressX(position + i), reach * 0.6f - 0.008f, GuitarModel.StringHeight + 0.022f);
                tips[i] = jump ? target : Glide(tips[i], target, 45f, deltaTime);

                bool flat = step != null && step.barre && i == 0;
                Vector3 knuckle = InRoot(hand + new Vector3((i - 1.5f) * 0.021f, 0.022f, 0.032f));
                Vector3 tip = InRoot(tips[i]);
                float shorten = flat ? Mathf.Min(1f, (tip - knuckle).magnitude * 0.53f / FingerLower) : 1f / size;
                WindmillBody.PlaceLimb(fingers[i], knuckle, tip, FingerUpper * shorten, FingerLower * shorten, forward - up * 0.4f);
            }

            // The thumb hooks over the top of the neck.
            WindmillBody.PlaceLimb(thumb, InRoot(hand + new Vector3(-0.02f, 0.02f, -0.03f)), InRoot(new Vector3(hand.x - 0.01f, 0.05f, 0.032f)),
                0.07f / size, 0.055f / size, up * 0.5f - forward);

            // The arm stops at the wrist, below and behind the palm.
            WindmillBody.PlaceLimb(body.arms[0], Shoulder(0), InRoot(hand + new Vector3(0f, -0.055f, -0.045f)),
                WindmillBody.UpperArm, WindmillBody.Forearm, new Vector3(-0.5f, -1f, -0.3f));
            body.arms[0].end.localPosition = InRoot(hand);
            body.arms[0].end.localRotation = Quaternion.LookRotation(forward, up);
        }

        // Riffs can have more strings than the instrument that's being held. The thickest strings match,
        // so a bass plays the low strings of a guitar riff.
        int OnGuitar(int s) => riff == null ? s : Mathf.Clamp(s + guitar.StringCount - riff.StringCount, 0, guitar.StringCount - 1);

        // ---------- Picking hand ----------

        void PosePickingHand(bool playing, float stepTime, float deltaTime, bool jump)
        {
            float target;
            if (!playing) target = EdgeOf(guitar.StringCount - 1, true); // resting above the low E
            else
            {
                target = pickY;
                if (plan.steps[playedStep].picked && sinceStep < StrokeTime)
                    target = Mathf.Lerp(StrokeStart(playedStep), StrokeEnd(playedStep), sinceStep / Mathf.Min(StrokeTime, stepTime));
                else
                {
                    // Get ready on the right side of the strings before the next note.
                    int next = playedStep;
                    float wait = stepTime - sinceStep;
                    for (int i = 0; i < plan.steps.Length; i++, wait += TimeOf(next))
                    {
                        next = NextStep(next);
                        if (!plan.steps[next].picked) continue;
                        if (wait < 0.12f) target = StrokeStart(next);
                        break;
                    }
                }
            }
            pickY = jump ? target : Glide(pickY, target, playing ? 60f : 8f, deltaTime);

            var tip = new Vector3(PickX, pickY, GuitarModel.StringHeight + 0.002f);
            Vector3 palm = tip + new Vector3(0.062f, 0.028f, 0.052f);
            pick.localPosition = InRoot(tip + new Vector3(0.004f, 0f, 0.010f));
            pick.localRotation = Quaternion.Inverse(transform.rotation) * guitar.transform.rotation * Quaternion.Euler(0f, 0f, 45f);

            WindmillBody.PlaceLimb(body.arms[1], Shoulder(1), InRoot(palm), WindmillBody.UpperArm, WindmillBody.Forearm, new Vector3(1f, -0.1f, 0.05f));
            for (int i = 0; i < pickFingers.Length; i++)
            {
                float side = i == 0 ? 1f : -1f;
                WindmillBody.PlaceLimb(pickFingers[i], InRoot(palm + new Vector3(-0.03f, side * 0.028f, 0.005f)),
                    InRoot(tip + new Vector3(0.008f, side * 0.005f, 0.018f)), 0.036f / transform.localScale.x, 0.034f / transform.localScale.x,
                    Quaternion.Inverse(transform.rotation) * guitar.transform.rotation * new Vector3(-0.5f, side, 0.6f));
            }
        }

        // Whatever is on an 8th is picked down, the ones in between up. In a tuplet they take turns.
        bool IsDown(int step)
        {
            long tick = riff.StartOf(step);
            if (Ticks.IsPlain(tick) && tick % Ticks.Sixteenth == 0) return tick % (Ticks.Sixteenth * 2) == 0;
            return (step - riff.FirstStepOf(riff.MeasureOf(step))) % 2 == 0;
        }

        float StrokeStart(int step) => StrokeEdge(IsDown(step) ? plan.steps[step].lowestString : plan.steps[step].highestString, IsDown(step));

        float StrokeEnd(int step) => StrokeEdge(IsDown(step) ? plan.steps[step].highestString : plan.steps[step].lowestString, !IsDown(step));

        // Just above or below a string.
        float StrokeEdge(int s, bool above) => EdgeOf(OnGuitar(s), above);

        float EdgeOf(int s, bool above) =>
            guitar.StringY(s, PickX, guitar.StringCount) + (above ? 0.010f : -0.010f);

        // ---------- Strap ----------

        // From the horn over the left shoulder, across the back and round to the other end of the guitar.
        void PlaceStrap()
        {
            Transform held = guitar.transform;
            Vector3 InHips(Vector3 point) => held.localPosition + held.localRotation * point * held.localScale.x;
            float wide = body.torsoWidth;
            Vector3[] path =
            {
                InHips(guitar.strapHorn),
                new Vector3(-0.150f * wide, 0.48f, 0.180f * wide + body.bellyDepth * 0.4f + body.chestDepth),
                new Vector3(-0.135f * wide, 0.67f, 0.090f * wide),
                new Vector3(-0.115f * wide, 0.69f, -0.060f * wide),
                new Vector3(-0.020f * wide, 0.50f, -0.182f * wide),
                new Vector3(0.150f * wide, 0.22f, -0.150f * wide),
                new Vector3(0.245f * wide + body.bellyDepth * 0.4f, 0.12f, 0.020f * wide),
                InHips(guitar.strapTail),
            };
            var middle = new Vector3(0f, 0.36f, 0f);
            for (int i = 0; i < strap.Length; i++)
            {
                Vector3 from = path[i], to = path[i + 1], centre = (from + to) * 0.5f;
                Vector3 outward = centre - middle;
                if (centre.y < 0.6f) outward.y = 0f;
                strap[i].localPosition = centre;
                strap[i].localRotation = Quaternion.LookRotation(to - from, outward);
                strap[i].localScale = new Vector3(0.05f, 0.008f, (to - from).magnitude + 0.02f);
            }
        }

        // ---------- Helpers ----------

        // From the guitar's space to this character's.
        Vector3 InRoot(Vector3 onGuitar) => transform.InverseTransformPoint(guitar.transform.TransformPoint(onGuitar));

        // Closes the gap quickly at first, then slows down. The same at any frame rate.
        static float Glide(float from, float to, float speed, float deltaTime) => Mathf.Lerp(from, to, 1f - Mathf.Exp(-speed * deltaTime));
        static Vector3 Glide(Vector3 from, Vector3 to, float speed, float deltaTime) => Vector3.Lerp(from, to, 1f - Mathf.Exp(-speed * deltaTime));
    }
}
