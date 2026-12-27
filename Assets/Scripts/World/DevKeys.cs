using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Shredmancer.World
{
    // The codes for trying things out. They're written in the notepad (N), one page per subject.
    // Hold Right Alt and press a number: that does the line on the page the notepad is turned to.
    //
    // To add some of your own, make a page in Start():
    //   DevKeys.Page page = DevKeys.NewPage(this, "The lights");
    //   page.Add(1, "all of them on", TurnAllOn);
    // The page is only there while your script is there and switched on.
    // Letters are left out on purpose: Alt with a letter opens menus in Windows.
    public static class DevKeys
    {
        public class Line
        {
            public int number; // 0 to 9
            public string text;
            public Action action;
        }

        public class Page
        {
            public Behaviour owner; // null: it's in the notepad everywhere
            public string title;
            public readonly List<Line> lines = new List<Line>();

            // A page has room for ten lines of about 26 letters.
            public Page Add(int number, string text, Action action)
            {
                lines.Add(new Line { number = number, text = text, action = action });
                return this;
            }

            public bool Works => ReferenceEquals(owner, null) || (owner != null && owner.isActiveAndEnabled);
        }

        static readonly List<Page> pages = new List<Page>();

        public static Page NewPage(Behaviour owner, string title)
        {
            pages.RemoveAll(old => !ReferenceEquals(old.owner, null) && old.owner == null); // their scene is gone
            var page = new Page { owner = owner, title = title };
            pages.Add(page);
            return page;
        }

        // What belongs to this place first, then the pages that are always there.
        public static List<Page> Pages => pages.Where(page => page.Works).OrderBy(page => ReferenceEquals(page.owner, null)).ToList();

        // Unity can keep these between two plays.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => pages.Clear();
    }
}
