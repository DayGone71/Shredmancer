using System;
using System.Linq;
using Shredmancer.Characters;
using Shredmancer.Hustle;
using Shredmancer.Store;
using Shredmancer.Tab;
using UnityEngine;

namespace Shredmancer.Story
{
    // Somebody in the band besides you. Who's at the unit when is in Days/Routines.
    public class Bandmate
    {
        public string name;
        public string plays; // one of Instruments. Somebody who can switch only needs another word here
        public Func<(WindmillBody body, MonoBehaviour idle)> find; // idle moves them while they don't play. Nulls when they aren't here

        // For now Sledge, and Sammie who was in his band already. Add whoever joins. Somebody on drums or vocals also
        // needs something in Gig/BandPractice that moves them.
        public static readonly Bandmate[] All =
        {
            new Bandmate { name = "Sledge", plays = Instruments.Guitar, find = FindSledge },
            new Bandmate { name = "Sammie", plays = Instruments.Bass, find = FindSammie },
        };

        static (WindmillBody, MonoBehaviour) FindSledge()
        {
            BuyerSpot sledge = UnityEngine.Object.FindObjectsByType<BuyerSpot>(FindObjectsSortMode.None).FirstOrDefault(one => one.customer == "sledge");
            return sledge == null || sledge.Marker != SledgeTalk.Unit ? (null, null) : (sledge.body, sledge.body.GetComponent<Lounger>());
        }

        static (WindmillBody, MonoBehaviour) FindSammie()
        {
            var sammie = UnityEngine.Object.FindFirstObjectByType<SammieSpot>();
            return sammie == null ? (null, null) : (sammie.body, sammie);
        }
    }
}
