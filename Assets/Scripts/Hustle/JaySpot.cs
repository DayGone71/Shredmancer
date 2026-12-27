using Shredmancer.Room;
using Shredmancer.Talk;
using Shredmancer.World;

namespace Shredmancer.Hustle
{
    // Uncle Jay on his couch. You ask him for Js here. What he says is in StreamingAssets/Talk/Jay.txt.
    // His quests will start here too.
    public class JaySpot : PersonSpot
    {
        const string Name = "Uncle Jay";

        int taken;

        void Start()
        {
            prompt = "talk to " + Name;
            DevKeys.NewPage(this, "The Js")
                .Add(1, "pockets full", () => Pockets.Fill(HustleRules.MostOnYou))
                .Add(2, "pockets empty", () => Pockets.Fill(0))
                .Add(3, "a new day for all", Pockets.ForgetToday)
                .Add(4, "you never met anybody", Pockets.ForgetEverything);
        }

        public override void Use(RoomPlayer player)
        {
            TalkScreen talk = null;
            var guide = new TalkGuide();
            guide.words["js"] = () => Count(Pockets.Js);
            guide.words["room"] = () => Pockets.Room.ToString();
            guide.words["most"] = () => HustleRules.MostOnYou.ToString();
            guide.words["a day"] = () => HustleRules.JayGivesADay.ToString();
            guide.words["left"] = () => Pockets.JayHasLeft.ToString();
            guide.words["can take"] = () => Pockets.CanTake.ToString();
            guide.words["taken"] = () => Count(taken);
            guide.words["cash"] = () => "$" + PlayerSave.Current.cash;
            guide.conditions["can take"] = () => Pockets.CanTake > 0;
            guide.conditions["can take more"] = () => Pockets.CanTake > 1;
            guide.conditions["pockets full"] = () => Pockets.Room == 0;
            guide.conditions["done today"] = () => Pockets.Room > 0 && Pockets.JayHasLeft == 0;
            guide.conditions["met sledge"] = () => Pockets.HasMet("sledge");
            guide.actions["take one"] = () => Take(1);
            guide.actions["take all"] = () => Take(Pockets.CanTake);
            talk = TalkScreen.Open(player, "Jay", Name, body.transform, guide);
            talk.Go(Pockets.MeetJay() ? "hello" : "hello again");

            void Take(int count)
            {
                taken = Pockets.Take(count);
                talk.Go("taken");
            }
        }

        // Fits in "You have {js}."
        internal static string Count(int js) => js == 0 ? "no Js" : js == 1 ? "1 J" : js + " Js";
    }
}
