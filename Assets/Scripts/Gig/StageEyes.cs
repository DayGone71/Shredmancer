using System.Collections.Generic;
using Shredmancer.Characters;
using Shredmancer.Songs;
using Shredmancer.Venue;
using UnityEngine;

namespace Shredmancer.Gig
{
    // What you see on stage: through the lead guitarist's eyes, out over the crowd. You don't steer, because your
    // hands are busy. They wander along the front of the stage by themselves and look at what happens (see
    // StageSights). When you're losing the song, they go down to the fretboard until you've got it back.
    [DefaultExecutionOrder(200)] // after the band has moved
    public class StageEyes : MonoBehaviour
    {
        // Metres, the same in every venue: the stage is always in the same place, with the crowd on the +Z side.
        // The monitors are at Z -1, so nobody goes past -1.45, and the singer stands at X 1.2.
        const float FarLeft = -2.4f, FarRight = -0.3f, Edge = -1.45f, StepBack = -1.95f;

        const float LeastSeconds = 5f;              // before looking around again
        const float LeastBeforeNews = 1.5f;         // before something that happens gets your attention
        const float WalkSmooth = 1.3f, FastestWalk = 0.9f, TurnSmooth = 0.7f;
        const float EyesAboveNeck = 0.24f, EyesForward = 0.10f;
        const float LookBelow = 9f;                 // degrees: the tab covers the bottom of the screen
        const float NeckTurns = 25f, BodyTurnsMost = 75f; // past what's easy for the neck, the whole body turns
        const float FurthestLook = 95f;             // to the side. What's behind you, you hear

        // How the playing goes: 1 = every strum locked, 0 = nothing hits. Down at the lower one, up again at the higher one.
        const float LookDownAt = 0.4f, LookUpAt = 0.6f, StrumCounts = 0.2f;
        // Looking down, your head hangs over the guitar. Otherwise your own chest is in the way.
        const float DownYaw = -34f, DownPitch = 79f, OverGuitar = 0.30f, TowardsNeck = 0.14f, HeadDrops = 0f, LeanSmooth = 0.5f;
        const float LeastDown = 2.5f, UpWithoutNotes = 4f; // seconds
        const float NodDegrees = 1.3f, NodMetres = 0.018f;

        BandShow band;
        Guitarist you;
        Camera view;
        readonly List<Renderer> hair = new List<Renderer>();
        Vector3 homePlace, neckScale;
        Quaternion homeTurn;
        float eyeHeight;

        Vector2 stand, goal, walkSpeed;
        float yaw, pitch, bodyYaw, yawSpeed, pitchSpeed, bodySpeed, leaning, leanSpeed;
        StageSights sights;
        Sight sight;
        float sightAge, going, lastStrum, lookedDown;
        bool down;
        int lastMeasure;

        public Transform Eyes => view.transform;

        public static StageEyes Create(Transform parent, BandShow band, Camera like)
        {
            var eyes = new GameObject("Stage Eyes", typeof(Camera)).AddComponent<StageEyes>();
            eyes.transform.SetParent(parent, false);
            eyes.band = band;
            eyes.you = band.guitarists[0];
            eyes.view = eyes.GetComponent<Camera>();
            eyes.view.CopyFrom(like);
            eyes.view.fieldOfView = 68f;
            eyes.tag = "MainCamera"; // the lines over people's heads turn towards it
            eyes.sights = new StageSights(band);
            eyes.gameObject.SetActive(false);
            return eyes;
        }

        // Steps into the guitarist's shoes.
        public void Open()
        {
            Transform body = you.transform;
            homePlace = body.position;
            homeTurn = body.rotation;
            neckScale = you.body.neck.localScale;
            eyeHeight = you.body.hips.position.y + (you.body.neck.position - you.body.hips.position).magnitude + EyesAboveNeck * body.lossyScale.y - homePlace.y;

            // You can't see your own head, so it's as good as gone. The rest of you is still there when you look down.
            you.body.neck.localScale = Vector3.one * 0.0001f;
            hair.Clear();
            foreach (HairLocks locks in you.GetComponentsInChildren<HairLocks>()) hair.Add(locks.GetComponent<Renderer>());
            foreach (HairTail tail in you.GetComponentsInChildren<HairTail>()) hair.Add(tail.GetComponent<Renderer>());
            hair.RemoveAll(part => part == null || !part.enabled);
            foreach (Renderer part in hair) part.enabled = false;

            stand = new Vector2(homePlace.x, homePlace.z);
            walkSpeed = Vector2.zero;
            bodyYaw = bodySpeed = leaning = leanSpeed = 0f;
            StartSong();
            sights.Open();
            Look(sights.LookRound(false));
            yawSpeed = pitchSpeed = 0f;
            Aim(sight.place(0f), out yaw, out pitch);
            gameObject.SetActive(true);
            LateUpdate();
        }

        public void StartSong()
        {
            going = 1f;
            down = false;
            lastMeasure = -1;
        }

        // How a strum went, 0 to 1. On autopilot nobody calls this, and you never have to look at your hands.
        public void Played(float quality)
        {
            going = Mathf.Lerp(going, quality, StrumCounts);
            lastStrum = Time.time;
        }

        public void Close()
        {
            gameObject.SetActive(false);
            you.transform.SetPositionAndRotation(homePlace, homeTurn);
            you.body.neck.localScale = neckScale;
            foreach (Renderer part in hair) part.enabled = true;
            foreach (HairLocks locks in you.GetComponentsInChildren<HairLocks>()) locks.Restart();
            foreach (HairTail tail in you.GetComponentsInChildren<HairTail>()) tail.Restart();
        }

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            sightAge += Time.deltaTime;
            WatchYourHands();
            if (down) sights.News(int.MaxValue); // it keeps up with the room, but nothing gets your attention now
            else ChooseWhereToLook();

            stand = Vector2.SmoothDamp(stand, goal, ref walkSpeed, WalkSmooth, FastestWalk, dt);
            float wantedYaw = DownYaw, wantedPitch = DownPitch - LookBelow;
            if (!down) Aim(sight.place(Mathf.SmoothStep(0f, 1f, sightAge / sight.seconds)), out wantedYaw, out wantedPitch);
            leaning = Mathf.SmoothDamp(leaning, down ? 1f : 0f, ref leanSpeed, LeanSmooth, 10f, dt);
            wantedYaw = Mathf.Clamp(wantedYaw, -FurthestLook, FurthestLook);
            yaw = Mathf.SmoothDamp(yaw, wantedYaw, ref yawSpeed, TurnSmooth, 160f, dt);
            pitch = Mathf.SmoothDamp(pitch, wantedPitch, ref pitchSpeed, TurnSmooth, 90f, dt);

            // Looking at your hands doesn't turn you, because they'd turn along.
            float turned = down ? 0f : Mathf.Sign(wantedYaw) * Mathf.Clamp(Mathf.Abs(wantedYaw) - NeckTurns, 0f, BodyTurnsMost);
            bodyYaw = Mathf.SmoothDamp(bodyYaw, turned, ref bodySpeed, TurnSmooth, 160f, dt);
            you.transform.SetPositionAndRotation(new Vector3(stand.x, homePlace.y, stand.y), Quaternion.Euler(0f, bodyYaw, 0f));

            // A small nod along with the band. Your real headbanging would make everybody sick.
            float nod = 0f;
            if (band.Playing) nod = band.Groove * (0.5f + 0.5f * Mathf.Cos((float)(band.Beats / band.BeatsPerNod % 64.0) * 2f * Mathf.PI));
            Quaternion head = Quaternion.Euler(Mathf.Min(pitch + LookBelow, 80f) + NodDegrees * nod, yaw, 0f);
            Vector3 eyes = Neck + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * EyesForward + Vector3.down * (NodMetres * nod);
            eyes += you.transform.rotation * new Vector3(-TowardsNeck, -HeadDrops, OverGuitar) * leaning;
            transform.SetPositionAndRotation(eyes, head);
        }

        Vector3 Neck => new Vector3(stand.x, homePlace.y + eyeHeight, stand.y);

        // Yaw is never past straight behind you, so the way back is always the way you came.
        void Aim(Vector3 target, out float toYaw, out float toPitch)
        {
            Vector3 way = target - Neck;
            toYaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            toPitch = -Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg;
        }

        void WatchYourHands()
        {
            bool lost = band.Started && Time.time - lastStrum < UpWithoutNotes && going < (down ? LookUpAt : LookDownAt);
            if (lost == down || down && Time.time - lookedDown < LeastDown) return;
            down = lost;
            if (down) lookedDown = Time.time;
            else Look(sights.LookRound(false)); // whatever you were looking at is long gone
        }

        void ChooseWhereToLook()
        {
            bool over = sight.over != null && sightAge > LeastBeforeNews && sight.over();
            Sight news = sights.News(!band.Started || !over && sightAge < LeastBeforeNews ? int.MaxValue : over ? 0 : sight.weight);
            if (news != null)
            {
                Vector3 way = news.place(0f) - Neck;
                if (Mathf.Abs(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg) < FurthestLook)
                {
                    Look(news);
                    return;
                }
            }

            SongTimeline song = band.Timeline;
            if (song == null || !band.Started)
            {
                if (sightAge > sight.seconds) Look(sights.LookRound(false)); // waiting for the song, or for you
                return;
            }
            int measure = song.MeasureAt(band.Seconds);
            bool newMeasure = measure != lastMeasure;
            lastMeasure = measure;
            TimelineSection section = song.sections[song.measures[measure].section];
            bool big = section.kind == "Chorus" || section.kind == "Breakdown" || section.kind == "Solo";
            bool startsBig = big && newMeasure && measure == section.firstMeasure && sight.weight < 2;
            if (startsBig || over || newMeasure && sightAge >= Mathf.Max(LeastSeconds, sight.weight > 0 ? sight.seconds : 0f)) Look(sights.LookRound(big), big);
        }

        // atEdge: right up at the edge of the stage, for the moments when everything goes off.
        void Look(Sight next, bool atEdge = false)
        {
            sight = next;
            sightAge = 0f;
            // A few steps towards it, more or less.
            float x = Mathf.Lerp(-1.3f, next.place(0.5f).x, 0.3f) + Random.Range(-0.5f, 0.5f);
            goal = new Vector2(Mathf.Clamp(x, FarLeft, FarRight), atEdge || next.weight > 1 ? Edge : Random.Range(StepBack, Edge));
        }
    }
}
