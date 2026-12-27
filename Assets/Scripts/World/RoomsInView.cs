using System;
using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.World
{
    // For a building with many rooms: only the rooms you could see from where you are get drawn and lit.
    // Every room's things are on their own layer, and its lamps only shine on that layer, so light doesn't
    // go through walls and no lamp works harder than it has to.
    // Floors and walls you can bump into aren't part of this. They're always there.
    public class RoomsInView : MonoBehaviour
    {
        [Serializable]
        public class Place
        {
            public string name;
            public GameObject look;   // everything you see in it, with its lamps
            public Bounds[] inside;   // where you have to be to be in it
            public int[] sees;        // the other rooms you can see from here
            public int layer;
        }

        public Place[] places;
        public Transform[] walkers;   // people who go from room to room, and need the light of the room they're in

        Transform eyes;
        int current = -1;
        int[] walkerPlace;

        void Start()
        {
            var player = FindFirstObjectByType<RoomPlayer>();
            eyes = player != null ? player.eyes : null;
            walkerPlace = new int[walkers.Length];
            for (int i = 0; i < walkers.Length; i++) walkerPlace[i] = -1;
            LateUpdate();
        }

        void LateUpdate()
        {
            for (int i = 0; i < walkers.Length; i++)
            {
                int at = PlaceAt(walkers[i].position + Vector3.up);
                if (at < 0 || at == walkerPlace[i]) continue;
                walkerPlace[i] = at;
                foreach (Transform part in walkers[i].GetComponentsInChildren<Transform>(true)) part.gameObject.layer = places[at].layer;
            }

            int now = eyes == null ? -1 : PlaceAt(eyes.position);
            if (now < 0 || now == current) return; // in a doorway it stays as it was
            current = now;
            for (int i = 0; i < places.Length; i++)
            {
                bool inView = i == now || Array.IndexOf(places[now].sees, i) >= 0;
                if (places[i].look.activeSelf != inView) places[i].look.SetActive(inView);
            }
        }

        public int PlaceAt(Vector3 point)
        {
            for (int i = 0; i < places.Length; i++)
                foreach (Bounds box in places[i].inside)
                    if (box.Contains(point)) return i;
            return -1;
        }
    }
}
