using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Pit
{
    // The part of PitMosher that leaves the floor: up on the stage, off it again, and over everybody's heads.
    // While they're up there nobody can bump into them, and everything they do is one step after another.
    public partial class PitMosher
    {
        enum Trip { None, WalkToStage, Climb, CrossStage, Pose, RunUp, HopDown, Dive, WaitForLift, Surf, SetDown }

        Trip trip;
        CrowdMove tripMove;   // ClimbStage, StageDive or Crowdsurf
        MoshPit.Lane lane;
        float tripClock;
        Vector3 tripFrom, tripTo;
        float rideFor;        // seconds they want to stay up
        float climbing;       // metres per second, up
        CrowdSurf surf;       // carrying them
        CrowdSurf carrying;   // carried by them, and others

        public override bool Present => trip == Trip.None || trip == Trip.WalkToStage || trip == Trip.WaitForLift;
        public Vector3 stood;  // where they were when they put their hands up
        public float Tipped { get; set; } // degrees, by whoever is trying to keep them up

        // ---- holding somebody up

        public bool CanCarry(CrowdSurf who) =>
            (who == null || who.rider != this) && (carrying == null || carrying == who) && trip == Trip.None && spot == null && !Leaving && !IsDown && calm <= 0f && helping == null;

        public void Carry(CrowdSurf who)
        {
            Wake();
            carrying = who;
            stood = position;
            shoveClock = -1f;
            target = null;
        }

        public void StopCarrying(CrowdSurf who)
        {
            if (carrying != who) return;
            carrying = null;
            if (!moshes && still != null) rest = 0.5f;
        }

        void HoldThemUp()
        {
            Vector3 way = MoshPit.Flat(carrying.PlaceFor(this) - position);
            wish = Vector3.ClampMagnitude(way * 4f, 2.6f);
            Vector3 them = MoshPit.Flat(carrying.position - position);
            Look(carrying.Riding && them.magnitude > 0.35f ? them : carrying.Riding ? carrying.heading : pit.stage - position);
            bool near = carrying.DistanceTo(position) < 1.5f;
            figure.arms = near ? PitFigure.Arms.Lift : PitFigure.Arms.Hang;
            figure.liftTo = carrying.Riding ? carrying.height - pit.Floor : height * 1.12f;
            if (near && Random.value < 0.01f) Show(MouthShape.Ah);
        }

        // ---- going up

        // False if they can't: no way up is free.
        public bool LeaveTheFloor(CrowdMove move)
        {
            if (trip != Trip.None || IsDown || Leaving) return false;
            MoshPit.Lane free = null;
            if (move != CrowdMove.Crowdsurf)
            {
                free = pit.FreeLane(position);
                if (free == null) return false;
            }
            Wake();
            carrying = null;
            StopHelping();
            grudge = target = expecting = null;
            shoveClock = -1f;
            tripMove = move;
            tripClock = 0f;
            rideFor = Random.Range(9f, 16f);
            if (move == CrowdMove.Crowdsurf)
            {
                trip = Trip.WaitForLift;
                surf = pit.StartSurf(this, position);
                if (Random.value < 0.4f && pit.player.Present) HeadFor(pit.player);
                return true;
            }
            lane = free;
            lane.taken = this;
            roaming = true;
            trip = Trip.WalkToStage;
            return true;
        }

        // The part of the trip on the floor, where people can still get in the way.
        void HeadForTheStage(float dt)
        {
            tripClock += dt;
            var foot = new Vector3(lane.x, pit.Floor, pit.deck.yMax + radius + 0.12f);
            Vector3 way = MoshPit.Flat(foot - position);
            WalkTo(foot, 2.4f);
            if (tripClock > 14f)
            {
                EndTrip(); // never mind
                return;
            }
            if (way.magnitude > (tripClock < 6f ? 0.16f : 0.5f)) return; // it can get crowded there
            NextStep(Trip.Climb);
            tripFrom = position;
            tripTo = new Vector3(lane.x, pit.Floor + pit.deckHeight, pit.deck.yMax - 0.4f);
        }

        void WaitForLift(float dt)
        {
            tripClock += dt;
            figure.arms = PitFigure.Arms.Surf;
            surf.position = position;
            surf.along = Facing;
            Look(pit.stage - position);
            if (tripClock > 1f && surf.Hands >= 4 || tripClock > 5f && surf.Hands >= 2)
            {
                surf.heading = -Facing;
                surf.Board(pit.Floor + figure.StandingHips, Vector3.zero);
                NextStep(Trip.Surf);
            }
            else if (tripClock > 9f) EndTrip(); // nobody wants to
        }

        void NextStep(Trip next)
        {
            trip = next;
            tripClock = 0f;
        }

        // Everything off the floor.
        void Travel(float dt)
        {
            tripClock += dt;
            figure.nod = figure.jump = 0f;
            Vector3 before = position;
            switch (trip)
            {
                case Trip.Climb: ClimbUp(); break;
                case Trip.CrossStage: CrossStage(dt); break;
                case Trip.Pose: PoseUpThere(); break;
                case Trip.RunUp: RunUp(dt); break;
                case Trip.HopDown: HopDown(dt); break;
                case Trip.Dive: Dive(dt); break;
                case Trip.Surf: Ride(dt); break;
                case Trip.SetDown: GetSetDown(); break;
            }
            if (trip != Trip.None && trip != Trip.RunUp && trip != Trip.HopDown && trip != Trip.Dive) velocity = MoshPit.Flat(position - before) / dt;
            turnYaw = Mathf.MoveTowardsAngle(turnYaw, wantYaw, dt * 420f);
        }

        void ClimbUp()
        {
            // Hands on the edge, knee up, and there you are.
            float t = Mathf.Clamp01(tripClock / 0.95f);
            position = Vector3.Lerp(MoshPit.Flat(tripFrom), MoshPit.Flat(tripTo), Mathf.SmoothStep(0f, 1f, t * 1.7f - 0.7f))
                       + Vector3.up * Mathf.Lerp(tripFrom.y, tripTo.y, Mathf.SmoothStep(0f, 1f, t * 1.5f));
            Look(Vector3.back);
            figure.arms = t < 0.85f ? PitFigure.Arms.Climb : PitFigure.Arms.Hang;
            figure.liftTo = pit.Floor + pit.deckHeight + 0.06f - position.y;
            figure.crouch = 0.75f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.1f));
            if (t >= 1f) NextStep(Trip.CrossStage);
        }

        void CrossStage(float dt)
        {
            figure.crouch = Mathf.MoveTowards(figure.crouch, 0f, dt * 3f);
            var to = new Vector3(lane.x, position.y, lane.back);
            Vector3 way = to - position;
            figure.arms = PitFigure.Arms.Hang;
            position = Vector3.MoveTowards(position, to, 1.9f * dt);
            Look(way);
            if (way.magnitude > 0.05f) return;
            NextStep(Trip.Pose);
            Show(MouthShape.Scream);
            if (tripMove == CrowdMove.StageDive) surf = pit.StartSurf(this, new Vector3(lane.x, pit.Floor, pit.deck.yMax + 1.9f));
        }

        // Ten seconds of fame.
        void PoseUpThere()
        {
            Look(Vector3.forward);
            figure.arms = tripClock % 2.6f < 1.7f ? PitFigure.Arms.Horns : PitFigure.Arms.Surf;
            if (pit.Playing)
            {
                figure.nod = OnTheBeat;
                figure.jump = 0.16f * (1f - OnTheBeat);
            }
            bool ready = tripMove == CrowdMove.StageDive ? tripClock > 1.6f && surf.Hands >= 4 || tripClock > 6f : tripClock > 7f;
            if (!ready) return;
            if (tripMove == CrowdMove.StageDive && surf.Hands < 3 && Random.value < 0.65f)
            {
                tripMove = CrowdMove.ClimbStage; // on second thoughts. The rest find out the hard way
                pit.EndSurf(surf);
                surf = null;
            }
            figure.standsStill = false; // long legs
            velocity = Vector3.zero;
            NextStep(Trip.RunUp);
        }

        void RunUp(float dt)
        {
            bool dives = tripMove == CrowdMove.StageDive;
            figure.arms = dives ? PitFigure.Arms.Surf : PitFigure.Arms.Hang;
            velocity = Vector3.MoveTowards(velocity, Vector3.forward * (dives ? 4.3f : 2f), dt * 9f);
            position += velocity * dt;
            if (position.z < pit.deck.yMax - 0.1f) return;
            climbing = dives ? 2.1f : 1.4f;
            if (dives)
            {
                figure.carried = position.y + figure.StandingHips;
                position.y = pit.Floor;
                Show(MouthShape.Scream);
            }
            NextStep(dives ? Trip.Dive : Trip.HopDown);
        }

        void HopDown(float dt)
        {
            position += (velocity + Vector3.up * climbing) * dt;
            climbing -= 9.81f * dt;
            figure.arms = PitFigure.Arms.Guard;
            if (position.y > pit.Floor) return;
            figure.crouch = 0.5f; // knees
            hornsFor = 1.5f;
            EndTrip();
        }

        // Back first and feet up. Trust.
        void Dive(float dt)
        {
            position += velocity * dt;
            figure.carried += climbing * dt;
            climbing -= 9.81f * dt;
            figure.lay = Mathf.SmoothStep(0f, 1f, tripClock / 0.42f);
            figure.arms = PitFigure.Arms.Surf;
            if (climbing > 0f) return;
            if (figure.carried < surf.height + 0.05f && MoshPit.Flat(position - surf.position).magnitude < 1.4f && surf.Hands >= 2)
            {
                surf.position = position;
                surf.heading = surf.along = Facing;
                surf.Board(figure.carried, velocity * 0.5f);
                surf.height = figure.carried - 0.05f; // they give a little
                NextStep(Trip.Surf);
                return;
            }
            if (figure.carried < pit.Floor + 0.5f) FallThrough(velocity);
        }

        void Ride(float dt)
        {
            position = surf.position;
            figure.carried = surf.height + 0.10f * size;
            figure.lay = Mathf.MoveTowards(figure.lay, 1f, dt * 1.8f);
            figure.arms = PitFigure.Arms.Surf;
            bool onYou = pit.player.Over == surf;
            if (!onYou) surf.sideways = 0.3f * Mathf.Sin(tripClock * 0.9f + quirk);
            figure.roll = onYou ? Tipped : 16f * Mathf.Sin(tripClock * 1.7f + quirk);
            if (tripClock > 14f) surf.goal = null; // never got there
            // Feet first, more or less.
            surf.along = Vector3.RotateTowards(surf.along, surf.heading, 0.5f * dt, 0f);
            Look(surf.along);
            if (Random.value < 0.4f * dt) Show(Random.value < 0.5f ? MouthShape.Laugh : MouthShape.Scream);

            if (surf.Slipped) FallThrough(surf.velocity);
            else if (tripClock > rideFor && !onYou && surf.goal == null)
            {
                tripFrom = Vector3.up * figure.carried;
                pit.EndSurf(surf);
                surf = null;
                NextStep(Trip.SetDown);
            }
        }

        // Feet first, gently.
        void GetSetDown()
        {
            float t = Mathf.SmoothStep(0f, 1f, tripClock / 0.8f);
            figure.lay = 1f - t;
            figure.roll *= 0.95f;
            figure.carried = Mathf.Lerp(tripFrom.y, pit.Floor + figure.StandingHips, t);
            figure.arms = PitFigure.Arms.Surf;
            if (t < 1f) return;
            hornsFor = 2f;
            Show(MouthShape.Laugh);
            EndTrip();
        }

        // Up there and on the way to somebody. False if they're not going up.
        public bool HeadFor(PitPerson who)
        {
            if (surf == null) return false;
            surf.goal = who;
            return true;
        }

        public void Drop(Vector3 speed)
        {
            if (trip == Trip.Surf) FallThrough(speed);
        }

        void FallThrough(Vector3 speed)
        {
            EndTrip();
            velocity = speed;
            Fall(speed);
            figure.muscles = 0f; // from up here there's no time to do it slowly
        }

        // Back on the floor, wherever that is.
        void EndTrip()
        {
            trip = Trip.None;
            if (lane != null && lane.taken == this) lane.taken = null;
            lane = null;
            if (surf != null) pit.EndSurf(surf);
            surf = null;
            position = MoshPit.Flat(position) + Vector3.up * pit.Floor;
            figure.carried = figure.lay = figure.roll = 0f;
            figure.standsStill = !moshes;
            rest = 1f;
            balance = 1f;
            roaming = !pit.area.Contains(new Vector2(position.x, position.z));
        }
    }
}
