using Shredmancer.Bodies;
using Shredmancer.Days;
using Shredmancer.Pit;
using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.Drinks
{
    // The one way to buy a drink, for you or for everybody. Whoever sells them uses this.
    public static class Drinking
    {
        static DrinkState State => PlayerSave.Current.drinks ??= new DrinkState();

        public static bool CanPay(int price) => PlayerSave.Current.cash >= price;

        // False if you can't pay for it. It isn't in you yet: DrinkInHand does that, with the last gulp.
        public static bool Buy(DrinkRules.Drink drink)
        {
            if (!CanPay(drink.price)) return false;
            PlayerSave.Current.cash -= drink.price;
            PlayerSave.Current.Save();
            return true;
        }

        // What it does to you. Drinking too much isn't checked here: see TooMuch.
        public static void Drink(DrinkRules.Drink drink)
        {
            using BodyLog.Scope log = BodyLog.During(char.ToUpperInvariant(drink.id[0]) + drink.id.Substring(1));
            if (drink.buzz > 0f) PlayerBody.Drink(drink.buzz);
            TooMuch = PlayerBody.State.buzz >= DrinkRules.BlackoutAt;
            if (drink.fills > 0f) PlayerBody.Eat(drink.fills, PlayerBody.State.foodQuality);
            if (drink.breath > 0f) PlayerBody.CatchBreath(drink.breath);
            if (drink.energy > 0f) PlayerBody.Coffee(drink.energy, drink.wired, drink.jitters);
            DayClock.Pass(drink.hours);
        }

        public static bool WouldBeTooMuch(DrinkRules.Drink drink) => PlayerBody.State.buzz + drink.buzz >= DrinkRules.BlackoutAt;
        // Whether the last one was one too many. It's decided as it goes down: a moment later some of it has worn off.
        public static bool TooMuch { get; private set; }

        // ---------- A round for everybody ----------

        public static bool IsRowdy(string scene) => State.rowdy > 0f && State.rowdyIn == scene && DayClock.Now < State.rowdyUntil;
        public static float RowdyIn(string scene) => IsRowdy(scene) ? State.rowdy : 0f;

        public static int RoundPrice(MoshPit pit) => DrinkRules.RoundPrice(pit.Crowd.Count);

        public static bool BuyRound(MoshPit pit)
        {
            int price = RoundPrice(pit);
            if (!CanPay(price)) return false;
            PlayerSave.Current.cash -= price;
            GiveRound(pit);
            return true;
        }

        public static void GiveRound(MoshPit pit)
        {
            string scene = pit.gameObject.scene.name;
            State.rowdy = Mathf.Min(1f, RowdyIn(scene) + DrinkRules.RoundMakesRowdy);
            State.rowdyIn = scene;
            State.rowdyUntil = DayRules.Next(DayClock.Now, DrinkRules.RowdyUntil);
            pit.EverybodyDrinks(DrinkRules.RoundMakesDrunk);
            pit.Rowdy = State.rowdy;
            PlayerSave.Current.Save();
        }
    }
}
