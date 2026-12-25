using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.Pit
{
    // Lies on top of everybody on the floor: E pulls them up.
    // Getting up somebody else's victim earns respect. Getting up your own is just manners.
    public class HelpSpot : RoomSpot
    {
        const int MostRepPerVisit = 5; // or you'd stand here all night
        static int repThisVisit;

        PitMosher person;

        public static void Make(PitMosher person, Transform parent)
        {
            var spot = new GameObject("Help " + person.name).AddComponent<HelpSpot>();
            spot.transform.SetParent(parent, false);
            spot.person = person;
            spot.prompt = "help them up";
            spot.boxCentre = spot.boxSize = Vector3.zero;
            repThisVisit = 0;
        }

        void LateUpdate()
        {
            transform.position = person.Middle;
            boxSize = person.NeedsHand ? new Vector3(1.1f, 0.9f, 1.1f) : Vector3.zero;
        }

        public override void Use(RoomPlayer player)
        {
            var you = player.GetComponent<PitPlayer>();
            if (!person.NeedsHand || you.IsDown) return;
            person.PullUp(you);
            you.ReachOut();

            if (person.flooredBy == you)
            {
                player.hud.Say("You put them there. Getting them up is just manners.");
                return;
            }
            if (repThisVisit >= MostRepPerVisit) return;
            repThisVisit++;
            PlayerSave save = PlayerSave.Current;
            save.rep++;
            save.Save();
            player.hud.ShowWallet();
            player.hud.Say("They nod at you. That's worth something here.   +1 rep");
        }
    }
}
