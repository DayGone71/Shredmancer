using Shredmancer.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Pit
{
    // Number keys to try out what the crowd can do, one thing at a time, with or without a band.
    // Only for testing: take this off the Mosh Pit and nothing else changes.
    //   1 mosh   2 circle pit   3 jump   4 blocking
    //   5 lean on the wall   6 go to the bar   7 chat   8 smoke
    //   C climb on stage   V stage dive   B crowdsurf   N they pick you up
    //   0 everybody calms down
    [RequireComponent(typeof(MoshPit))]
    public class CrowdKeys : MonoBehaviour
    {
        MoshPit pit;

        void Start() => pit = GetComponent<MoshPit>();

        void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || pit.player.Typing || GameMenu.IsOpen) return;

            if (kb.digit1Key.wasPressedThisFrame) Pit(CrowdMove.Mosh, "1. Mosh pit.");
            if (kb.digit2Key.wasPressedThisFrame) Pit(CrowdMove.CirclePit, "2. Circle pit. Get in there and hold Shift.");
            if (kb.digit3Key.wasPressedThisFrame) Pit(CrowdMove.Jump, "3. Everybody jump. You too: Space.");
            if (kb.digit4Key.wasPressedThisFrame)
            {
                Pit(CrowdMove.Mosh, "4. Blocking. They all come for you: hold the right mouse button. They block too.");
                pit.BlockDrill = true;
            }
            if (kb.digit5Key.wasPressedThisFrame) Somebody(CrowdMove.LeanOnWall, "5. Somebody goes to hold up the wall.", "There's no wall left.");
            if (kb.digit6Key.wasPressedThisFrame) Somebody(CrowdMove.HangAtBar, "6. Somebody's off to the bar.", "The bar is full.");
            if (kb.digit7Key.wasPressedThisFrame) Somebody(CrowdMove.Chat, "7. Somebody goes over for a chat.", "Everybody's talking already.");
            if (kb.digit8Key.wasPressedThisFrame) Somebody(CrowdMove.Smoke, "8. Somebody needs a smoke.", "No more room for smokers.");
            if (kb.cKey.wasPressedThisFrame) Somebody(CrowdMove.ClimbStage, "C. Somebody climbs on stage.", "Not now, the stage is full.");
            if (kb.vKey.wasPressedThisFrame) Somebody(CrowdMove.StageDive, "V. Somebody's going to dive.", "Not now, the stage is full.");
            if (kb.bKey.wasPressedThisFrame) Somebody(CrowdMove.Crowdsurf, "B. Up they go.", "Nobody wants to right now.");
            if (kb.nKey.wasPressedThisFrame && !pit.player.AskForLift()) pit.player.Say("Get on the floor with the others first.");
            if (kb.digit0Key.wasPressedThisFrame) Pit(CrowdMove.Watch, "0. Everybody calms down.");
        }

        void Pit(CrowdMove move, string line)
        {
            pit.StartPit(move);
            pit.player.Say(line);
        }

        void Somebody(CrowdMove move, string line, string full) => pit.player.Say(pit.SendSomebody(move) != null ? line : full);
    }
}
