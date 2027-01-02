using Shredmancer.Bodies;
using Shredmancer.Characters;
using Shredmancer.Hustle;
using Shredmancer.Pit;
using Shredmancer.Room;
using Shredmancer.Story;
using Shredmancer.Talk;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shredmancer.Drinks
{
    // Somebody behind a counter who sells drinks: beer and shots at the bars, coffee and espresso at the Coffee Shop.
    // They hang themselves on the counters that are in the scene when it opens. The list is in DrinkRules.Counters.
    // For the Talk files, with any drink where it says beer:
    //   {price beer}  {price round}  {cash}      [can pay beer]  [can pay round]  [broke]
    //   !buy beer, which goes on with the part "beer"      !buy round, which goes on with "round"
    public class OrderSpot : PersonSpot
    {
        const float LooksUpAt = 5f, MostTurn = 60f, TurnSpeed = 5f; // metres, degrees

        DrinkRules.Counter counter;
        Transform eyes;
        float turn;

        // Before anything in the scene starts, so the player finds them with the other things to press E on.
        public static void Hang(string scene)
        {
            foreach (DrinkRules.Counter counter in DrinkRules.Counters)
            {
                if (counter.scene != scene) continue;
                Transform on = FindIn(scene, counter.on);
                if (on != null) Make(counter, on);
                else Debug.LogWarning($"[Drinks] {scene} has no object called \"{counter.on}\", so nobody sells drinks there.");
            }
        }

        // Only in the scene itself. The loading screen is still up now, and it has something called "Bar" too.
        static Transform FindIn(string scene, string name)
        {
            foreach (GameObject root in SceneManager.GetSceneByName(scene).GetRootGameObjects())
            foreach (Transform thing in root.GetComponentsInChildren<Transform>())
                if (thing.name == name) return thing;
            return null;
        }

        static void Make(DrinkRules.Counter counter, Transform on)
        {
            var spot = new GameObject("Order: " + counter.id).AddComponent<OrderSpot>();
            spot.counter = counter;
            spot.prompt = counter.prompt;
            spot.transform.position = on.TransformPoint(counter.middle);
            Vector3 size = on.rotation * counter.size; // the box itself never turns, so its sides have to
            spot.boxCentre = Vector3.zero;
            spot.boxSize = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            if (counter.person != null)
            {
                GameObject person = GameObject.Find(counter.person);
                if (person != null) spot.body = person.GetComponent<WindmillBody>();
                else Debug.LogWarning($"[Drinks] {counter.person} isn't in this scene yet: build it again with Shredmancer > Scenes. The drinks still work.");
                return;
            }
            if (!PersonBuilder.Ready)
            {
                Debug.LogWarning($"[Drinks] {counter.name} can't be made without the person parts: run Shredmancer > Refresh Person Parts. The drinks still work.");
                return;
            }
            WindmillBody body = PersonBuilder.Build(counter.look());
            body.transform.SetPositionAndRotation(on.TransformPoint(counter.stands), on.rotation);
            foreach (HairLocks hair in body.GetComponentsInChildren<HairLocks>()) hair.Restart(); // it remembers where it grew
            foreach (HairStrands hair in body.GetComponentsInChildren<HairStrands>()) hair.Restart();
            spot.body = body;
        }

        void Start()
        {
            var player = FindFirstObjectByType<RoomPlayer>(FindObjectsInactive.Include);
            if (player != null) eyes = player.eyes;
        }

        // Standing there, with an eye on you.
        void Update()
        {
            if (body == null) return;
            float wanted = 0f;
            if (eyes != null && Vector3.Distance(eyes.position, body.neck.position) < LooksUpAt)
            {
                Vector3 way = body.transform.InverseTransformPoint(eyes.position);
                if (way.z > 0f) wanted = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -MostTurn, MostTurn);
            }
            turn = Mathf.Lerp(turn, wanted, 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime));
            body.Pose(0f, 0f, 0f);
            body.hips.localRotation *= Quaternion.Euler(Mathf.Sin(Time.time * 1.6f) * 0.7f, turn * 0.15f, 0f);
            body.neck.localRotation = Quaternion.Euler(0f, turn * 0.85f, 0f) * body.neck.localRotation;
        }

        public override void Use(RoomPlayer player)
        {
            TalkScreen talk = null;
            var pit = FindFirstObjectByType<MoshPit>();
            var guide = new TalkGuide();
            guide.words["cash"] = () => "$" + PlayerSave.Current.cash;
            int cheapest = int.MaxValue;
            foreach (string id in counter.drinks)
            {
                DrinkRules.Drink drink = DrinkRules.Find(id);
                cheapest = Mathf.Min(cheapest, drink.price);
                guide.words["price " + id] = () => "$" + drink.price;
                guide.conditions["can pay " + id] = () => Drinking.CanPay(drink.price);
                guide.actions["buy " + id] = () => Buy(drink);
            }
            guide.conditions["broke"] = () => !Drinking.CanPay(cheapest);
            guide.words["price round"] = () => pit == null ? "" : "$" + Drinking.RoundPrice(pit);
            guide.conditions["can pay round"] = () => pit != null && pit.Crowd.Count > 0 && Drinking.CanPay(Drinking.RoundPrice(pit));
            guide.actions["buy round"] = () =>
            {
                if (!Drinking.BuyRound(pit)) return;
                player.hud.ShowWallet();
                talk.Go("round");
            };
            Bandmate musician = System.Array.Find(Bandmate.CanJoin, one => one.talk == counter.file);
            if (musician != null) Recruiting.Prepare(guide, musician, part => talk.Go(part));
            talk = TalkScreen.Open(player, counter.file, counter.name, body != null ? body.transform : null, guide);
            talk.Go(Meet() ? "hello" : "hello again");

            void Buy(DrinkRules.Drink drink)
            {
                if (!Drinking.Buy(drink)) return;
                player.hud.ShowWallet();
                // It's in your hand while they say something about it. Then you drink it.
                bool lastOne = drink.buzz > 0f && Drinking.WouldBeTooMuch(drink);
                DrinkInHand hand = DrinkInHand.Take(drink);
                talk.Go(lastOne ? "last one" : drink.id, () =>
                {
                    talk.Hide();
                    hand.Sip(() =>
                    {
                        if (Drinking.TooMuch) talk.Close(() => Blackout.Begin(player));
                        else talk.Go(drink.buzz > 0f && PlayerBody.State.buzz >= DrinkRules.WarnedAt ? "careful" : "menu");
                    });
                });
            }
        }

        // True the first time.
        bool Meet()
        {
            DrinkState state = PlayerSave.Current.drinks ??= new DrinkState();
            bool isBarista = counter.file == "Barista", met = isBarista ? state.metBarista : state.metBartender;
            if (isBarista) state.metBarista = true;
            else state.metBartender = true;
            return !met;
        }
    }
}
