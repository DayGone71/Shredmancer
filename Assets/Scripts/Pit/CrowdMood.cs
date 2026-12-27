using System.Collections.Generic;
using UnityEngine;

namespace Shredmancer.Pit
{
    // Three stages of the same thing.
    public enum HeadMove { Still, Bob, Bang, Windmill }

    public enum CrowdLook { Plain, Focused, Smile, EyesClosed, Stoked, Bored }

    // How somebody in the crowd feels about the music, in numbers. Whoever knows about music fills these in
    // (see MoshPit.Directed), as often as they like. PitMosher eases into it, everybody at their own pace.
    public class CrowdMood
    {
        public HeadMove head = HeadMove.Bob;
        public float timing = 0.8f;    // 1 = right on the beat, 0 = lost
        public float reach = 0.4f;     // how far and how hard, within that stage
        public float sway;             // side to side, for those who are really into it
        public float closeness = 0.5f; // 0 = the back of the room, 1 = against the stage
        public float elbowRoom = 0.5f; // 0 = packed tight, 1 = lots of space
        public CrowdLook look;
    }

    // Where a head and a body are right now, in degrees.
    public struct CrowdMotion
    {
        public float pitch, roll;   // of the head, on top of the body: forwards, and to the left
        public float bend, lean;    // of everything above the hips, the same way
        public float weight;        // over the left foot, or the right one below 0
    }

    // What people do when nobody directs them: a bit of everything, and more of them when there's music.
    public static class CrowdHabits
    {
        static readonly string[] lines = { "fuck yeah", "nice", "hell yeah", "louder!", "oh, this one", "yes. YES." }; // placeholders

        public static void Decide(PitMosher person, bool music)
        {
            CrowdMood mood = person.Mood;
            float taste = Taste(person.Number, 1), energy = Mathf.Clamp01(Taste(person.Number, 2) + 0.3f * person.Rowdy), nerve = Mathf.Clamp01(Taste(person.Number, 3) + 0.3f * person.Rowdy);
            mood.closeness = Mathf.Lerp(0.25f, 0.95f, nerve);
            mood.elbowRoom = Mathf.Lerp(0.25f, 0.75f, Taste(person.Number, 4));
            mood.timing = Mathf.Lerp(0.55f, 1f, taste) - 0.2f * person.Rowdy;
            mood.reach = Mathf.Clamp01(energy + Random.Range(-0.25f, 0.25f));
            if (!music)
            {
                mood.head = HeadMove.Still;
                mood.sway = 0f;
                mood.look = Random.value < 0.2f ? CrowdLook.Smile : Random.value < 0.15f ? CrowdLook.Bored : CrowdLook.Plain;
                return;
            }
            float going = energy * 0.6f + Random.value * 0.4f;
            mood.head = going < 0.1f ? HeadMove.Still : going < 0.68f ? HeadMove.Bob : going < 0.9f ? HeadMove.Bang : HeadMove.Windmill;
            mood.sway = Taste(person.Number, 5) < 0.12f ? Random.Range(0.5f, 1f) : 0f;
            if (person.IsBarGuy) mood.head = HeadMove.Bob; // he's listening
            float face = Random.value * (person.IsBarGuy ? 0.7f : 1f);
            mood.look = face < 0.35f ? CrowdLook.Focused : face < 0.6f ? CrowdLook.Smile : face < 0.7f ? CrowdLook.EyesClosed : face < 0.77f ? CrowdLook.Stoked : CrowdLook.Plain;
        }

        public static string Line() => lines[Random.Range(0, lines.Length)];

        // The same person always gets the same number from 0 to 1.
        static float Taste(int number, int what) => Mathf.Repeat((number + 1) * 0.618034f * what + what * 0.37f, 1f);
    }

    // The pictures and meshes behind the expressions.
    public static class CrowdFaces
    {
        static readonly Dictionary<(Mesh, float), Mesh> bent = new Dictionary<(Mesh, float), Mesh>();

        public static float Lids(CrowdLook look) => look switch
        {
            CrowdLook.EyesClosed => 1f,
            CrowdLook.Focused => 0.45f,
            CrowdLook.Bored => 0.45f,
            _ => 0f,
        };

        public static float Curl(CrowdLook look) => look == CrowdLook.Smile || look == CrowdLook.EyesClosed ? 1.3f : 0f;

        public static Characters.MouthShape Mouth(CrowdLook look) => look switch
        {
            CrowdLook.Focused => Characters.MouthShape.Closed,
            CrowdLook.Stoked => Characters.MouthShape.Laugh,
            _ => Characters.MouthShape.Rest,
        };

        // The same mouth with its corners up. The picture is bent, so it works for every mouth there is.
        public static Mesh Bent(Mesh mouth, float curl)
        {
            if (curl == 0f || !mouth.isReadable) return mouth;
            if (bent.TryGetValue((mouth, curl), out Mesh mesh) && mesh != null) return mesh;
            Vector2[] uv = mouth.uv;
            for (int i = 0; i < uv.Length; i++)
            {
                float side = uv[i].x - 0.5f;
                uv[i] = new Vector2(0.5f + side * 0.86f, uv[i].y - curl * side * side);
            }
            mesh = new Mesh { name = mouth.name + " curl " + curl, vertices = mouth.vertices, normals = mouth.normals, uv = uv, triangles = mouth.triangles, tangents = mouth.tangents };
            mesh.RecalculateBounds();
            return bent[(mouth, curl)] = mesh;
        }
    }
}
