using Shredmancer.Characters;
using Shredmancer.Room;
using Shredmancer.Windmill;
using UnityEngine;

namespace Shredmancer.Store
{
    // The windmill game against the painted wall in the basement, alone, for as long as you like.
    // The lights and smoke are whatever the desks say. No pay and no rep: it's for practising and for looking.
    public class WindmillWall : RoomSpot
    {
        public WindmillGame game;
        public AvRig rig;

        [Header("Only there while you're at it")]
        public GameObject gameHud;
        public GameObject view;
        public WindmillBody fighter; // stands in for you, see PlayerFighter

        RoomPlayer player;

        public override void Use(RoomPlayer who)
        {
            player = who;
            rig.StopSound();
            Switch(true);
            foreach (HairLocks hair in fighter.GetComponentsInChildren<HairLocks>()) hair.Restart();
            string riff = PlayerSave.Current.lastRiff;
            game.StartVisit(string.IsNullOrEmpty(riff) ? WindmillGame.MetronomeOnly : riff, null, Leave, true);
            PlayerFighter.Fit(view.GetComponent<Camera>(), fighter);
        }

        void Leave(string riff)
        {
            PlayerSave.Current.RememberRiff(riff);
            Switch(false);
            player.hud.ShowWallet();
        }

        void Switch(bool on)
        {
            // One camera (and pair of ears) has to go before the other comes.
            player.gameObject.SetActive(!on);
            player.hud.gameObject.SetActive(!on);
            view.SetActive(on);
            gameHud.SetActive(on);
            fighter.gameObject.SetActive(on);
            game.enabled = on;
        }
    }
}
