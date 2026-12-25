using Shredmancer.Characters;
using Shredmancer.Pit;
using UnityEngine;

namespace Shredmancer.Venue
{
    // Makes the band cheap to draw when you press Play: every player becomes one mesh, like the crowd.
    // They still move the same way.
    public class MergeBodies : MonoBehaviour
    {
        public Transform[] people;

        void Start()
        {
            foreach (Transform person in people)
            {
                PartMerger.Merge(person, person.GetComponentInChildren<WindmillBody>().hips);
                foreach (SkinnedMeshRenderer merged in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                    merged.gameObject.layer = person.gameObject.layer; // so it stays in the stage lights
            }
        }
    }
}
