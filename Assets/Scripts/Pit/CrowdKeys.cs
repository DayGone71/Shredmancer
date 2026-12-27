using Shredmancer.Room;
using Shredmancer.World;
using UnityEngine;

namespace Shredmancer.Pit
{
    // Codes to try out what the crowd can do, one thing at a time, with or without a band. They're pages in
    // the notepad (N): hold Right Alt and press a number to do that line of the page it's turned to.
    // Only for testing: take this off the Mosh Pit and nothing else changes.
    [RequireComponent(typeof(MoshPit))]
    public class CrowdKeys : MonoBehaviour
    {
        MoshPit pit;

        void Start()
        {
            pit = GetComponent<MoshPit>();
            PitPlayer you = pit.player;

            DevKeys.NewPage(this, "The pit")
                .Add(1, "mosh", () => Pit(CrowdMove.Mosh, "Mosh pit."))
                .Add(2, "circle pit", () => Pit(CrowdMove.CirclePit, "Circle pit. Get in there and hold Shift."))
                .Add(3, "everybody jumps", () => Pit(CrowdMove.Jump, "Everybody jump. You too: Space."))
                .Add(4, "they all come for me", () =>
                {
                    Pit(CrowdMove.Mosh, "Blocking. They all come for you: hold one mouse button for a shoulder, both for the full block. They block too.");
                    pit.BlockDrill = true;
                })
                .Add(5, "one leans on the wall", () => Somebody(CrowdMove.LeanOnWall, "Somebody goes to hold up the wall.", "There's no wall left."))
                .Add(6, "one goes to the bar", () => Somebody(CrowdMove.HangAtBar, "Somebody's off to the bar.", "The bar is full."))
                .Add(7, "one has a chat", () => Somebody(CrowdMove.Chat, "Somebody goes over for a chat.", "Everybody's talking already."))
                .Add(8, "one has a smoke", () => Somebody(CrowdMove.Smoke, "Somebody needs a smoke.", "No more room for smokers."))
                .Add(9, "trip me", () => you.Trip(true))
                .Add(0, "everybody calms down", () => Pit(CrowdMove.Watch, "Everybody calms down."));

            DevKeys.NewPage(this, "Stage + surfing")
                .Add(1, "one climbs on stage", () => Somebody(CrowdMove.ClimbStage, "Somebody climbs on stage.", "Not now, the stage is full."))
                .Add(2, "stage dive", () => Somebody(CrowdMove.StageDive, "Somebody's going to dive.", "Not now, the stage is full."))
                .Add(3, "one goes crowdsurfing", () => Somebody(CrowdMove.Crowdsurf, "Up they go.", "Nobody wants to right now."))
                .Add(4, "they pick me up", () => { if (!you.AskForLift()) you.Say("Get on the floor with the others first."); })
                .Add(5, "pass one over to me", () => you.Say(pit.SendOver() ? "Somebody's coming your way. Hands up." : "Nobody close enough. Stand where it's crowded."));

            DevKeys.NewPage(this, "The people")
                .Add(1, "heads: next move", NextHeads)
                .Add(2, "packed / spread out", NextRoom)
                .Add(3, "faces: next one", NextFaces)
                .Add(4, "say something", Talk)
                .Add(5, "ten more come in", () => you.Say(pit.Arrive(10) > 0 ? "More people coming in." : "It's full."))
                .Add(6, "ten go home", SendSomeAway)
                .Add(7, "adrenaline view on/off", () =>
                {
                    Adrenaline.Wanted = !Adrenaline.Wanted;
                    you.Say("Adrenaline view " + (Adrenaline.Wanted ? "on." : "off."));
                });
        }

        int heads, room, faces;

        void NextHeads()
        {
            heads = (heads + 1) % 5;
            pit.AllHeads = heads == 0 ? (HeadMove?)null : heads == 4 ? HeadMove.Still : (HeadMove)heads;
            pit.AllSway = heads == 4 ? 1f : (float?)null;
            pit.player.Say(new[] { "Heads are up to them again.", "Everybody bobs.", "Everybody bangs their head.", "Everybody windmills.", "Everybody sways." }[heads] + (pit.Playing ? "" : " As soon as there's music."));
        }

        void NextRoom()
        {
            room = (room + 1) % 3;
            pit.AllElbowRoom = room == 0 ? (float?)null : room == 1 ? 0f : 1f;
            pit.player.Say(new[] { "They stand where they like again.", "They pack in tight.", "They spread out." }[room]);
        }

        void NextFaces()
        {
            faces = (faces + 1) % 6; // the first one means up to them: Plain is hard to see
            pit.AllLooks = faces == 0 ? (CrowdLook?)null : (CrowdLook)faces;
            pit.player.Say("Faces: " + (faces == 0 ? "up to them again." : new[] { "", "focused.", "a subtle smile.", "eyes closed.", "stoked.", "bored." }[faces]));
        }

        void Talk()
        {
            PitMosher somebody = pit.Nearest(pit.player.transform.position + pit.player.transform.forward * 2.5f, 5f, person => !person.IsDown);
            if (somebody == null || !somebody.Say(CrowdHabits.Line())) pit.player.Say("Nobody close enough to hear.");
        }

        void SendSomeAway()
        {
            int gone = 0;
            for (int i = pit.Crowd.Count - 1; i >= 0 && gone < 10; i--)
                if (pit.Leave(pit.Crowd[i])) gone++;
            pit.player.Say(gone > 0 ? "Some have had enough." : "Everybody's staying.");
        }

        void Pit(CrowdMove move, string line)
        {
            pit.StartPit(move);
            pit.player.Say(line);
        }

        void Somebody(CrowdMove move, string line, string full) => pit.player.Say(pit.SendSomebody(move) != null ? line : full);
    }
}
