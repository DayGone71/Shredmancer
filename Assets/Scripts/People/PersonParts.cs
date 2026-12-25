using System;
using UnityEngine;

namespace Shredmancer.Characters
{
    // The box of parts that people are made from. The menu item Shredmancer > Scenes > Create Character Creator Scene
    // fills it in. To add a shirt or a nose, add its picture there and it shows up in the creator and in crowds.
    public class PersonParts : ScriptableObject
    {
        public const string Place = "Person Parts"; // in a Resources folder

        [Serializable]
        public class Choice
        {
            public string name;
            public Texture2D picture;
            public Texture2D lines; // eyes only: lids and lashes
            public Color plain;     // clothes only: the colour of the sleeves
            public bool sleeves;    // jackets only
        }

        [Header("Face")]
        public Texture2D skinGrain;
        public Texture2D hairStrands;
        public Choice[] eyes, brows, noses, paints;
        public MouthSet[] mouths;
        public string[] mouthNames;

        [Header("Clothes")]
        public Choice[] shirts;
        public Choice[] jackets;
        public Choice[] trousers;
        public Texture2D skirt;

        [Header("Meshes and materials")]
        public Mesh head;
        public Mesh mouthPatch, eyePatch, spike, ring;
        public Material cloth;      // copied and coloured for each person
        public Material faceCutout; // the same, with holes for the eyes
        public Material mouth, eye, metal;

        static PersonParts loaded;

        // Null until the menu item has been used once.
        public static PersonParts Loaded => loaded != null ? loaded : loaded = Resources.Load<PersonParts>(Place);
    }
}
