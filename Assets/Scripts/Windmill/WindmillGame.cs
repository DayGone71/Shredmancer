using System;
using Shredmancer.Characters;
using Shredmancer.Tab;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Windmill
{
    // Runs the minigame: keys in, heads, HUD and stage out.
    //   Space        start / stop
    //   W D X A      one whirl, clockwise as you see it
    //   V            duel on / off
    //   C            switch opponent. Without a saved character: switch between playing as Vargoth and as Chad
    //   1 2 3        quarter notes, 8ths, 16ths (one whirl per beat)
    //   F            pick a riff to windmill to, or just the metronome
    //   - and =      tempo down / up (numpad - and + too)
    //   M            click on / off while a riff plays
    //   G            genre for the stage lights
    //   Esc          leave, when the duel is in the practice room (see StartVisit). V and C are off there.
    public class WindmillGame : MonoBehaviour
    {
        // Somebody who is windmilling right now.
        class Contender
        {
            public WindmillJudge judge; // null when no round is running
            public readonly HeadWhirl whirl = new HeadWhirl();
        }

        [SerializeField] WindmillBody[] bodies;
        [SerializeField] WindmillHud hud;
        [SerializeField] WindmillCamera view; // empty in the practice room, where the camera stays put
        [SerializeField] Metronome metronome;
        [SerializeField] DuelShow show;

        [Header("Settings")]
        [SerializeField, Range(Riff.MinTempo, Riff.MaxTempo)] int bpm = 90;
        [SerializeField] int stepsPerBeat = 2;
        [SerializeField] int beatsPerRound = 32;
        [SerializeField] int beatsPerDuel = 48;
        [SerializeField] float duelStepBack = 1.1f;
        [SerializeField] float encoreSeconds = 5f; // smoke and lights for the winner afterwards

        [Header("The guitar amp for riffs")]
        [SerializeField] AmpSettings amp = new AmpSettings();

        [Header("How good each character is as an opponent (same order as Bodies)")]
        [SerializeField] WindmillOpponent.Skill[] skills =
        {
            new WindmillOpponent.Skill { unevennessMs = 18f, moodMs = 2.5f, slipChance = 0.02f },    // Vargoth: usually an A
            new WindmillOpponent.Skill { unevennessMs = 11.5f, moodMs = 2f, slipChance = 0.012f },   // Chad: often an S
        };

        InputAction[] windmillKeys;
        readonly Contender player = new Contender(), rival = new Contender();
        WindmillOpponent opponent;
        double stepSeconds = 0.5;
        int current, lookIndex;
        bool duel;
        float[] stances, smoke, lights;
        float encoreLeft;
        int roundBeats = 32;

        public const string MetronomeOnly = "Metronome";
        const int TempoChange = 5; // same as the tab editor
        Riff riff;                 // null = metronome only
        string riffName = MetronomeOnly;
        SongPartPanel riffPanel;
        TabPlayer guitar;
        int encoreWinner; // -1 = nobody
        WindmillBody standIn;    // whoever stands in your place in a visit until you've saved a character
        WindmillBody[] rivals;   // on the stage, once you play as yourself: everybody you can duel
        int rivalAt;
        float roomForYou;        // the camera stands this much further back if you're tall

        // Set by whoever hosts the duel, for example the practice room.
        Func<int, int, string> onDuelOver; // gets the result and your rank level, returns a line to show
        Action<string> onLeave;            // gets the riff's name, or nothing for just the metronome
        bool Visiting => onLeave != null;

        bool Playing => player.judge != null;
        int Other => (current + 1) % bodies.Length;

        void Awake()
        {
            // Input actions carry the exact moment of each press, not just which frame it was in.
            windmillKeys = new InputAction[4];
            for (int i = 0; i < 4; i++)
            {
                int key = i;
                windmillKeys[i] = new InputAction(type: InputActionType.Button,
                    binding: "<Keyboard>/" + char.ToLowerInvariant(WindmillJudge.Sequence[i]));
                windmillKeys[i].performed += press => player.judge?.Press(key, metronome.TimeOf(press.time));
            }

            stances = new float[bodies.Length];
            smoke = new float[bodies.Length];
            lights = new float[bodies.Length];
        }

        void OnEnable()
        {
            foreach (InputAction key in windmillKeys) key.Enable();
        }

        void OnDisable()
        {
            foreach (InputAction key in windmillKeys) key.Disable();
        }

        void OnDestroy()
        {
            foreach (InputAction key in windmillKeys) key.Dispose();
        }

        void Start()
        {
            if (show == null)
            {
                hud.message.text = "<size=60%>This scene is from before the duel.\nStop, then run Shredmancer > Scenes > Create Windmill Scene";
                enabled = false;
                return;
            }
            Prepare();
            if (Visiting) return; // StartVisit has set everything up
            TakeTheStage();
            hud.message.text = Invitation();
            RefreshSetup();
        }

        // With a saved character you play as yourself, in Chad's place. Chad then waits for his turn as your opponent.
        void TakeTheStage()
        {
            WindmillBody you = PlayerFighter.Build(bodies[1].transform, bodies[1].gameObject.layer);
            if (you == null) return;
            rivals = (WindmillBody[])bodies.Clone();
            rivals[1].gameObject.SetActive(false);
            bodies[1] = you;
            current = 1;
            float extra = Mathf.Max(0f, you.GetComponent<Person>().height - 1.95f);
            roomForYou = extra * 1.6f;
            view.lookHeight += extra * 0.5f;
            hud.help.text = hud.help.text.Replace("switch character", "switch opponent");
        }

        void NextRival()
        {
            Transform place = bodies[0].transform;
            rivalAt = (rivalAt + 1) % rivals.Length;
            WindmillBody next = rivals[rivalAt];
            next.transform.SetPositionAndRotation(place.position, place.rotation);
            place.gameObject.SetActive(false);
            next.gameObject.SetActive(true);
            foreach (HairLocks hair in next.GetComponentsInChildren<HairLocks>()) hair.Restart();
            bodies[0] = next;
            ChangeSetup(duel, current);
        }

        void Prepare()
        {
            if (riffPanel != null) return;
            riffPanel = SongPartPanel.Create(hud.transform);
            guitar = new GameObject("Guitar", typeof(AudioSource)).AddComponent<TabPlayer>();
            guitar.SetAmp(amp);
            hud.help.text = "Space: start / stop     F: riff     - =: tempo     1 2 3: quarters, 8ths, 16ths     V: duel     C: switch character     " +
                            "M: click     G: lights     Drag / scroll: camera";
        }

        // A duel somewhere else than in the windmill scene. You're the second body, against the first.
        // alone = nobody else, just you. Then you're the first body, and duelOver isn't needed.
        public void StartVisit(string riffChoice, Func<int, int, string> duelOver, Action<string> leave, bool alone = false)
        {
            onDuelOver = duelOver;
            onLeave = leave;
            Prepare();
            hud.help.text = "Esc: leave     Space: start / stop     F: riff     - =: tempo     1 2 3: quarters, 8ths, 16ths     M: click     G: lights";
            Array.Clear(stances, 0, stances.Length);
            int you = alone ? 0 : 1;
            if (standIn == null) standIn = bodies[you];
            bodies[you] = PlayerFighter.Replace(standIn);
            ChangeSetup(!alone, you);
            ChooseRiff(riffChoice);
        }

        void Leave()
        {
            metronome.Silence();
            if (riff != null) guitar.Stop();
            StopRound("");
            encoreLeft = 0f;
            onLeave(riff == null ? "" : riffName);
        }

        void Update()
        {
            ReadMenuKeys();

            double now = metronome.Now;
            if (Playing)
            {
                player.judge.Advance(now);
                opponent?.Advance(now);
                ShowCountIn(now);
                ShowScores();
                if (player.judge.Finished && (opponent == null || rival.judge.Finished)) EndRound();
            }
            hud.MoveMarker(Playing, now / stepSeconds);
            FinishRiff(now);

            AnimateBodies();
            RunShow(now);
        }

        // On the last time through, let the riff play to its end instead of starting over.
        void FinishRiff(double now)
        {
            if (riff == null || !guitar.IsPlaying) return;
            double riffBeats = riff.measures * riff.beatsPerMeasure;
            double beat = now * bpm / 60.0;
            if (beat > roundBeats - riffBeats * 0.5) guitar.Loop = false;
        }

        void ReadMenuKeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (riffPanel.IsOpen)
            {
                riffPanel.HandleKeys(kb);
                return;
            }

            if (Visiting && kb.escapeKey.wasPressedThisFrame)
            {
                Leave();
                return;
            }

            if (kb.spaceKey.wasPressedThisFrame)
            {
                if (Playing)
                {
                    metronome.Silence();
                    if (riff != null) guitar.Stop();
                    StopRound("<size=70%>Stopped. SPACE to go again");
                }
                else StartRound();
            }
            if (kb.gKey.wasPressedThisFrame)
            {
                SetLook(LightLooks.All[(lookIndex + 1) % LightLooks.All.Length]);
                ShowSettings();
            }

            if (kb.mKey.wasPressedThisFrame && riff != null)
            {
                metronome.ClickOn = !metronome.ClickOn;
                ShowSettings();
            }

            if (Playing) return; // the rest has to wait until the round is over
            if (!Visiting && kb.vKey.wasPressedThisFrame) ChangeSetup(!duel, current);
            if (!Visiting && kb.cKey.wasPressedThisFrame)
            {
                if (rivals != null) NextRival();
                else ChangeSetup(duel, Other);
            }
            if (kb.digit1Key.wasPressedThisFrame) SetSteps(1);
            if (kb.digit2Key.wasPressedThisFrame) SetSteps(2);
            if (kb.digit3Key.wasPressedThisFrame) SetSteps(4);
            if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) SetTempo(bpm - TempoChange);
            if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) SetTempo(bpm + TempoChange);
            if (kb.fKey.wasPressedThisFrame) AskForRiff();
        }

        void AskForRiff() => riffPanel.AskWhichRiff(riffName, ChooseRiff, MetronomeOnly);

        void ChooseRiff(string choice)
        {
            Riff loaded = null;
            if (choice != MetronomeOnly)
            {
                try
                {
                    loaded = SongPartStorage.Load(choice);
                }
                catch (Exception e) // the file is damaged or gone, so keep what we had
                {
                    Debug.LogWarning($"[Windmill] Couldn't open \"{choice}\": {e.Message}");
                    hud.message.text = $"<size=50%>Couldn't open \"{choice}\": {e.Message}";
                    return;
                }
            }

            riff = loaded;
            riffName = choice;
            if (riff != null)
            {
                bpm = riff.tempo;
                guitar.Load(riff); // always plays with the tone it was saved with
                if (riff.genre != Genres.None) SetLook(LightLooks.For(riff.genre));
            }
            encoreLeft = 0f;
            hud.message.text = Invitation();
            ShowSettings();
        }

        void SetLook(LightLook look)
        {
            lookIndex = Array.IndexOf(LightLooks.All, look);
            show.Look = look;
        }

        // Rounds up to whole times through the riff, so it never stops in the middle.
        int WholeRiffs(int beats)
        {
            if (riff == null) return beats;
            int riffBeats = riff.measures * riff.beatsPerMeasure;
            return (beats + riffBeats - 1) / riffBeats * riffBeats;
        }

        string Invitation() => duel
            ? $"<size=70%>You are {bodies[current].name}\nSPACE to duel {bodies[Other].name}"
            : Visiting ? "<size=70%>SPACE to windmill, ESC to leave" : "<size=70%>SPACE to windmill, V for a duel";

        void ChangeSetup(bool isDuel, int character)
        {
            duel = isDuel;
            current = character;
            encoreLeft = 0f;
            hud.message.text = Invitation();
            RefreshSetup();
        }

        void RefreshSetup()
        {
            hud.SetLayout(duel);
            hud.ClearVerdicts();
            hud.centre.text = "";
            hud.stats.text = "";
            for (int i = 0; i < bodies.Length; i++) hud.ShowDuellist(i, TitleOf(i), null);
            ShowSettings();

            if (view == null) return;
            Vector3 middle = (bodies[current].transform.position + bodies[Other].transform.position) * 0.5f;
            view.target = duel ? middle : bodies[current].transform.position;
            view.stepBack = (duel ? duelStepBack : 0f) + roomForYou;
        }

        string TitleOf(int body) => bodies[body].name + (body == current ? "  (you)" : "");

        void SetSteps(int steps)
        {
            stepsPerBeat = steps;
            ShowSettings();
        }

        void SetTempo(int tempo)
        {
            bpm = Mathf.Clamp(tempo, Riff.MinTempo, Riff.MaxTempo);
            ShowSettings();
        }

        void StartRound()
        {
            roundBeats = WholeRiffs(duel ? beatsPerDuel : beatsPerRound);
            int steps = roundBeats * stepsPerBeat;
            stepSeconds = 60.0 / bpm / stepsPerBeat;
            encoreLeft = 0f;
            hud.ClearVerdicts();

            player.judge = new WindmillJudge(stepSeconds, steps);
            player.judge.Judged += (hit, step) =>
            {
                hud.Show(hit, step);
                PinHead(player, hit, step);
            };

            if (duel)
            {
                int side = Other;
                rival.judge = new WindmillJudge(stepSeconds, steps);
                rival.judge.Judged += (hit, step) =>
                {
                    hud.ShowDuellistHit(side, hit);
                    PinHead(rival, hit, step);
                };
                opponent = new WindmillOpponent(rival.judge, skills[rivals != null ? rivalAt : side], stepSeconds, steps, UnityEngine.Random.Range(0, int.MaxValue));
            }
            double firstBeat = metronome.Begin(bpm, stepsPerBeat, roundBeats, riff != null);
            if (riff == null) return;
            riff.tempo = bpm; // our own copy: the saved riff keeps its tempo
            guitar.Loop = true;
            guitar.PlayAt(firstBeat);
        }

        static void PinHead(Contender who, Hit hit, int step)
        {
            if (hit != Hit.Missed && hit != Hit.WrongKey) who.whirl.Pin(step);
        }

        void EndRound()
        {
            WindmillJudge you = player.judge;
            if (!duel)
            {
                string rank = WindmillRank.Name(you);
                if (rank == "F") rank += "  (Back to Animal Kingdom)";
                StopRound($"Rank {rank}\n<size=50%>{WindmillHud.Percent(you.Steadiness)} steady, {WindmillHud.Percent(you.LockedShare)} locked, " +
                          $"{you.Whirls} full whirls, best streak {you.BestStreak}\nSPACE to go again");
                return;
            }

            int result = WindmillRank.Compare(you, rival.judge);
            encoreWinner = result > 0 ? current : result < 0 ? Other : -1;
            encoreLeft = encoreSeconds;
            string extra = Visiting ? onDuelOver(result, WindmillRank.Level(you)) + "\n" : "";
            StopRound((result == 0 ? "Dead heat" : bodies[encoreWinner].name + " wins") +
                      $"\n<size=50%>You: {WindmillRank.Name(you)}    {bodies[Other].name}: {WindmillRank.Name(rival.judge)}\n{extra}SPACE for a rematch{(Visiting ? ", ESC to leave" : "")}");
        }

        void StopRound(string message)
        {
            foreach (Contender contender in new[] { player, rival })
            {
                contender.judge = null;
                contender.whirl.Stop();
            }
            opponent = null;
            hud.centre.text = "";
            hud.message.text = message;
        }

        void ShowCountIn(double now)
        {
            int beatsLeft = Mathf.CeilToInt((float)(-now * bpm / 60.0));
            hud.message.text = beatsLeft > 0 ? Mathf.Min(beatsLeft, Metronome.CountInBeats).ToString() : "";
        }

        void AnimateBodies()
        {
            player.whirl.Tick(Time.deltaTime, stepSeconds, player.judge?.Momentum ?? 0f);
            rival.whirl.Tick(Time.deltaTime, stepSeconds, rival.judge?.Momentum ?? 0f);

            for (int i = 0; i < bodies.Length; i++)
            {
                Contender contender = i == current ? player : duel ? rival : null;
                bool ready = contender != null && contender.judge != null;
                stances[i] = Mathf.MoveTowards(stances[i], ready ? 1f : 0f, Time.deltaTime * 1.5f);
                bodies[i].Pose(contender?.whirl.Turn ?? 0f, contender?.whirl.Size ?? 0f, Mathf.SmoothStep(0f, 1f, stances[i]));
            }
        }

        void RunShow(double now)
        {
            bool started = Playing && now > 0.0;
            float progress = started && duel ? (float)(now / (stepSeconds * stepsPerBeat * roundBeats)) : 0f;
            encoreLeft = Mathf.Max(0f, encoreLeft - Time.deltaTime);

            for (int i = 0; i < bodies.Length; i++)
            {
                smoke[i] = lights[i] = 0f;
                if (progress > 0f)
                {
                    float share = i == current ? DuelEvents.Share(player.judge, rival.judge) : DuelEvents.Share(rival.judge, player.judge);
                    if (DuelEvents.Smoke(progress)) smoke[i] = share;
                    if (DuelEvents.Lights(progress)) lights[i] = share;
                }
                else if (encoreLeft > 0f && (encoreWinner == i || encoreWinner == -1)) smoke[i] = lights[i] = 1f;
            }

            // With the metronome off, the beams keep moving on the game's own clock.
            double beats = (started ? now : Time.timeAsDouble) * bpm / 60.0;
            show.Tick(smoke, lights, beats, started);
        }

        void ShowScores()
        {
            WindmillJudge you = player.judge;
            hud.centre.text = you.Streak.ToString();
            if (duel)
            {
                hud.ShowDuellist(current, TitleOf(current), you);
                hud.ShowDuellist(Other, TitleOf(Other), rival.judge);
                // The bar always leans towards whoever would win right now, even if only just.
                float gap = Mathf.Abs(you.Steadiness - rival.judge.Steadiness) / 0.25f;
                float ahead = Math.Sign(WindmillRank.Compare(you, rival.judge)) * Mathf.Max(0.08f, gap);
                hud.ShowLead(current == 0 ? -ahead : ahead);
                return;
            }
            hud.stats.text = $"{WindmillRank.Name(you)}   {WindmillHud.Percent(you.Steadiness)} steady, {WindmillHud.Percent(you.LockedShare)} locked\n" +
                             $"Whirls  {you.Whirls}\n" +
                             $"You sit {Math.Abs(you.Habit) * 1000.0:0} ms {(you.Habit < 0 ? "ahead of" : "behind")} the click";
        }

        void ShowSettings()
        {
            string notes = stepsPerBeat == 1 ? "Quarter notes" : stepsPerBeat == 2 ? "8th notes" : "16th notes";
            string click = riff == null ? "" : $"\nClick {(metronome.ClickOn ? "on" : "off")}";
            hud.settings.text = $"{riffName}\n{bpm} BPM, {notes}\nLights: {show.Look.genre}{click}";
        }
    }
}
