using System;
using Shredmancer.Characters;
using Shredmancer.Playing;
using Shredmancer.Tab;
using Shredmancer.Windmill;
using Shredmancer.World;
using UnityEngine;
using UnityEngine.InputSystem;
using Touch = Shredmancer.Playing.Touch; // Unity has one too

namespace Shredmancer.Lessons
{
    public enum RunKind
    {
        Watch,    // the teacher plays it, and you see which keys that would be
        Together, // you both play
        Alone
    }

    // How it went.
    public class RunResult
    {
        public float steadiness, lockedShare;
        public bool allLocked;
        public double habit;        // seconds: below 0 is ahead of the beat
        public int strums, wrong, missed;

        public string Rank => WindmillRank.Name(lockedShare, steadiness, allLocked);

        // What to work on first: a part of the conversation with that name.
        public string Advice =>
            missed > strums * 0.2f ? "missed" :
            wrong > strums * 0.15f ? "wrong keys" :
            habit < -0.03 ? "rushing" :
            habit > 0.03 ? "dragging" : "uneven";
    }

    // One go at a riff, right where you're standing: in a lesson, or at home. The guitar itself is GuitarHands, the
    // same as in the practice screen and on stage.
    //   Esc   stop
    public class GuitarRun : MonoBehaviour
    {
        const int WatchBeats = 16;
        const double Ahead = 0.08; // the teacher's notes go to the sound this long before they're played

        // Tells the teacher's hands where the riff is.
        class Clock : IRiffClock
        {
            public Metronome metronome;
            public double secondsPerStep;
            public int steps;
            public bool on;
            public bool IsPlaying => on && metronome.Now >= 0.0;
            public int CurrentStep => Math.Max(0, (int)(metronome.Now / secondsPerStep)) % steps;
            public bool Loop => true;
        }

        Metronome metronome;
        StrumPlayer teacherSound;
        GuitarHands hands;
        RunScreen screen;
        readonly Clock clock = new Clock();
        readonly AmpSettings amp = new AmpSettings();

        Guitarist teacher;
        PlayPiece piece;
        RunKind kind;
        RunResult result;
        Action<RunResult> done;
        double start, end;
        int sent, shown; // how many of the teacher's strums have gone to the sound, and to the screen
        bool running;

        // teacher may be null: then nobody plays along with moving hands.
        public static GuitarRun Create(Guitarist teacher)
        {
            var run = new GameObject("Guitar Run").AddComponent<GuitarRun>();
            run.teacher = teacher;
            run.metronome = run.NewSound("Metronome").AddComponent<Metronome>();
            run.teacherSound = run.NewSound("Teacher's Guitar").AddComponent<StrumPlayer>();
            run.hands = new GuitarHands(run.metronome, run.NewSound("Your Guitar").AddComponent<StrumPlayer>());
            run.screen = new RunScreen(run.transform);
            run.screen.Fretted = row => run.kind == RunKind.Watch ? run.screen.Keys.Fretted(row) : run.hands.Fretted(row);
            run.hands.Judged += run.StrumJudged;
            run.hands.HarmonicDone += run.screen.Explain;
            run.hands.FretMoved += (row, column, down) => run.screen.Keys.HoldFret(row, column, down);
            run.hands.OtherMoved += (key, down) => run.screen.Keys.HoldOther(key, down);
            return run;
        }

        GameObject NewSound(string name)
        {
            var sound = new GameObject(name, typeof(AudioSource));
            sound.transform.SetParent(transform, false);
            return sound;
        }

        // speed is 1 for how it was written. done gets null if you stopped halfway.
        // Returns false if there's nothing to play in it.
        public bool Play(Riff riff, string name, PlayLevel level, float speed, RunKind newKind, string title, Action<RunResult> whenDone)
        {
            piece = PlayPiece.FromRiff(riff, level, speed, name);
            if (piece.strums.Count == 0) return false;
            kind = newKind;
            done = whenDone;
            result = new RunResult();
            sent = shown = 0;

            float bpm = riff.tempo * speed;
            int beats = (piece.measures[piece.measures.Count - 1].firstStep + piece.measures[piece.measures.Count - 1].steps) / riff.stepsPerBeat;
            if (kind == RunKind.Watch) // once is enough, unless it's very short
            {
                int once = riff.measures * riff.beatsPerMeasure;
                beats = Math.Min(beats, once * ((WatchBeats + once - 1) / once));
            }
            end = beats * 60.0 / bpm;

            screen.Open(piece, level, title + (Mathf.Approximately(speed, 1f) ? "" : $", {Mathf.RoundToInt(speed * 100f)}% speed"), kind);
            if (kind != RunKind.Watch)
            {
                hands.SetLevel(level);
                hands.Enable();
                hands.Begin(piece, amp);
            }
            if (kind != RunKind.Alone) teacherSound.Load(piece.tuning.Length, amp);

            start = metronome.Begin(bpm, 1, beats, true);
            hands.StartsAt(start);
            if (teacher != null && kind != RunKind.Alone)
            {
                Riff atSpeed = riff.WithMeasures(riff.measures);
                atSpeed.tempo = Mathf.Max(1, Mathf.RoundToInt(bpm)); // so the hands move as fast as they should
                clock.metronome = metronome;
                clock.secondsPerStep = 60.0 / bpm / riff.stepsPerBeat;
                clock.steps = riff.StepCount;
                clock.on = true;
                teacher.Follow(atSpeed, clock);
            }
            Cursor.visible = false;
            running = true;
            return true;
        }

        void Update()
        {
            if (!running) return;
            if (hands.Playing) hands.Paused = GameMenu.IsOpen;
            Cursor.visible = GameMenu.IsOpen;
            if (GameMenu.IsOpen) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Finish(null);
                return;
            }

            double now = metronome.Now;
            if (kind != RunKind.Alone) TeacherPlays(now);
            hands.Advance(now);
            screen.Follow(now, kind == RunKind.Watch ? shown : hands.Judge.Next);
            if (now < end) return;
            if (kind != RunKind.Watch)
            {
                StrumJudge judge = hands.Judge;
                if (!judge.Finished) return; // the last strum still has a moment
                result.steadiness = judge.Steadiness;
                result.lockedShare = judge.LockedShare;
                result.allLocked = judge.AllLocked;
                result.habit = judge.Habit;
                result.strums = piece.strums.Count;
            }
            Finish(result);
        }

        void TeacherPlays(double now)
        {
            while (sent < piece.strums.Count && piece.times[sent] < now + Ahead && piece.times[sent] < end - 0.001)
            {
                Strum strum = piece.strums[sent++];
                teacherSound.AmpOn = piece.MeasureOf(strum.step).amp;
                Send(strum);
                foreach (Moment extra in strum.extras) Send(extra);
            }
            if (kind != RunKind.Watch) return;
            if (shown > 0) // let go a little before the next one, so you see every strum
            {
                double since = now - piece.times[shown - 1], room = shown < piece.times.Length ? piece.times[shown] - piece.times[shown - 1] : 1.0;
                if (since > room * 0.6) screen.Keys.LetGo();
            }
            while (shown < sent && piece.times[shown] <= now)
            {
                screen.Keys.LetGo();
                foreach (Press press in piece.strums[shown].presses)
                    if (!press.open) screen.Keys.HoldFret(press.row, press.column, true);
                screen.Keys.HoldOther("down", true);
                screen.Watched(shown++);
            }
        }

        void Send(Moment moment) =>
            teacherSound.Play(start + piece.TimeOf(moment.step), piece.LengthOf(moment), moment.strings, moment.pitches, Touch.Open);

        void StrumJudged(Hit hit, int index, string reason)
        {
            if (hit == Hit.Missed) result.missed++;
            if (hit == Hit.WrongKey) result.wrong++;
            screen.Mark(hit, index, reason);
        }

        void Finish(RunResult how)
        {
            running = false;
            Quiet();
            screen.Close();
            Cursor.visible = true;
            Action<RunResult> then = done;
            done = null;
            then(how);
        }

        void Quiet()
        {
            clock.on = false;
            metronome.Silence();
            teacherSound.Stop();
            if (hands.Playing) hands.Stop();
            hands.Disable();
        }

        void OnDestroy() => hands.Dispose();
    }
}
