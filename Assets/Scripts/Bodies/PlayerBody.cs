using System;
using Shredmancer.Days;
using Shredmancer.Drinks;
using Shredmancer.Pit;
using Shredmancer.Room;
using Shredmancer.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shredmancer.Bodies
{
    // The player's one body, that everything touches. It makes itself when the game starts and stays, so no scene
    // needs to have it. It follows the clock by itself: hours that go by make you tired, hungry, sober and healed.
    //
    // Whatever does something to you calls one of these:
    //   PlayerBody.Spend(4f)             it takes breath
    //   PlayerBody.Tire(8f)              it takes energy
    //   PlayerBody.Hit(...), Fell(...)   somebody ran into you, or you went down
    //   PlayerBody.Eat(45f, 10f)         how much it fills, and how good it is
    //   PlayerBody.Drink(20f), Smoke()   drinks raise the buzz and lend you breath, smokes hold the buzz and calm you
    //   PlayerBody.Coffee(...)           energy now, less calm meanwhile, and you owe it back when it wears off
    //   PlayerBody.SmokeJ()              holds off hunger, which comes back bigger
    //   PlayerBody.Train(...)            stamina, strength or calm, for good
    // F9 shows all the numbers (BodyNumbers), and what happened to them (BodyLog).
    // Whatever your body should matter for asks one of these, where 1 = a new game:
    //   Grace      how much you may be off, playing live
    //   Fuel       what good or bad food does to everything
    // The pit does it the other way round: it reads its own numbers in PitBody, and this fills them in.
    // All of it works whether or not you can see it. The names and numbers are in BodyRules.
    public class PlayerBody : MonoBehaviour
    {
        static PlayerBody instance;

        float restingFor;
        static float breath = 100f, debt;

        // ---------- The numbers ----------

        public static BodyState State
        {
            get
            {
                PlayerSave save = PlayerSave.Current;
                BodyState body = save.body ??= new BodyState();
                if (body.condition == null || body.condition.Length != 6) body.condition = new BodyState().condition;
                if (body.livedUntil < 0) // a new game, or a save from before there was a body
                {
                    body.livedUntil = save.time;
                    body.energy = Mathf.Clamp(100f - (float)(save.time - save.wokeAt) * BodyRules.EnergyPerHour, 0f, 100f);
                }
                return body;
            }
        }

        public static float Breath => breath; // 0 to 100
        public static float Debt => debt;     // breath you still owe

        public static bool IsTired => State.energy < BodyRules.TiredBelow;
        public static bool IsHungry => IsHungryOn(State);
        static bool IsHungryOn(BodyState body) => body.jLeft <= 0f && body.food < BodyRules.HungryBelow;

        // Too much of a good thing. Wobble goes up to DrunkAtMost and is for how you move and see, Drunk stops at 1.
        public static float Wobble => BodyRules.DrunkAtMost * Mathf.Pow(Mathf.Clamp01(State.buzz / 100f), BodyRules.DrunkCurve);
        public static float Drunk => Mathf.Clamp01(Wobble);

        // 0..1: nearly out, so your feet go without you.
        public static float Stumbling => State.buzz < BodyRules.StumbleFrom ? 0f : Mathf.Lerp(0.6f, 1f, Mathf.InverseLerp(BodyRules.StumbleFrom, 100f, State.buzz));

        // 0..1: how badly you see double.
        public static float Blur => State.buzz < BodyRules.BlurFrom ? 0f : Mathf.Lerp(BodyRules.BlurAtFirst, 1f, Mathf.InverseLerp(BodyRules.BlurFrom, 100f, State.buzz));

        // Your calm right now: the trained part, a drink that takes the edge off, and being tired.
        public static float CalmNow => CalmOf(State);

        public static float CalmOf(BodyState body) => Mathf.Clamp(body.calm + LooseCalm(body) + (body.smokeLeft > 0f ? BodyRules.SmokeCalm : 0f)
                                                                  + (body.energy < BodyRules.TiredBelow ? BodyRules.TiredCalm : 0f) - body.jitters, 0f, 100f);

        public static float LooseCalm(BodyState body)
            => BodyRules.LooseCalm * (body.buzz < BodyRules.LooseAt ? body.buzz / BodyRules.LooseAt : Mathf.InverseLerp(BodyRules.LooseUntil, BodyRules.LooseAt, body.buzz));

        // ---------- What it does for you, 1 = like in a new game ----------

        public static float Grace => BodyRules.Nerves(CalmNow) * Fuel * Mathf.Lerp(1f, 0.6f, Drunk) * Hurt(Arms, BodyRules.ArmsPlaying);

        // 1 = fresh enough, 0 = completely out of breath.
        static float Fresh => Mathf.Clamp01(breath / BodyRules.WindedBelow);

        // How your view swims: x = up and down, y = sideways, z = tilt (degrees). RoomPlayer adds it to where you look.
        public static Vector3 Swim { get; private set; }

        public static float Fuel => BodyRules.Fuel(State.foodQuality);
        public static float Lungs => BodyRules.Lungs(State.stamina) * Fuel;
        static float Arms => (State[BodyPart.LeftArm] + State[BodyPart.RightArm]) * 0.5f;
        static float LegsNow => (State[BodyPart.LeftLeg] + State[BodyPart.RightLeg]) * 0.5f;
        static float Wrecked(float condition) => Mathf.InverseLerp(BodyRules.HurtBelow, 0f, condition);
        static float Hurt(float condition, float atWorst) => Mathf.Lerp(1f, atWorst, Wrecked(condition));

        // The share of your breath that the drinks in you pay for now, and want back later.
        public static float Lent => BodyRules.LentAtMost * Mathf.Clamp01(State.buzz / BodyRules.LendsMostAt);

        // ---------- Things that happen to you ----------

        public static void Spend(float points)
        {
            float before = breath;
            points /= Lungs;
            float lent = Mathf.Min(points * Lent, BodyRules.MostDebt - debt);
            debt += lent;
            breath = Mathf.Max(0f, breath - (points - lent));
            if (instance != null) instance.restingFor = 0f;
            float used = before - breath;
            State.stamina = Keep(State.stamina + used * BodyRules.StaminaPerBreath);
            Tire(used * BodyRules.EnergyPerBreath);
        }

        public static void Tire(float points) => State.energy = Keep(State.energy - points);

        // fills: how much, quality: how good it is, from 0 = junk to 100. It mixes with what's in there.
        public static void Eat(float fills, float quality)
        {
            using BodyLog.Scope log = BodyLog.During("Something to eat");
            BodyState body = State;
            if (body.food + fills > 0f) body.foodQuality = Keep((body.food * body.foodQuality + fills * quality) / (body.food + fills));
            body.food = Keep(body.food + fills);
        }

        public static bool FeelsLikeSmoking => State.buzz >= BodyRules.SmokeFrom;

        // False when you don't feel like one: that takes a few drinks.
        public static bool Smoke()
        {
            if (!FeelsLikeSmoking) return false;
            using BodyLog.Scope log = BodyLog.During("A smoke");
            BodyState body = State;
            body.smokeLeft = BodyRules.SmokeHours;
            body.stamina = Keep(body.stamina - BodyRules.SmokeStamina);
            breath = Keep(breath - BodyRules.SmokeBreath);
            if (body.buzz >= BodyRules.OverTheEdgeFrom) Drink(BodyRules.OverTheEdge);
            return true;
        }

        // A J. Every kind holds off hunger now and brings it back bigger. What a strain does on top of that goes with
        // whoever calls this, once there are strains.
        public static void SmokeJ()
        {
            using BodyLog.Scope log = BodyLog.During("A J");
            State.jLeft = BodyRules.JHours;
        }

        public static void Drink(float points)
        {
            using BodyLog.Scope log = BodyLog.During("A drink");
            State.buzz = Keep(State.buzz + points);
        }

        // What's cold and goes down in one go.
        public static void CatchBreath(float points) => breath = Keep(breath + points);

        // lends: energy, right away. hours: how long until you have to pay for it. jitters: the calm it costs meanwhile.
        public static void Coffee(float lends, float hours, float jitters)
        {
            using BodyLog.Scope log = BodyLog.During("Coffee");
            BodyState body = State;
            float got = Mathf.Min(lends, 100f - body.energy);
            body.energy += got;
            body.energyOwed += got * BodyRules.CoffeeOwes;
            body.wiredLeft = Mathf.Max(body.wiredLeft, hours);
            body.jitters = Mathf.Min(body.jitters + jitters, BodyRules.MostJitters);
            BodyReadout.Call(BodySignal.Energy); // you feel it kick in
        }

        public static void Train(float stamina = 0f, float strength = 0f, float calm = 0f)
        {
            BodyState body = State;
            body.stamina = Keep(body.stamina + stamina);
            body.strength = Keep(body.strength + strength);
            body.calm = Keep(body.calm + calm);
        }

        // change: how much your speed changed, as you see it (x = to the right, z = forwards). The part that was hit is
        // on the other side of that: thrown to the left means it came from the right.
        // leftUp, rightUp: the arms you had up. They take less than the rest of you would have.
        public static void Hit(Vector3 change, bool leftUp = false, bool rightUp = false)
        {
            float size = new Vector2(change.x, change.z).magnitude;
            if (size < BodyRules.SmallestHit) return;
            using BodyLog.Scope log = BodyLog.During("A hit");
            float hurt = size * BodyRules.HurtPerHit;
            bool fromTheSide = Mathf.Abs(change.x) > Mathf.Abs(change.z), fromTheRight = change.x < 0f, fromBehind = !fromTheSide && change.z > 0f;
            bool left = leftUp && !fromBehind && !(fromTheSide && fromTheRight), right = rightUp && !fromBehind && !(fromTheSide && !fromTheRight);
            if (left || right)
            {
                hurt *= BodyRules.BlockedShare * (left && right ? 0.5f : 1f);
                if (left) Damage(BodyPart.LeftArm, hurt);
                if (right) Damage(BodyPart.RightArm, hurt);
                return;
            }
            if (fromTheSide)
            {
                Damage(fromTheRight ? BodyPart.RightArm : BodyPart.LeftArm, hurt * 0.75f);
                Damage(BodyPart.Chest, hurt * 0.25f);
                return;
            }
            Damage(BodyPart.Chest, hurt * 0.7f);
            Damage(BodyPart.Head, hurt * 0.3f);
        }

        // Falling and tripping go to the legs, and never quite evenly. hard: 0..1
        public static void Fell(float hard)
        {
            using BodyLog.Scope log = BodyLog.During("A fall");
            float right = UnityEngine.Random.Range(0.2f, 0.8f);
            Damage(BodyPart.LeftLeg, BodyRules.FallHurts * hard * (1f - right));
            Damage(BodyPart.RightLeg, BodyRules.FallHurts * hard * right);
        }

        public static void Damage(BodyPart part, float points) => State[part] -= points;

        // DayClock calls this instead of letting the hours of sleep count as hours awake.
        public static void Sleep(double hours)
        {
            using BodyLog.Scope log = BodyLog.During($"{hours:0.#} h of sleep");
            Live(State, DayClock.Now - State.livedUntil, false);
            Live(State, hours, true);
            State.livedUntil = DayClock.Now + hours;
            breath = 100f;
            debt = 0f;
        }

        static float Keep(float value) => Mathf.Clamp(value, 0f, 100f);

        // ---------- Time ----------

        // In steps, because being hungry halfway makes a difference.
        static void Live(BodyState body, double hours, bool asleep)
        {
            while (hours > 0.0)
            {
                float step = (float)Math.Min(hours, 1.0);
                hours -= step;
                float high = Mathf.Min(step, body.jLeft); // the part of this hour that you aren't hungry
                body.jLeft -= high;
                float wired = Mathf.Min(step, body.wiredLeft); // the part of this hour that a coffee still works
                body.wiredLeft -= wired;
                if (body.wiredLeft <= 0f) body.jitters = 0f;
                float crash = Mathf.Min(body.energyOwed, (step - wired) * BodyRules.CrashPerHour);
                body.energyOwed -= crash;
                float perHour = asleep ? BodyRules.FoodPerHourAsleep : BodyRules.FoodPerHour;
                body.foodOwed += high * perHour * BodyRules.MunchiesOwe;
                float munchies = Mathf.Min(body.foodOwed, (step - high) * BodyRules.MunchiesPerHour);
                body.foodOwed -= munchies;
                body.food = Keep(body.food - (step - high) * perHour - munchies);
                body.energy = Keep(asleep ? body.energy + (step - wired + wired * BodyRules.WiredSleep) * BodyRules.EnergyPerHourAsleep - crash
                                          : body.energy - step * BodyRules.EnergyPerHour * (IsHungryOn(body) ? BodyRules.HungryDrain : 1f) - crash);
                float held = Mathf.Min(step, body.smokeLeft); // the part of this hour that a smoke still holds it
                body.smokeLeft -= held;
                body.buzz = Keep(body.buzz - (step - held + held * BodyRules.SmokeHolds) * BodyRules.BuzzPerHour);
                if (body.food < BodyRules.FastingBelow)
                    body.foodQuality = Keep(body.foodQuality + step * BodyRules.FastingPerHour * (1f - body.food / BodyRules.FastingBelow));
                for (int i = 0; i < body.condition.Length; i++)
                    body.condition[i] = Keep(body.condition[i] + step * BodyRules.Fuel(body.foodQuality) * (asleep ? BodyRules.HealPerHourAsleep : BodyRules.HealPerHour));
            }
        }

        // How you'd be after that many hours awake, if you did nothing in them.
        public static BodyState Later(float hours)
        {
            BodyState body = State.Copy();
            Live(body, hours, false);
            return body;
        }

        // Says it when something stops working.
        static void LiveOn(BodyState body, double hours)
        {
            bool wired = body.wiredLeft > 0f, high = body.jLeft > 0f, smoked = body.smokeLeft > 0f, paying = body.energyOwed > 0f;
            Live(body, hours, false);
            if (wired && body.wiredLeft <= 0f)
            {
                BodyLog.Note($"The coffee stops working. It wants {body.energyOwed:0.0} energy back");
                BodyReadout.Call(BodySignal.Energy);
            }
            if (paying && body.energyOwed <= 0f) BodyLog.Note("The coffee is paid for");
            if (high && body.jLeft <= 0f) BodyLog.Note($"The J wears off. It wants {body.foodOwed:0.0} food");
            if (smoked && body.smokeLeft <= 0f) BodyLog.Note("The smoke wears off");
        }

        // ---------- The mosh pit ----------

        void JoinThePit()
        {
            PitBody.Tired += PitTired;
            PitBody.Fell += PitFell;
            PitBody.Hit += Hit;
        }

        void LeaveThePit()
        {
            PitBody.Tired -= PitTired;
            PitBody.Fell -= PitFell;
            PitBody.Hit -= Hit;
        }

        // effort: 1 = a shove with everything you've got.
        static void PitTired(float effort)
        {
            Spend(effort * BodyRules.ShoveCosts);
            Train(strength: effort * BodyRules.StrengthPerShove * (effort > 0.25f ? 1f : 0f)); // running isn't lifting
        }

        static void PitFell(float hard, bool tripped) => Fell(hard);

        static void TellThePit()
        {
            PitBody.Strength = Mathf.Clamp01(BodyRules.PitStrength(State.strength) * Fuel * Hurt(Arms, BodyRules.ArmsShove));
            PitBody.Stamina = breath / 100f;
            PitBody.Drunk = Drunk;
            PitBody.Stumbling = Stumbling;
            PitBody.Legs = LegsNow / 100f;
        }

        void Update()
        {
            BodyState body = State;
            double now = DayClock.Now;
            if (now > body.livedUntil) LiveOn(body, now - body.livedUntil);
            body.livedUntil = now;

            restingFor += Time.deltaTime;
            if (debt > 0f && (restingFor > BodyRules.DebtLandsAfter || body.buzz <= 0f))
            {
                // You've slowed down, and now it all comes at once.
                float due = Mathf.Min(debt, BodyRules.DebtPerSecond * Time.deltaTime);
                debt -= due;
                breath = Keep(breath - due);
                Tire(due * BodyRules.EnergyPerBreath);
            }
            else if (restingFor > BodyRules.CatchBreathAfter)
            {
                float back = BodyRules.BreathBack * Lungs * Hurt(body[BodyPart.Chest], BodyRules.ChestBreath) * (IsHungry ? 0.7f : 1f);
                breath = Keep(breath + back * Time.deltaTime);
            }
            Swim = Swimming(Time.time);
            TellThePit();
        }

        static Vector3 Swimming(float time)
        {
            float dizzy = Mathf.Max(Wobble, 0.5f * Mathf.InverseLerp(40f, 0f, State[BodyPart.Head])) * BodyRules.Swaying;
            float panting = 1f - Fresh;
            return new Vector3(dizzy * 0.6f * Mathf.Sin(time * 0.83f) + panting * 0.9f * Mathf.Sin(time * 6.5f),
                               dizzy * Mathf.Sin(time * 0.61f + 1f),
                               dizzy * 1.3f * Mathf.Sin(time * 0.47f + 2f));
        }

        // ---------- Starting, and new scenes ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            var thing = new GameObject("Player Body");
            DontDestroyOnLoad(thing);
            breath = 100f;
            debt = 0f;
            Swim = Vector3.zero;
            instance = thing.AddComponent<PlayerBody>();
            BodyReadout.Create(thing.transform);
            BodyNumbers.Create(thing.transform);
            SceneManager.sceneLoaded += instance.Arrived;
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= Arrived;
            LeaveThePit();
        }

        // In case Unity doesn't report the very first scene.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void FirstScene() => instance.Arrived(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        Scene arrivedIn;

        // Before anything in the scene starts, so the player finds these with the other things to press E on.
        void Arrived(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive || arrivedIn == scene) return; // the first scene is neither Single nor Additive
            arrivedIn = scene;
            MirrorSpot.Hang(scene.name);
            EatSpot.Hang(scene.name);
            OrderSpot.Hang(scene.name);
        }

        // ---------- Codes for the notepad ----------

        void Start()
        {
            JoinThePit();
            DevKeys.NewPage(this, "Your body")
                .Add(1, "readout on / off", () => State.seesReadout = !State.seesReadout)
                .Add(2, "look in a mirror", LookInAMirror)
                .Add(3, "take a beating", TakeABeating)
                .Add(4, "good as new", GoodAsNew)
                .Add(5, "ALL THE NUMBERS (or F9)", BodyNumbers.Toggle)
                .Add(7, "stronger", () => Train(strength: 20f))
                .Add(8, "more stamina", () => Train(stamina: 20f))
                .Add(9, "calmer", () => Train(calm: 20f))
                .Add(0, "untrained again", Untrain);
            DevKeys.NewPage(this, "What goes in it")
                .Add(1, "a drink", () => Drink(20f))
                .Add(2, "a smoke (needs a buzz)", () => Smoke())
                .Add(3, "sober up", () => State.buzz = State.smokeLeft = 0f)
                .Add(4, "junk food", () => Eat(BodyRules.JunkFills, BodyRules.JunkQuality))
                .Add(5, "good food", () => Eat(BodyRules.GoodFills, BodyRules.GoodQuality))
                .Add(6, "starving", () => State.food = 5f)
                .Add(7, "a J (hungry later)", SmokeJ);
            DevKeys.NewPage(this, "The mirror")
                .Add(1, "call them (at Jay's)", CallThem)
                .Add(2, "send them away", SendThemAway)
                .Add(3, "my drawing is the shape", KeepTheShape);
        }

        // The page for the mirror. Draw on the glass first, and step back.
        static void KeepTheShape()
        {
            GlassMarks drawn = State.glass;
            if (drawn != null && drawn.circles.Count + drawn.lines.Count > 0) MirrorShape.Save(drawn);
        }

        static void CallThem()
        {
            var mirror = FindFirstObjectByType<MirrorSpot>();
            var player = FindFirstObjectByType<RoomPlayer>();
            if (mirror != null && player != null) MirrorGuest.Call(mirror, player);
        }

        static void SendThemAway()
        {
            if (MirrorGuest.Current != null) MirrorGuest.Current.SendAway();
        }

        static void Untrain()
        {
            State.stamina = BodyRules.StartStamina;
            State.strength = BodyRules.StartStrength;
            State.calm = BodyRules.StartCalm;
        }

        static void LookInAMirror()
        {
            var player = FindFirstObjectByType<RoomPlayer>();
            if (player != null) MirrorScreen.Open(player);
        }

        static void TakeABeating()
        {
            using BodyLog.Scope log = BodyLog.During("A beating");
            for (int i = 0; i < 6; i++) Damage((BodyPart)i, UnityEngine.Random.Range(5f, 30f));
        }

        static void GoodAsNew()
        {
            BodyState body = State;
            body.energy = body.food = body.foodQuality = breath = 100f;
            body.buzz = body.smokeLeft = body.jLeft = body.foodOwed = body.wiredLeft = body.energyOwed = body.jitters = debt = 0f;
            for (int i = 0; i < 6; i++) body[(BodyPart)i] = 100f;
        }
    }
}
