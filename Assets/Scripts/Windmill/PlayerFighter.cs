using System.Collections.Generic;
using Shredmancer.Bodies;
using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Windmill
{
    // You in a duel: the character you saved in the creator, with the body you've trained and the bruises you've got.
    // The scenes have Chad standing where you go. He only stays if you haven't saved anybody yet.
    public class PlayerFighter : MonoBehaviour
    {
        const float WidestView = 78f; // degrees

        List<Material> marks;

        // Null when there's no saved character, or no parts to make one from.
        public static WindmillBody Build(Transform place, int layer)
        {
            PersonRecipe saved = PersonBuilder.Ready ? CharacterCreator.Saved() : null;
            if (saved == null) return null;

            PersonRecipe recipe = BodyLooks.Trained(saved);
            WindmillBody you = PersonBuilder.Build(recipe);
            you.gameObject.AddComponent<PlayerFighter>().marks = BodyLooks.Mark(you, recipe.skin);
            you.transform.SetPositionAndRotation(place.position, place.rotation);
            foreach (Transform part in you.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = layer; // some lights only reach some layers
            you.Pose(0f, 0f, 0f);
            foreach (HairStrands hair in you.GetComponentsInChildren<HairStrands>()) hair.Restart(); // you were moved here in one go
            return you;
        }

        // Puts you where the stand-in is. You become part of them, so whoever shows or hides them does it to you.
        // Call it again for the next duel: you may have changed since. Returns whoever fights now.
        public static WindmillBody Replace(WindmillBody standIn)
        {
            WindmillBody you = Build(standIn.transform, standIn.gameObject.layer);
            if (you == null) return standIn;
            foreach (Transform part in standIn.transform)
            {
                part.gameObject.SetActive(false);
                if (part.GetComponent<PlayerFighter>() != null) Destroy(part.gameObject); // you, from last time
            }
            standIn.transform.localScale = Vector3.one; // nothing of the stand-in shows any more, and hair measures itself by your own size
            you.transform.SetParent(standIn.transform, true);
            return you;
        }

        // Tall characters need a wider view, or their head is off the screen.
        public static void Fit(Camera view, WindmillBody standIn)
        {
            var you = standIn.GetComponentInChildren<PlayerFighter>();
            if (you == null) return;
            Vector3 top = you.transform.position + Vector3.up * (you.GetComponent<Person>().height + 0.15f);
            Vector3 seen = view.transform.InverseTransformPoint(top);
            float needed = 2f * Mathf.Atan2(seen.y, seen.z) * Mathf.Rad2Deg;
            view.fieldOfView = Mathf.Clamp(needed, view.fieldOfView, Mathf.Max(view.fieldOfView, WidestView));
        }

        void OnDestroy()
        {
            if (marks == null) return;
            foreach (Material mark in marks) Destroy(mark);
        }
    }
}
