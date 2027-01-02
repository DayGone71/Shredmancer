using System;
using Shredmancer.Playing;
using Shredmancer.Room;
using Shredmancer.Tab;

namespace Shredmancer.Lessons
{
    // One thing to learn, with something to play that has nothing else in it.
    public class Lesson
    {
        public string id;     // the parts of Talk/Mike.txt that belong to it start with this
        public string title;
        public int tempo;
        public bool amp;
        public string[] tab;  // thinnest string first, one 16th per sign, like the riff files

        // The keys are worked out like for any riff, unless StreamingAssets/Charts has a chart with this name.
        public string ChartName => Shredmancer.Playing.ChartBook.LessonCharts + id;

        public Riff ToRiff() => new SongPart
        {
            name = title, amp = amp, tempo = tempo, stepsPerBeat = 4, beatsPerMeasure = 4, measures = 2, frets = Riff.DefaultMaxFret,
            tuning = Riff.EStandard, strings = tab
        }.ToRiff();
    }

    // What Mike teaches, in order. To add a lesson, add it here and write its parts in Talk/Mike.txt.
    public static class Course
    {
        public const int FreeLessons = 2; // it says so on the card
        public const int Price = 20, HomeworkRounds = 3;
        public const float PassAt = 0.70f; // a B
        public const PlayLevel Level = PlayLevel.Easy;

        const string Rest = "- - - - - - - - - - - - - - - - | - - - - - - - - - - - - - - - -";

        public static readonly Lesson[] All =
        {
            new Lesson
            {
                id = "pulse", title = "One string, on the beat", tempo = 80,
                tab = new[] { Rest, Rest, Rest, Rest, Rest, "0 - - - 0 - - - 0 - - - 0 - - - | 0 - - - 0 - - - 0 - - - 0 - - -" }
            },
            new Lesson
            {
                id = "fingers", title = "Three fingers", tempo = 80,
                tab = new[] { Rest, Rest, Rest, Rest, Rest, "0 - - - 3 - - - 5 - - - 3 - - - | 0 - - - 3 - - - 5 - - - 5 - - -" }
            },
            new Lesson
            {
                id = "eighths", title = "Twice as many", tempo = 90, amp = true,
                tab = new[] { Rest, Rest, Rest, Rest, Rest, "0 - 0 - 0 - 0 - 3 - 3 - 5 - 5 - | 0 - 0 - 0 - 0 - 5 - 5 - 3 - 3 -" }
            },
            new Lesson
            {
                id = "gallop", title = "The gallop", tempo = 110, amp = true,
                tab = new[] { Rest, Rest, Rest, Rest, Rest, "0 - 0 0 0 - 0 0 0 - 0 0 0 - 0 0 | 3 - 3 3 3 - 3 3 5 - 5 5 5 - 5 5" }
            },
        };

        static PlayerSave Save => PlayerSave.Current;

        public static Lesson Next => Save.lessons < All.Length ? All[Save.lessons] : null;
        public static Lesson Last => Save.lessons > 0 ? All[Math.Min(Save.lessons, All.Length) - 1] : null;

        public static bool OwesHomework => Last != null && Save.homework == 0;
        public static bool HasHomework => Last != null && Save.homework < HomeworkRounds;
        public static bool MustPay => Save.lessons >= FreeLessons && Save.lessonsPaid <= Save.lessons;
        public static bool CanPay => Save.cash >= Price;

        // You keep what you paid for, also when you walk out halfway.
        public static void Pay()
        {
            Save.cash -= Price;
            Save.lessonsPaid = Save.lessons + 1;
            Save.Save();
        }

        public static void Passed()
        {
            Save.lessons++;
            Save.homework = 0;
            GainSkill(5);
        }

        public static void HomeworkDone()
        {
            Save.homework++;
            GainSkill(1);
        }

        static void GainSkill(int by)
        {
            Save.guitar = Math.Min(100, Save.guitar + by);
            Save.Save();
        }
    }
}
