using Shredmancer.Characters;
using Shredmancer.Hustle;
using Shredmancer.Room;
using Shredmancer.Story;
using Shredmancer.Talk;
using UnityEngine;

namespace Shredmancer.Store
{
    // Sammie Rockbottom, behind the counter at Jubilation, and in the evening at Sledge's unit if you're in the band. What she says is in StreamingAssets/Talk/Sammie.txt.
    // Buying things and finding musicians will start here too, once they exist.
    public class SammieSpot : RoomSpot
    {
        public WindmillBody body;
        public bool atUnit; // instead of at the counter

        const float LooksUpAt = 6f; // metres
        const float MostTurn = 55f, TurnSpeed = 5f;

        Transform player;
        float turn;

        void Start()
        {
            var found = FindFirstObjectByType<RoomPlayer>();
            if (found != null) player = found.transform;
        }

        // She keeps an eye on you.
        void Update()
        {
            float wanted = 0f;
            if (player != null && Vector3.Distance(player.position, body.transform.position) < LooksUpAt)
            {
                Vector3 way = body.transform.InverseTransformPoint(player.position);
                if (way.z > 0f) wanted = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -MostTurn, MostTurn);
            }
            turn = Mathf.Lerp(turn, wanted, 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime));
            body.Pose(0f, 0f, 0f);
            float breath = Mathf.Sin(Time.time * 1.7f);
            body.hips.localRotation *= Quaternion.Euler(breath * 0.7f, turn * 0.15f, 0f);
            body.neck.localRotation = Quaternion.Euler(0f, turn * 0.85f, 0f) * body.neck.localRotation;
        }

        public override void Use(RoomPlayer player)
        {
            PlayerSave save = PlayerSave.Current;
            bool isFirstTime = !save.metSammie;
            save.metSammie = true;
            save.Save();

            var guide = new TalkGuide();
            guide.words["cash"] = () => "$" + PlayerSave.Current.cash;
            guide.conditions["met mike"] = () => PlayerSave.Current.metMike;
            guide.conditions["in the band"] = () => MyBand.IsIn;
            SledgeTalk.OfferPractice(guide);
            string start = isFirstTime ? "hello" : "hello again";
            TalkScreen.Open(player, "Sammie", "Sammie Rockbottom", body.transform, guide).Go(atUnit ? start + " at the unit" : start);
        }
    }
}
