using Shredmancer.Characters;
using Shredmancer.Days;
using Shredmancer.Windmill;
using UnityEngine;

namespace Shredmancer.Room
{
    // Switches between walking around the room and duelling Vargoth in it.
    public class RoomDuel : MonoBehaviour
    {
        public WindmillGame game;
        public RoomShow show;
        public RoomPlayer player;
        public VargothSpot vargoth;

        [Header("Only there during a duel")]
        public GameObject duelHud;
        public GameObject duelCamera;
        public WindmillBody fighter; // stands in for you, see PlayerFighter

        [Header("Paused during a duel, like the props' own flicker")]
        public Behaviour[] paused;

        int lastResult;
        bool finishedOne;

        public void Begin(string riff)
        {
            finishedOne = false;
            Switch(true);
            foreach (HairLocks hair in fighter.GetComponentsInChildren<HairLocks>()) hair.Restart();
            game.StartVisit(riff, Pay, End);
            PlayerFighter.Fit(duelCamera.GetComponent<Camera>(), fighter);
        }

        // Returns the line about money for the results. result: above 0 = you won, 0 = dead heat.
        string Pay(int result, int rankLevel)
        {
            finishedOne = true;
            lastResult = result;
            PlayerSave save = PlayerSave.Current;
            string line = "No pay this time";
            if (result > 0)
            {
                (int cash, int rep) = DuelReward.For(rankLevel);
                save.cash += cash;
                save.rep += rep;
                save.duelsWon++;
                line = $"+${cash}    +{rep} rep";
            }
            else if (result < 0) save.duelsLost++;
            save.Save();
            return line;
        }

        void End(string riff)
        {
            PlayerSave.Current.RememberRiff(riff);
            show.Rest();
            Switch(false);
            player.hud.ShowWallet();
            if (!finishedOne) return;
            DayClock.Pass(DayRules.DuelHours);
            using (Bodies.BodyLog.During("A windmill duel")) Bodies.PlayerBody.Tire(Bodies.BodyRules.DuelCosts);
            vargoth.ReactTo(lastResult);
        }

        void Switch(bool duelling)
        {
            // One camera (and pair of ears) has to go before the other comes.
            player.gameObject.SetActive(!duelling);
            player.hud.gameObject.SetActive(!duelling);
            duelCamera.SetActive(duelling);
            duelHud.SetActive(duelling);
            fighter.gameObject.SetActive(duelling);
            vargoth.enabled = !duelling; // the game moves them now
            game.enabled = duelling;
            foreach (Behaviour behaviour in paused) behaviour.enabled = !duelling;
        }
    }
}
