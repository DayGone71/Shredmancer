using Shredmancer.Characters;
using Shredmancer.Venue;
using UnityEngine;
using static Shredmancer.EditorTools.PracticeRoomKit;

namespace Shredmancer.EditorTools
{
    // Puts the five on the stage. To move somebody, change their line. +X is the left side as the crowd sees it.
    public static class VenueBand
    {
        const float Deck = VenueSetup.StageHeight;

        public static void Place(Transform venue, BandShow band)
        {
            Transform stage = Group("Band", venue, Vector3.zero);
            Guitarist chad = BandFactory.Chad(), ether = BandFactory.Ether(), mike = BandFactory.Mike();
            Drummer vargoth = BandFactory.Vargoth();
            Singer ravah = BandFactory.Ravah();

            // Nobody stands right in front of the drums, or you'd never see Vargoth.
            Stand(stage, ether, new Vector3(3.0f, Deck, -2.7f), -8f);
            Stand(stage, ravah, new Vector3(1.2f, Deck, -1.6f), -4f);
            Stand(stage, chad, new Vector3(-1.2f, Deck, -1.95f), 5f);
            Stand(stage, mike, new Vector3(-3.0f, Deck, -3.0f), 10f); // dependable, not out front
            Stand(stage, vargoth, VenueStage.Riser + Vector3.up * VenueStage.RiserHeight, 0f);

            band.guitarists = new[] { chad, ether, mike };
            band.drummer = vargoth;
            band.singer = ravah;

            // The candles on the bass drums have flames of their own. This is the light they give.
            Flicker(Lamp("Drum candle light", vargoth.transform, new Vector3(0f, 0.95f, 0.95f), new Color(1f, 0.55f, 0.2f), 1f, 2.2f), null, 0.35f, 5f);

            // Hair remembers where it grew, so it has to grow again here.
            foreach (HairLocks hair in stage.GetComponentsInChildren<HairLocks>()) hair.Restart();
            foreach (HairTail tail in stage.GetComponentsInChildren<HairTail>()) tail.Restart();
        }

        static void Stand(Transform stage, Component who, Vector3 position, float turn)
        {
            who.transform.SetParent(stage, false);
            who.transform.localPosition = position;
            who.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            var solid = who.gameObject.AddComponent<CapsuleCollider>(); // so you can't walk through them
            solid.height = 1.9f;
            solid.radius = 0.32f;
            solid.center = new Vector3(0f, 0.95f, 0f);
        }
    }
}
