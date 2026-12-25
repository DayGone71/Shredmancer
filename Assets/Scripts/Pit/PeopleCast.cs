using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Pit
{
    // Fills the club with random people from the character creator: new ones every visit.
    public class PeopleCast : PitCast
    {
        public PitCast spare; // used as long as the box of person parts is missing

        public override WindmillBody Make(int number) =>
            PersonBuilder.Ready ? PersonBuilder.Build(PersonRecipe.Random(Random.Range(0, int.MaxValue)), crowd: true) : spare.Make(number);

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
