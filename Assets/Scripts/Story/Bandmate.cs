using System;
using System.Collections.Generic;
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
        public const string Vocals = "Vocals"; // not one of Instruments: what singers do isn't in the song's tracks. See Gig/SongVocals

        public string name;
        public string plays; // one of Instruments, or Vocals. Somebody who can switch only needs another word here
        public Func<(WindmillBody body, MonoBehaviour idle)> find; // idle moves them while they don't play. Nulls when they aren't here

        // Only for who can join:
        public string id, fullName, talk; // talk: their file in StreamingAssets/Talk

        // Sledge, and Sammie who was in his band already.
        static readonly Bandmate[] FromTheStart =
        {
            new Bandmate { name = "Sledge", plays = Instruments.Guitar, find = FindSledge },
            new Bandmate { name = "Sammie", plays = Instruments.Bass, find = FindSammie },
        };

        // Who you can ask, once you're in the band. To add somebody: a line here, the words in their Talk file (see Recruiting),
        // their hours in Days/Routines, and a body at the unit (Editor/CustomerFactory, PutRecruits).
        public static readonly Bandmate[] CanJoin =
        {
            Recruit("vargoth", "Vargoth", "Vargoth Nocturne", "Vargoth", Instruments.Drums),
            Recruit("leo", "Leo", "Leo Pitt", "Leo", Vocals),
            Recruit("lizzy", "Lizzy", "Lizzy Sparks", "Barista", Vocals),
        };

        public static IEnumerable<Bandmate> All => FromTheStart.Concat(CanJoin.Where(MyBand.Has));

        public static Bandmate Find(string id) => Array.Find(CanJoin, one => one.id == id);

        static Bandmate Recruit(string id, string name, string fullName, string talk, string plays) =>
            new Bandmate { id = id, name = name, fullName = fullName, talk = talk, plays = plays, find = () => FindRecruit(id) };

        static (WindmillBody, MonoBehaviour) FindRecruit(string id)
        {
            BandmateSpot spot = UnityEngine.Object.FindObjectsByType<BandmateSpot>(FindObjectsSortMode.None).FirstOrDefault(one => one.id == id);
            return spot == null ? (null, null) : (spot.body, spot);
        }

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
