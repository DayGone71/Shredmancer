using Shredmancer.Room;
using Shredmancer.Talk;
using UnityEngine;

namespace Shredmancer.House
{
    // Something small with a story. The words are in a text file you can edit by hand, StreamingAssets/Talk/<file>.txt,
    // and they're read again every time you press E. With more than one line, every press shows the next.
    public class WordsSpot : RoomSpot
    {
        public string file = "House";
        public string part = "";

        int next;

        public override void Use(RoomPlayer player)
        {
            TalkScript.Part words = TalkScript.Load(file).Get(part);
            if (words.lines.Count == 0) return;
            player.hud.Say(words.lines[next % words.lines.Count].text);
            next++;
        }
    }
}
