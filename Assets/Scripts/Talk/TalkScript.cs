using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Shredmancer.Talk
{
    // What somebody can say, from a text file you can edit by hand: StreamingAssets/Talk/<name>.txt.
    // It's read again every time you start talking to them, so you can change the words while the game runs.
    //
    //   # a note to yourself
    //   == hello                          a part of the conversation, by name
    //   Sit down.                         one line is one box of text
    //   You: I'd rather stand.            somebody else says it
    //   > Teach me. -> lesson             an answer you can pick, and the part it goes to
    //   > [rich] I can pay. -> !pay       only offered when "rich" is true. [not rich] is the opposite.
    //   -> menu                           no answers: go on with that part
    //
    // "end" stops the conversation. A name with ! in front is something the game does, so those are fixed.
    // {words} in curly brackets are filled in by the game.
    public class TalkScript
    {
        public class Line { public string speaker, text; } // speaker is null for the one you're talking to

        public class Answer
        {
            public string text, target;
            public string condition = ""; // empty: always there
            public bool opposite;
        }

        public class Part
        {
            public readonly List<Line> lines = new List<Line>();
            public readonly List<Answer> answers = new List<Answer>();
            public string next = "";
        }

        readonly Dictionary<string, Part> parts = new Dictionary<string, Part>(StringComparer.OrdinalIgnoreCase);
        readonly string file;

        public static TalkScript Load(string name)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Talk", name + ".txt");
            try
            {
                return new TalkScript(name, File.ReadAllLines(path));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[Talk] Couldn't read {path}: {e.Message}");
                return new TalkScript(name, new string[0]);
            }
        }

        public TalkScript(string file, IEnumerable<string> text)
        {
            this.file = file;
            Part part = null;
            foreach (string raw in text)
            {
                string line = raw.Trim();
                if (line == "" || line.StartsWith("#")) continue;
                if (line.StartsWith("=="))
                {
                    parts[line.Trim('=', ' ')] = part = new Part();
                    continue;
                }
                if (part == null) continue; // before the first part
                if (line.StartsWith("->")) part.next = line.Substring(2).Trim();
                else if (line.StartsWith(">")) part.answers.Add(ReadAnswer(line.Substring(1).Trim()));
                else part.lines.Add(ReadLine(line));
            }
        }

        static Answer ReadAnswer(string line)
        {
            var answer = new Answer { target = "end" };
            int arrow = line.LastIndexOf("->", StringComparison.Ordinal);
            if (arrow >= 0)
            {
                answer.target = line.Substring(arrow + 2).Trim();
                line = line.Substring(0, arrow).Trim();
            }
            int close = line.IndexOf(']');
            if (line.StartsWith("[") && close > 0)
            {
                string condition = line.Substring(1, close - 1).Trim();
                answer.opposite = condition.StartsWith("not ");
                answer.condition = answer.opposite ? condition.Substring(4).Trim() : condition;
                line = line.Substring(close + 1).Trim();
            }
            answer.text = line;
            return answer;
        }

        static Line ReadLine(string line)
        {
            const string You = "You:";
            return line.StartsWith(You) ? new Line { speaker = "You", text = line.Substring(You.Length).Trim() } : new Line { text = line };
        }

        public bool Has(string part) => parts.ContainsKey(part);

        public Part Get(string name)
        {
            if (parts.TryGetValue(name, out Part part)) return part;
            // Shown in the game, so a typing mistake in the file is easy to find.
            var missing = new Part();
            missing.lines.Add(new Line { text = $"(There's no part called \"{name}\" in Talk/{file}.txt.)" });
            return missing;
        }
    }
}
