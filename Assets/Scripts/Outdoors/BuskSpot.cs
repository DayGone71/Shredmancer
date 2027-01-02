using System.Collections.Generic;
using System.Linq;
using Shredmancer.Days;
using Shredmancer.Hustle;
using Shredmancer.Room;
using Shredmancer.Songs;
using Shredmancer.Story;
using Shredmancer.Tab;
using Shredmancer.Talk;
using UnityEngine;

namespace Shredmancer.Outdoors
{
    // The round part of the bridge. When Leo is there, E talks to him. When he isn't, you can play his guitar.
    // His words are in StreamingAssets/Talk/Leo.txt.
    public class BuskSpot : RoomSpot
    {
        public Busker busker;

        const string RiffMark = "Riff:  ";

        Vector3 stand;
        Busking busking;

        void Awake() => stand = transform.position;

        void Update()
        {
            bool leo = busker.AtTheBridge;
            transform.position = leo ? busker.body.transform.position : stand;
            boxCentre = leo ? new Vector3(0f, 1.1f, 0f) : Vector3.zero;
            boxSize = leo ? new Vector3(0.9f, 2.2f, 0.9f) : new Vector3(0.8f, 1.3f, 0.8f);
            prompt = leo ? "talk to Leo" : "play Leo's guitar";
        }

        public override void Use(RoomPlayer player)
        {
            if (busker.AtTheBridge) Talk(player);
            else ChoosePiece(player);
        }

        void ChoosePiece(RoomPlayer player)
        {
            List<string> pieces = SongStorage.List();
            pieces.AddRange(SongPartStorage.List().Select(name => RiffMark + name));
            if (pieces.Count == 0)
            {
                player.hud.Say("You don't have a song or a riff yet. Write one first: F1, then Riffs.");
                return;
            }
            if (busking == null) busking = Busking.Create(busker);
            player.hud.Panel.AskFromList("WHAT DO YOU PLAY", pieces, busking.LastPick, pick =>
            {
                bool riff = pick.StartsWith(RiffMark);
                string problem = busking.Open(pick, riff ? pick.Substring(RiffMark.Length) : pick, riff, player);
                if (problem != "") player.hud.Say(problem);
            });
        }

        void Talk(RoomPlayer player)
        {
            TalkScreen talk = null;
            var guide = new TalkGuide();
            guide.words["tip"] = () => "$" + ParkRules.TipForLeo;
            guide.words["cash"] = () => "$" + PlayerSave.Current.cash;
            guide.words["next"] = () => DayRules.Clock(Busker.NextShift(DayClock.Hour));
            guide.conditions["can tip"] = () => PlayerSave.Current.cash >= ParkRules.TipForLeo;
            guide.actions["tip"] = () =>
            {
                PlayerSave.Current.cash -= ParkRules.TipForLeo;
                PlayerSave.Current.Save();
                player.hud.ShowWallet();
                talk.Go("tipped");
            };
            Recruiting.Prepare(guide, Bandmate.Find("leo"), part => talk.Go(part));
            talk = TalkScreen.Open(player, "Leo", "Leo Pitt", busker.body.transform, guide);
            if (talk != null) StartCoroutine(HoldTheMusic(talk));
            talk.Go(Pockets.Meet("leo") ? "hello" : "hello again");
        }

        System.Collections.IEnumerator HoldTheMusic(TalkScreen talk)
        {
            busker.Talking = true;
            while (talk != null && TalkScreen.Current == talk) yield return null;
            busker.Talking = false;
        }
    }
}
