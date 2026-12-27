using System;
using Shredmancer.Days;
using Shredmancer.Playing;
using Shredmancer.Room;
using Shredmancer.Tab;
using Shredmancer.Talk;
using UnityEngine;

namespace Shredmancer.Lessons
{
    // Your own guitar: write a riff, do Mike's homework, or practice one of your riffs, without leaving the room.
    // The words are in StreamingAssets/Talk/Guitar.txt.
    public class HomePractice
    {
        const float SpeedStep = 0.1f, Slowest = 0.3f, Fastest = 1.5f;

        readonly RoomPlayer player;
        readonly GuitarRun run;
        readonly TalkGuide guide = new TalkGuide();
        TalkScreen talk;

        bool isHomework;
        Riff riff;
        string riffName, title;
        static PlayLevel level = PlayLevel.Easy; // remembered from one time to the next
        float speed = 1f;
        RunResult last;

        // write opens the tab editor.
        public HomePractice(RoomPlayer player, Action write)
        {
            this.player = player;
            run = GuitarRun.Create(null);

            guide.actions["write"] = () => talk.Close(write);
            guide.actions["homework"] = StartHomework;
            guide.actions["riff"] = () => player.hud.Panel.AskWhichRiff(PlayerSave.Current.lastRiff, RiffChosen);
            guide.actions["play"] = Play;
            guide.actions["slower"] = () => ChangeSpeed(-SpeedStep);
            guide.actions["faster"] = () => ChangeSpeed(SpeedStep);
            guide.actions["level"] = NextLevel;

            guide.conditions["homework"] = () => Course.HasHomework;
            guide.conditions["riff"] = () => !isHomework;
            guide.conditions["slower"] = () => speed > Slowest + 0.01f;
            guide.conditions["faster"] = () => speed < Fastest - 0.01f;

            guide.words["homework"] = () => Course.Last != null ? Course.Last.title : "";
            guide.words["done"] = () => PlayerSave.Current.homework.ToString();
            guide.words["rounds"] = () => Course.HomeworkRounds.ToString();
            guide.words["title"] = () => title;
            guide.words["level"] = () => level.ToString();
            guide.words["speed"] = () => Mathf.RoundToInt(speed * 100f) + "%";
            guide.words["rank"] = () => last != null ? last.Rank : "";
            guide.words["steady"] = () => last != null ? Mathf.RoundToInt(last.steadiness * 100f) + "%" : "";
            guide.words["skill"] = () => PlayerSave.Current.guitar.ToString();
        }

        public void Open()
        {
            talk = TalkScreen.Open(player, "Guitar", "Your guitar", null, guide);
            talk.Go("menu");
        }

        void StartHomework()
        {
            isHomework = true;
            riff = Course.Last.ToRiff();
            riffName = Course.Last.ChartName;
            title = Course.Last.title;
            speed = 1f;
            Play();
        }

        void RiffChosen(string name)
        {
            isHomework = false;
            speed = 1f;
            try
            {
                riff = SongPartStorage.Load(name);
            }
            catch (Exception e) // the file is damaged or gone
            {
                Debug.LogWarning($"[Lessons] Couldn't open \"{name}\": {e.Message}");
                talk.Go("broken");
                return;
            }
            riffName = title = name;
            PlayerSave.Current.RememberRiff(name);
            talk.Go("ready");
        }

        void Play()
        {
            talk.Hide();
            if (!run.Play(riff, riffName, isHomework ? Course.Level : level, speed, RunKind.Alone, title, Played)) talk.Go("empty");
        }

        void Played(RunResult result)
        {
            last = result;
            if (result == null)
            {
                talk.Go("ready");
                return;
            }
            DayClock.Pass(DayClock.Effort(DayRules.PracticeHours));
            bool counts = isHomework && Course.HasHomework && result.steadiness >= Course.PassAt && speed > 0.99f;
            if (counts) Course.HomeworkDone();
            talk.Go(!isHomework ? "played" : !counts ? result.steadiness < Course.PassAt ? result.Advice : "homework played" : Course.HasHomework ? "homework counts" : "homework finished");
        }

        void ChangeSpeed(float by)
        {
            speed = Mathf.Clamp(speed + by, Slowest, Fastest);
            talk.Go("ready");
        }

        void NextLevel()
        {
            level = (PlayLevel)(((int)level + 1) % 4);
            talk.Go("ready");
        }
    }
}
