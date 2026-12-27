using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Pit
{
    // Fills the club with random people from the character creator: new ones every visit.
    public class PeopleCast : PitCast
    {
        public PitCast spare; // used as long as the box of person parts is missing

        public override WindmillBody Make(int number) =>
            !PersonBuilder.Ready ? spare.Make(number) : PeopleAhead.Take(gameObject.scene.name, number) ?? Somebody();

        public static WindmillBody Somebody() => PersonBuilder.Build(PersonRecipe.Random(Random.Range(0, int.MaxValue)), crowd: true);

        // Bar Guy: the one person who's the same every night. A grey mane and a beard, half-closed eyes, and
        // a denim vest older than most of the crowd.
        public override WindmillBody MakeBarGuy()
        {
            if (!PersonBuilder.Ready) return null;
            PersonRecipe guy = PersonRecipe.Random(BarGuySeed);
            guy.name = "Bar Guy";
            guy.height = 1.2f;
            guy.belly = 0.35f;
            guy.bust = 0f;
            guy.waist = guy.hips = guy.torso = guy.shoulders = guy.legLength = guy.neck = guy.head = 1.05f;
            guy.arms = guy.legs = 1f;
            guy.skin = new Color(0.74f, 0.53f, 0.41f);
            guy.eyeColour = new Color(0.30f, 0.45f, 0.55f);
            guy.eyes = 2;
            guy.brows = 3;
            guy.nose = 5;
            guy.mouth = 0;
            guy.paint = -1;
            guy.hair.roots = new Color(0.42f, 0.41f, 0.40f);
            guy.hair.tips = new Color(0.74f, 0.73f, 0.70f);
            guy.shirt = 9;
            guy.jacket = 0;
            guy.trousers = 0;
            guy.cut = PersonRecipe.Cut.TShirt;
            guy.legwear = PersonRecipe.Legwear.Trousers;
            guy.shoes = PersonRecipe.Shoes.BrownBoots;
            guy.bulletBelt = guy.gauntlets = guy.choker = false;
            guy.earrings = true;
            guy.bangles = 0;
            return PersonBuilder.Build(guy);
        }

        const int BarGuySeed = 65; // only his hair and beard come from this

        // These people know their own size. A bit lighter than they look, or nobody would fly.
        public override float MassOf(WindmillBody body)
        {
            var person = body.GetComponent<Person>();
            return person != null ? Mathf.Clamp(person.mass * 0.8f, 42f, 160f) : spare.MassOf(body);
        }

        public override float RadiusOf(WindmillBody body)
        {
            var person = body.GetComponent<Person>();
            return person != null ? Mathf.Clamp(person.radius, 0.21f, 0.42f) : spare.RadiusOf(body);
        }
    }
}
