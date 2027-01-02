using Shredmancer.Characters;
using Shredmancer.Hustle;
using Shredmancer.Room;
using Shredmancer.Talk;
using UnityEngine;

namespace Shredmancer.Story
{
    // Somebody you asked to join, at Sledge's unit in the evening. Everywhere else they have a life and a script of their own.
    // They start with "hello at the unit" in their own Talk file.
    public class BandmateSpot : PersonSpot
    {
        const float LooksUpAt = 6f, MostTurn = 55f, TurnSpeed = 5f; // metres, degrees

        public string id;    // in Bandmate.CanJoin
        public Drummer seat; // the kit they sit at, or null if they stand

        Transform player;
        float turn;

        // They come and go with this.
        void OnEnable() => ShowSticks(true);
        void OnDisable() => ShowSticks(false);

        void ShowSticks(bool on)
        {
            if (seat == null || on == false && body != null && body.gameObject.activeSelf) return; // only switched off to play
            foreach (Transform stick in seat.sticks)
                if (stick != null) stick.gameObject.SetActive(on);
        }

        void Start()
        {
            var found = FindFirstObjectByType<RoomPlayer>(FindObjectsInactive.Include);
            if (found != null) player = found.transform;
        }

        // Waiting for the rest, with an eye on you.
        void Update()
        {
            float wanted = 0f;
            if (player != null && Vector3.Distance(player.position, body.transform.position) < LooksUpAt)
            {
                Vector3 way = body.transform.InverseTransformPoint(player.position);
                if (way.z > 0f) wanted = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -MostTurn, MostTurn);
            }
            turn = Mathf.Lerp(turn, wanted, 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime));
            if (seat != null) seat.Pose(0f, 0f);
            else
            {
                body.Pose(0f, 0f, 0f);
                body.hips.localRotation *= Quaternion.Euler(Mathf.Sin(Time.time * 1.6f) * 0.7f, turn * 0.15f, 0f);
            }
            body.neck.localRotation = Quaternion.Euler(0f, turn * 0.85f, 0f) * body.neck.localRotation;
        }

        public override void Use(RoomPlayer player)
        {
            Bandmate me = Bandmate.Find(id);
            TalkScreen talk = null;
            var guide = new TalkGuide();
            Recruiting.Prepare(guide, me, part => talk.Go(part));
            SledgeTalk.OfferPractice(guide);
            talk = TalkScreen.Open(player, me.talk, me.fullName, body.transform, guide);
            talk.Go("hello at the unit");
        }
    }
}
