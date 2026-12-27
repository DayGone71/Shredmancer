using System;
using System.Collections.Generic;
using Shredmancer.Characters;
using Shredmancer.Days;
using Shredmancer.Playing;
using Shredmancer.Room;
using Shredmancer.Tab;
using Shredmancer.Talk;
using Shredmancer.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shredmancer.Lessons
{
    // Mike Jubal: talk to him, and he teaches you guitar. Everything he says is in StreamingAssets/Talk/Mike.txt.
    // A lesson: he explains, he shows you, you play it together slowly, and then alone at full speed.
    // If that doesn't work he says what to fix, and you go again or slow down. You can't fail for good.
    //
    // He isn't saved in the scene. This is hung on "Mike Spot" when a scene with one opens, and the lesson is
    // seen from "Lesson Camera". If the scene also has a "Lesson Spot", he teaches there: he walks to it past the
    // points under "Mike's Way", waits for you, and goes back to his own spot when you leave.
    public class MikeSpot : RoomSpot
    {
        const string Marker = "Mike Spot", Seat = "Lesson Camera", Body = "Mike", LessonPlace = "Lesson Spot", Way = "Mike's Way";
        const float TogetherSpeed = 0.75f, SlowerBy = 0.15f, Slowest = 0.4f;

        const float FallsBehind = 5f, NearEnough = 3.6f, HasLeft = 6.5f; // metres between the two of you
        const float Patience = 40f; // seconds he waits in the lesson room

        enum Job { Lesson, Homework, Riff }

        Transform mike, seat;
        Transform lessonPlace; // null = he teaches where he stands
        Vector3 home;
        float homeYaw, waited;
        bool solid = true;
        readonly List<Vector3> way = new List<Vector3>();
        Stroll stroll;
        RoomPlayer student;
        Action afterWalk;      // what you came to the lesson room for
        GuitarRun run;
        TalkScreen talk;
        TalkGuide guide;

        Job job;
        Lesson lesson;
        Riff riff;
        string riffName;
        PlayLevel level;
        RunKind kind;
        float speed;
        RunResult last;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void WaitForMike()
        {
            SceneManager.sceneLoaded -= Hang;
            SceneManager.sceneLoaded += Hang;
        }

        // Before anything in the scene starts, so the player finds it with the other things to press E on.
        static void Hang(Scene scene, LoadSceneMode mode)
        {
            GameObject marker = GameObject.Find(Marker);
            if (marker == null) return;
            var spot = new GameObject("Mike's Lessons").AddComponent<MikeSpot>();
            spot.transform.SetPositionAndRotation(marker.transform.position, marker.transform.rotation);
            spot.prompt = "talk to Mike Jubal";
            spot.boxCentre = new Vector3(0f, 0.95f, 0f);
            spot.boxSize = new Vector3(1f, 1.9f, 1f);
            GameObject body = GameObject.Find(Body), chair = GameObject.Find(Seat);
            spot.mike = body != null ? body.transform : marker.transform;
            spot.seat = chair != null ? chair.transform : null;
            spot.LearnTheWay();
        }

        void LearnTheWay()
        {
            home = mike.position;
            homeYaw = mike.eulerAngles.y;
            GameObject place = GameObject.Find(LessonPlace), path = GameObject.Find(Way);
            var guitarist = mike.GetComponentInChildren<Guitarist>();
            if (place == null || guitarist == null) return;
            lessonPlace = place.transform;
            if (path != null)
                foreach (Transform point in path.transform) way.Add(point.position);
            stroll = guitarist.gameObject.AddComponent<Stroll>();
            stroll.body = guitarist.body;
        }

        void Start() => DevKeys.NewPage(this, "Mike's lessons")
            .Add(1, "forget every lesson", () => Try(save => { save.lessons = save.homework = save.lessonsPaid = save.guitar = 0; save.metMike = false; }))
            .Add(2, "pass the next lesson", () => Try(save => { if (Course.Next != null) Course.Passed(); }))
            .Add(3, "homework is done", () => Try(save => save.homework = Course.HomeworkRounds))
            .Add(4, "$100", () => Try(save => save.cash += 100));

        static void Try(Action<PlayerSave> change)
        {
            change(PlayerSave.Current);
            PlayerSave.Current.Save();
            FindFirstObjectByType<RoomHud>()?.ShowWallet();
        }

        // ---------- The conversation ----------

        public override void Use(RoomPlayer player)
        {
            student = player;
            if (stroll != null && stroll.Walking)
            {
                player.hud.Say(afterWalk != null ? "Walk. Then talk." : "Dismissed means dismissed.");
                return;
            }
            Open(player);
            if (afterWalk != null)
            {
                Continue();
                return;
            }

            PlayerSave save = PlayerSave.Current;
            bool isFirstTime = !save.metMike;
            save.metMike = true;
            save.Save();
            talk.Go(isFirstTime ? "hello" : "hello again");
        }

        void Open(RoomPlayer player)
        {
            if (run == null) run = GuitarRun.Create(mike.GetComponentInChildren<Guitarist>());
            if (guide == null) guide = MakeGuide(player);
            talk = TalkScreen.Open(player, "Mike", "Mike Jubal", mike, guide);
        }

        // ---------- To the lesson room and back ----------

        bool InLessonRoom => lessonPlace == null || (!stroll.Walking && Flat(mike.position, lessonPlace.position) < 0.3f);

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        // Everything with a guitar in it happens there. If you're there already, it just goes on.
        void InTheRoom(Action then)
        {
            if (InLessonRoom) then();
            else talk.Go("follow", () => talk.Close(() => SetOff(then)));
        }

        void SetOff(Action then)
        {
            afterWalk = then;
            waited = 0f;
            stroll.waitFor = () => Flat(mike.position, student.transform.position) > FallsBehind;
            stroll.lookBackAt = student.transform;
            Walk(true);
        }

        void Walk(bool toLesson)
        {
            var points = new List<Vector3>(way);
            if (toLesson) points.Add(lessonPlace.position);
            else
            {
                points.Reverse();
                points.Add(home);
            }
            SetSolid(false); // he won't shove you through a wall on the way
            stroll.Go(points.ToArray(), toLesson ? lessonPlace.eulerAngles.y : homeYaw, null);
        }

        void GoHome()
        {
            afterWalk = null;
            stroll.waitFor = null;
            Walk(false);
        }

        void SetSolid(bool now)
        {
            if (now == solid) return;
            solid = now;
            foreach (Collider body in mike.GetComponentsInChildren<Collider>()) body.enabled = solid;
        }

        void Update()
        {
            if (lessonPlace == null) return;
            transform.position = mike.position;
            prompt = !stroll.Walking ? "talk to Mike Jubal" : afterWalk != null ? "follow Mike" : "talk to Mike's back";
            if (stroll.Walking || student == null) return;

            float apart = Flat(mike.position, student.transform.position);
            if (apart > 0.8f) SetSolid(true);
            if (!InLessonRoom || TalkScreen.Current != null || !student.isActiveAndEnabled) return;
            if (afterWalk != null)
            {
                waited += Time.deltaTime;
                if (apart < NearEnough && !student.hud.Panel.IsOpen && !GameMenu.IsOpen)
                {
                    Open(student);
                    Continue();
                }
                else if (waited > Patience) GoHome();
            }
            else if (apart > HasLeft) GoHome();
        }

        void Continue()
        {
            Action then = afterWalk;
            afterWalk = null;
            then();
        }

        TalkGuide MakeGuide(RoomPlayer player)
        {
            var made = new TalkGuide();
            made.actions["lesson"] = AskForLesson;
            made.actions["pay"] = () => { Course.Pay(); player.hud.ShowWallet(); talk.Go("paid", StartLesson); };
            made.actions["warmup"] = StartWarmup;
            made.actions["riff"] = () => player.hud.Panel.AskWhichRiff(PlayerSave.Current.lastRiff, RiffChosen);
            made.actions["easy"] = () => StartRiff(PlayLevel.Easy);
            made.actions["normal"] = () => StartRiff(PlayLevel.Normal);
            made.actions["hard"] = () => StartRiff(PlayLevel.Hard);
            made.actions["watch"] = () => Play(RunKind.Watch, TogetherSpeed);
            made.actions["alone"] = () => Play(RunKind.Alone, 1f);
            made.actions["again"] = () => Play(kind, speed);
            made.actions["slower"] = () => Play(kind, Mathf.Max(Slowest, speed - SlowerBy));
            made.actions["stop"] = () => { talk.SitAt(null); talk.Go("stop"); };

            made.conditions["lesson"] = () => Course.Next != null;
            made.conditions["homework"] = () => Course.OwesHomework;
            made.conditions["slower"] = () => speed > Slowest + 0.01f;

            made.words["lesson"] = () => Course.Next != null ? Course.Next.title : "";
            made.words["homework"] = () => Course.Last != null ? Course.Last.title : "";
            made.words["riff"] = () => riffName ?? "";
            made.words["price"] = () => "$" + Course.Price;
            made.words["cash"] = () => "$" + PlayerSave.Current.cash;
            made.words["rank"] = () => last != null ? last.Rank : "";
            made.words["skill"] = () => PlayerSave.Current.guitar.ToString();
            return made;
        }

        void AskForLesson()
        {
            if (Course.Next == null) talk.Go("no more lessons");
            else if (Course.OwesHomework) talk.Go("homework owed");
            else if (!Course.MustPay) StartLesson();
            else talk.Go(Course.CanPay ? "pay" : "broke");
        }

        void StartLesson() => InTheRoom(() =>
        {
            job = Job.Lesson;
            lesson = Course.Next;
            Prepare(lesson.ToRiff(), lesson.ChartName, Course.Level);
            talk.Go(lesson.id);
        });

        // Without homework there's no new lesson, but you can do it here and now.
        void StartWarmup() => InTheRoom(() =>
        {
            job = Job.Homework;
            lesson = Course.Last;
            Prepare(lesson.ToRiff(), lesson.ChartName, Course.Level);
            Play(RunKind.Alone, 1f);
        });

        void RiffChosen(string name)
        {
            try
            {
                riff = SongPartStorage.Load(name);
            }
            catch (Exception e) // the file is damaged or gone
            {
                Debug.LogWarning($"[Lessons] Couldn't open \"{name}\": {e.Message}");
                talk.Go("riff broken");
                return;
            }
            riffName = name;
            PlayerSave.Current.RememberRiff(name);
            talk.Go(riff.HasNotes() ? "riff level" : "riff empty");
        }

        void StartRiff(PlayLevel wanted) => InTheRoom(() =>
        {
            job = Job.Riff;
            lesson = null;
            Prepare(riff, riffName, wanted);
            talk.Go("riff");
        });

        void Prepare(Riff newRiff, string name, PlayLevel newLevel)
        {
            riff = newRiff;
            riffName = name;
            level = newLevel;
            last = null;
            if (seat != null) talk.SitAt(seat);
        }

        // ---------- Playing ----------

        void Play(RunKind newKind, float newSpeed)
        {
            kind = newKind;
            speed = newSpeed;
            talk.Hide();
            if (!run.Play(riff, riffName, level, speed, kind, lesson != null ? lesson.title : riffName, Played)) talk.Go("riff empty");
        }

        // The parts of a lesson are called after it, like "pulse together". For your own riffs it's "riff together".
        void Next(string part, Action then) => talk.Go((lesson != null ? lesson.id : "riff") + " " + part, then);

        void Played(RunResult result)
        {
            last = result;
            if (result == null) talk.Go("interrupted");
            else if (kind == RunKind.Watch) Next("together", () => Play(RunKind.Together, TogetherSpeed));
            else if (result.steadiness < Course.PassAt) talk.Go(result.Advice, () => talk.Go("again"));
            else if (kind == RunKind.Together) Next("alone", () => Play(RunKind.Alone, 1f));
            else if (speed < 0.99f) talk.Go("full speed", () => Play(RunKind.Alone, 1f));
            else Passed();
        }

        void Passed()
        {
            DayClock.Pass(DayClock.Effort(job == Job.Lesson ? DayRules.LessonHours : DayRules.PracticeHours));
            switch (job)
            {
                case Job.Lesson:
                    Course.Passed();
                    Next("passed", () => Finished("lesson over"));
                    break;
                case Job.Homework:
                    Course.HomeworkDone();
                    talk.Go("homework done", AskForLesson);
                    break;
                case Job.Riff:
                    Next("passed", () => Finished("menu"));
                    break;
            }
        }

        void Finished(string part)
        {
            talk.SitAt(null);
            talk.Go(part);
        }
    }
}
