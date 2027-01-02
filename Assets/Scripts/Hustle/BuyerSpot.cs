using Shredmancer.Characters;
using Shredmancer.Room;
using Shredmancer.Talk;
using UnityEngine;

namespace Shredmancer.Hustle
{
    // Somebody who buys Js. Who they are and how many they want is in HustleRules.Customers, and what they say
    // is in StreamingAssets/Talk. One without a body in the scene is made when it opens.
    public class BuyerSpot : PersonSpot
    {
        public string customer;

        [Header("For somebody who is made when the scene opens")]
        public Transform place;  // where they are: the top of the seat, or their feet. Its +Z is the way they look.
        public bool sits;
        public float floor;      // height of the ground under a seat
        public Transform among;  // they're hidden together with this

        HustleRules.Customer who;

        // Before anything looks for them.
        void Awake()
        {
            who = HustleRules.Find(customer);
            prompt = who.prompt;
            if (body != null) return;
            if (!PersonBuilder.Ready)
            {
                Debug.LogWarning($"[Hustle] {who.name} can't be made without the person parts: run Shredmancer > Refresh Person Parts.");
                gameObject.SetActive(false);
                return;
            }
            body = PersonBuilder.Build(who.look());
            body.transform.SetParent(among, false);
            if (sits) Lounger.Sit(body, place, floor);
            else Lounger.LeanOnWall(body, place);
        }

        public override void Use(RoomPlayer player)
        {
            TalkScreen talk = null;
            int sold = 0, paid = 0;
            var guide = new TalkGuide();
            guide.words["js"] = () => JaySpot.Count(Pockets.Js);
            guide.words["price"] = () => "$" + who.price;
            guide.words["can sell"] = () => Pockets.CanSell(who).ToString();
            guide.words["total"] = () => "$" + Pockets.CanSell(who) * who.price;
            guide.words["wants"] = () => Pockets.StillWants(who).ToString();
            guide.words["sold"] = () => JaySpot.Count(sold);
            guide.words["paid"] = () => "$" + paid;
            guide.words["cash"] = () => "$" + PlayerSave.Current.cash;
            guide.conditions["can sell"] = () => Pockets.CanSell(who) > 0;
            guide.conditions["can sell more"] = () => Pockets.CanSell(who) > 1;
            guide.conditions["had enough"] = () => Pockets.StillWants(who) == 0;
            guide.conditions["nothing on you"] = () => Pockets.Js == 0 && Pockets.StillWants(who) > 0;
            guide.actions["sell one"] = () => Sell(1);
            guide.actions["sell all"] = () => Sell(Pockets.CanSell(who));
            talk = TalkScreen.Open(player, who.file, who.name, body.transform, guide);
            bool firstTime = Pockets.Meet(who.id);
            string start = firstTime ? "hello" : "hello again";
            if (who.id == "sledge") start = SledgeTalk.Prepare(guide, part => talk.Go(part), firstTime, Marker == SledgeTalk.Unit);
            talk.Go(start);

            void Sell(int count)
            {
                sold = count;
                paid = Pockets.Sell(who, count);
                player.hud.ShowWallet();
                talk.Go("sold");
            }
        }
    }
}
