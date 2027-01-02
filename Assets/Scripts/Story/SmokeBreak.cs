using Shredmancer.Hustle;
using Shredmancer.Room;
using Shredmancer.Talk;
using UnityEngine;

namespace Shredmancer.Story
{
    // Vargoth on the day shift, leaning on the front of Animal Kingdom with a cigarette. Starts with "hello at work" in Talk/Vargoth.txt.
    [DefaultExecutionOrder(-10)] // before the Lounger, which moves the arm
    public class SmokeBreak : PersonSpot
    {
        public const float From = 9f, To = 17f;

        const float Round = 9f;                       // seconds from one drag to the next
        const float LiftTime = 0.7f, DragUntil = 2.6f; // seconds
        const int Puff = 4;

        public Lounger lounger;
        public Transform cigarette;
        public ParticleSystem smoke;

        bool puffed = true;

        void Update()
        {
            float round = Mathf.Repeat(Time.time, Round);
            Hold(Mathf.SmoothStep(0f, 1f, round / LiftTime) * Mathf.SmoothStep(0f, 1f, (DragUntil - round) / LiftTime));
            if (round < 1f) puffed = false;
            else if (round > DragUntil + 0.4f && !puffed)
            {
                puffed = true;
                Transform head = body.neck.Find("Head");
                smoke.Emit(new ParticleSystem.EmitParams { position = head.TransformPoint(new Vector3(0f, -0.2f, 0.6f)), applyShapeToPosition = false }, Puff);
            }
        }

        // The Lounger draws the arm after this, so the cigarette follows in LateUpdate.
        void LateUpdate() => PutInHand();

        // drag: 0 = hanging down, 1 = at the mouth.
        public void Hold(float drag)
        {
            lounger.hands[1] = Vector3.Lerp(new Vector3(0.36f, 1.06f, 0.24f), new Vector3(0.13f, 1.60f, 0.34f), drag);
            lounger.elbows[1] = new Vector3(1f, -0.6f, 0f);
        }

        public void PutInHand()
        {
            float size = body.transform.localScale.y;
            Transform fist = body.arms[1].end, me = body.transform;
            Vector3 held = fist.position + me.up * (0.055f * size), mouth = body.neck.Find("Head").TransformPoint(new Vector3(0.05f, -0.17f, 0.46f));
            // At the mouth the filter is between the lips. Lower down it sticks out of the hand.
            float near = Mathf.InverseLerp(0.40f, 0.20f, (mouth - fist.position).magnitude);
            Vector3 tip = Vector3.Lerp(me.forward + me.up * 0.6f + me.right * 0.7f, me.forward - me.up * 0.15f + me.right * 0.35f, near);
            cigarette.SetPositionAndRotation(Vector3.Lerp(held, mouth, near), Quaternion.FromToRotation(Vector3.up, tip));
        }

        public override void Use(RoomPlayer player)
        {
            Bandmate me = Bandmate.Find("vargoth");
            TalkScreen talk = null;
            var guide = new TalkGuide();
            guide.conditions["at home"] = () => false;
            guide.words["candle"] = () => "cigarette";
            Recruiting.Prepare(guide, me, part => talk.Go(part));
            talk = TalkScreen.Open(player, me.talk, me.fullName, body.transform, guide);
            talk.Go("hello at work");
        }
    }
}
