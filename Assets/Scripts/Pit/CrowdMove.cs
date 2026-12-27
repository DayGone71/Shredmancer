using UnityEngine;

namespace Shredmancer.Pit
{
    // Everything somebody in the crowd can be told to do. Tell one person with MoshPit.Send, or the
    // whole pit with MoshPit.StartPit.
    public enum CrowdMove
    {
        Watch, Mosh, CirclePit, Jump,          // on the floor, with the band
        LeanOnWall, HangAtBar, Chat, Smoke,    // away from it all, in a CrowdSpot
        ClimbStage, StageDive, Crowdsurf,      // off the floor. They come back down by themselves
        Leave,                                 // through the door. See MoshPit.Leave
    }

    // Somewhere to hang around: a bit of wall, a place at the bar, or a place in a circle of friends.
    // The scene builder makes these.
    [System.Serializable]
    public class CrowdSpot
    {
        public CrowdMove move;
        public Vector3 place;  // the wall, the edge of the counter, or where to stand
        public float facing;   // degrees
        public int group;      // people chatting with each other have the same number
        [System.NonSerialized] public PitPerson taken;

        // Big people need to stand a bit further away from the furniture.
        public Vector3 StandAt(float belly, float size)
        {
            Vector3 forward = Quaternion.Euler(0f, facing, 0f) * Vector3.forward;
            switch (move)
            {
                case CrowdMove.LeanOnWall: return place + forward * (0.38f * size);
                case CrowdMove.HangAtBar: return place - forward * (0.24f * size + belly);
                default: return place;
            }
        }
    }
}
