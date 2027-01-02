using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Shredmancer.Characters;
using Shredmancer.Songs;
using UnityEngine;

namespace Shredmancer.Gig
{
    // What a singer sings in a song: the sound of their voice and the words. Both are files, and each singer has their own:
    //   StreamingAssets/Vocals/<song>/<singer>.wav     only the voice, 16-bit. It starts on the first beat of the song, at its tempo
    //   StreamingAssets/Vocals/<song>/<singer>.txt     the words
    // One word per line in the text, with tabs in between: the beat it starts on, how many beats it lasts, the mouth, the word.
    // Beats are quarter notes from the start of the song. An empty line ends a line of the lyrics. # is a note to yourself.
    // The mouth is one of MouthShape, or - for what the game thinks. Without a word, only the mouth changes, inside the word before it.
    // A song without these files has no vocals, and that's fine.
    [RequireComponent(typeof(AudioSource))]
    public class SongVocals : MonoBehaviour
    {
        class Word
        {
            public double start, end;
            public MouthShape mouth;
            public string text;
        }

        const float Volume = 0.95f;            // the files are made to sit a bit above the band like this
        const double Early = 4.0, Late = 0.5;  // beats: how long a line shows before its first word and after its last
        const double Short = 0.5;              // beats. Shorter words don't need a wide open mouth
        const string Sung = "#FF8C1A";

        readonly List<List<Word>> lines = new List<List<Word>>();
        AudioSource voice;
        int shownLine = -1, shownWords;
        string shown = "";

        public bool HasSound => voice != null && voice.clip != null;

        // Never complains to the player: without the files there's nothing to hear.
        public void Load(string song, string singer)
        {
            if (voice == null) voice = GetComponent<AudioSource>();
            Forget();
            if (singer == null) return;
            string path = Path.Combine(Application.streamingAssetsPath, "Vocals", song, singer);
            if (!File.Exists(path + ".wav")) return;
            try
            {
                voice.clip = WavFile.Read(path + ".wav");
                if (File.Exists(path + ".txt")) Read(File.ReadAllLines(path + ".txt"), path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is FormatException)
            {
                Debug.LogWarning($"[Vocals] {path}: {e.Message}");
            }
        }

        void Forget()
        {
            voice.Stop();
            if (voice.clip != null) Destroy(voice.clip);
            voice.clip = null;
            voice.playOnAwake = false;
            voice.loop = false;
            voice.volume = Volume;
            lines.Clear();
            shownLine = -1;
            shown = "";
        }

        void OnDestroy()
        {
            if (voice != null && voice.clip != null) Destroy(voice.clip);
        }

        void Read(string[] text, string path)
        {
            bool newLine = true;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i].StartsWith("#")) continue;
                if (text[i].Trim() == "")
                {
                    newLine = true;
                    continue;
                }
                string[] parts = text[i].Split('\t');
                if (parts.Length < 3 || !Number(parts[0], out double start) || !Number(parts[1], out double beats))
                {
                    Debug.LogWarning($"[Vocals] {path}.txt, line {i + 1} isn't a word: {text[i]}");
                    continue;
                }
                string word = parts.Length > 3 ? parts[3].Trim() : "";
                if (!Enum.TryParse(parts[2].Trim(), true, out MouthShape mouth)) mouth = beats < Short ? MouthShape.Talk : MouthShape.Scream;
                if (newLine) lines.Add(new List<Word>());
                newLine = false;
                List<Word> line = lines[lines.Count - 1];
                // A row that only changes the mouth is inside a word, and that one may go on for longer.
                double end = line.Count == 0 ? start + beats : Math.Max(start + beats, line[line.Count - 1].end);
                line.Add(new Word { start = start, end = end, mouth = mouth, text = word });
            }

            bool Number(string from, out double number) => double.TryParse(from.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out number);
        }

        // On Unity's audio clock, like everything else that plays.
        public void PlayAt(double dspTime)
        {
            if (HasSound) voice.PlayScheduled(dspTime);
        }

        public void Stop()
        {
            if (voice != null) voice.Stop();
        }

        public MouthShape MouthAt(double beat)
        {
            foreach (List<Word> line in lines)
            {
                if (beat >= line[line.Count - 1].end) continue;
                if (beat < line[0].start) return MouthShape.Rest;
                Word now = line.Last(word => word.start <= beat);
                return beat < now.end ? now.mouth : MouthShape.Closed; // a breath between two words
            }
            return MouthShape.Rest;
        }

        // The line that's being sung, or that comes next, with the words lighting up. Empty in between.
        public string LineAt(double beat)
        {
            int at = lines.FindIndex(line => beat < line[line.Count - 1].end + Late);
            // The next one doesn't wait for that.
            if (at >= 0 && at + 1 < lines.Count && beat >= lines[at + 1][0].start) at++;
            if (at < 0 || beat < lines[at][0].start - Early) return "";
            int sung = lines[at].Count(word => word.start <= beat);
            if (at == shownLine && sung == shownWords) return shown;
            shownLine = at;
            shownWords = sung;
            return shown = $"<color={Sung}>{Join(lines[at].Take(sung))}</color> {Join(lines[at].Skip(sung))}".Trim();

            static string Join(IEnumerable<Word> words) => string.Join(" ", words.Where(word => word.text != "").Select(word => word.text));
        }
    }
}
