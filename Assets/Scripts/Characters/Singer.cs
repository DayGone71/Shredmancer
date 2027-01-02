using Shredmancer.Gear;
using UnityEngine;

namespace Shredmancer.Characters
{
    // A character at a mic stand: one hand on the pole, the other one throwing the horns.
    // Holds still until something calls Pose with a beat.
    public class Singer : MonoBehaviour
    {
        public WindmillBody body;
        public MicStandModel stand;
        public Transform head;
        public Mouth mouth;        // may be empty
        public float lean = 9f;    // degrees towards the crowd
        public float headbang = 9f;
        public int beatsPerNod = 1;

        // What the mouth does right now, from somebody who knows the words. Null: the song below.
        public MouthShape? Singing { get; set; }

        // In the head's own space, where the ball is 1 across.
        static readonly Vector3 Mouth = new Vector3(0f, -0.17f, 0.47f);

        // What she sings, one shape for every half beat.
        static readonly MouthShape[] Song =
        {
            MouthShape.Scream, MouthShape.Scream, MouthShape.Talk, MouthShape.Ah, MouthShape.Ah, MouthShape.Closed, MouthShape.Ooh, MouthShape.Talk,
        };

        // Where the mouth is when leaning in, so a stand can be made to fit.
        public Vector3 LeanIn()
        {
            PoseBody(0f, 0f);
            return transform.InverseTransformPoint(head.TransformPoint(Mouth));
        }

        // beat counts quarter notes. groove: 0 = holding still, 1 = into it.
        public void Pose(float beat, float groove)
        {
            // Step back exactly far enough to have the mouth at the mic, then move from there.
            Vector3 lips = LeanIn();
            Vector3 feet = body.transform.localPosition;
            body.transform.localPosition = new Vector3(feet.x + stand.mouth.x - lips.x, 0f, feet.z + stand.mouth.z - lips.z);

            PoseBody(beat, groove);
            if (mouth != null)
            {
                MouthShape shape = Singing ?? (groove < 0.5f ? MouthShape.Rest : Song[Mathf.FloorToInt(Mathf.Repeat(beat * 2f, Song.Length)) % Song.Length]);
                if (mouth.shape != shape) mouth.Show(shape);
            }
            float pump = Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) * groove;

            WindmillBody.PlaceLimb(body.arms[1], Shoulder(1), InBody(stand.grip), WindmillBody.UpperArm, WindmillBody.Forearm, new Vector3(1f, -0.6f, -0.2f));
            Vector3 shoulder = Shoulder(0);
            WindmillBody.PlaceLimb(body.arms[0], shoulder, shoulder + new Vector3(-0.38f, 0.42f - 0.12f * pump, 0.12f),
                WindmillBody.UpperArm, WindmillBody.Forearm, new Vector3(-1f, -1f, 0f));
            body.arms[0].end.localRotation = Quaternion.Euler(0f, 0f, 188f); // the fingers are at the bottom of the fist, so it's upside down
        }

        void PoseBody(float beat, float groove)
        {
            body.Pose(0f, 0f, 0f);
            float down = 0.5f + 0.5f * Mathf.Cos(beat * 2f * Mathf.PI / beatsPerNod); // 1 on the beat
            float sway = Mathf.Sin(beat * Mathf.PI) * 4f * groove;
            body.hips.localRotation = Quaternion.Euler(lean, 0f, body.hipCock + sway);
            body.neck.localRotation = Quaternion.Euler(-lean * 0.6f + headbang * down * groove, 0f, -body.hipCock - sway * 0.5f);
        }

        Vector3 Shoulder(int arm) =>
            body.hips.localPosition + body.hips.localRotation * new Vector3((arm == 0 ? -1f : 1f) * body.shoulderWidth, 0.60f, 0f);

        Vector3 InBody(Vector3 onStand) => body.transform.InverseTransformPoint(transform.TransformPoint(onStand));
    }
}
