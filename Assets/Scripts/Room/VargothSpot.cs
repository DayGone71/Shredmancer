using Shredmancer.Characters;
using Shredmancer.Story;
using Shredmancer.Talk;
using Shredmancer.Windmill;
using UnityEngine;

namespace Shredmancer.Room
{
    // Vargoth: duel them to a riff, or ask them for a drum part. What they say while you talk is in
    // StreamingAssets/Talk/Vargoth.txt.
    public class VargothSpot : RoomSpot
    {
        public WindmillBody body;
        public RoomDuel duel;

        [Header("What they say")]
        [TextArea] public string greeting = "You smell of fryer oil. Choose a riff.";
        [TextArea] public string afterYouWin = "Take the money. The goat saw everything.";
        [TextArea] public string afterYouLose = "You have a beginner's neck. Return when it hurts.";
        [TextArea] public string afterDeadHeat = "Nobody won. How cold. How perfect.";

        [Header("Idle head roll")]
        public float rollsPerSecond = 0.08f;
        [Range(0f, 1f)] public float rollSize = 0.12f;

        bool hasSpoken;

        // result: above 0 = the player won, 0 = dead heat.
        public void ReactTo(int result)
        {
            hasSpoken = true;
            duel.player.hud.Say(result > 0 ? afterYouWin : result < 0 ? afterYouLose : afterDeadHeat);
        }

        void Update() => body.Pose(Time.time * rollsPerSecond, rollSize, 0f);

        public override void LookedAt(RoomPlayer player)
        {
            if (hasSpoken) return;
            hasSpoken = true;
            player.hud.Say(greeting);
        }

        DrumTalk drums;

        void Start() => prompt = "talk to " + Music.Bandmate.Vargoth.name;

        public override void Use(RoomPlayer player)
        {
            hasSpoken = true;
            if (drums == null) drums = DrumTalk.Create();
            TalkScreen talk = null;
            var guide = new TalkGuide();
            guide.actions["duel"] = () => talk.Close(() => player.hud.Panel.AskWhichRiff(PlayerSave.Current.lastRiff, duel.Begin, WindmillGame.MetronomeOnly));
            guide.actions["drums"] = () => drums.Begin(talk, player, Music.Bandmate.Vargoth);
            guide.conditions["at home"] = () => true;
            guide.words["candle"] = () => "candle";
            guide.words["riff"] = () => drums.RiffName;
            guide.words["part"] = () => drums.KeptName;
            Recruiting.Prepare(guide, Story.Bandmate.Find("vargoth"), part => talk.Go(part));
            talk = TalkScreen.Open(player, "Vargoth", Music.Bandmate.Vargoth.name, body.transform, guide);
            talk.Go("menu");
        }
    }
}
