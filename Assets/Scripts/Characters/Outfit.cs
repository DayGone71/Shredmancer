using UnityEngine;

namespace Shredmancer.Characters
{
    // Everything a character can wear on top of the basic body. Leave anything empty to go without.
    // The meshes come from OutfitMeshes, which cuts them to fit the character's BodyShape.
    public class Outfit
    {
        // Clothes
        public Mesh garmentMesh, skirtMesh, wingsMesh;
        public Material garment, bust, skirt, wings, gloves, shins;
        public float heel;               // metres
        public bool stiletto;            // a thin heel; otherwise a thick platform sole

        // Jewellery
        public Mesh ringMesh;
        public Material metal, gem;
        public int bangles;              // on each arm
        public float earrings;           // metres across
        public bool lipRing;
        public bool invertedAnkh;
        public bool tridentEarring;      // just the one, on the right
        public int skulls;               // on chains around the skirt
        public Material bone, sockets;
        public bool cupPendant;          // a little cup, filled with the gem material
        public bool browGem;

        // Hair
        public Material hair;
        public Mesh hornMesh, bangsMesh, spadeMesh;
        public float ponytail;           // metres; ends in a spade when there is a spadeMesh
        public float frontStrands;       // metres; at the temples
        public Material leftStrand, rightStrand; // empty = no strand on that side

        // How they stand
        public float standingFeet = 0.16f, wideFeet = 0.34f, hipCock;
        public bool handOnHip;
    }
}
