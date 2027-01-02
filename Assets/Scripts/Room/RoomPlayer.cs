using System.Collections.Generic;
using Shredmancer.Bodies;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Room
{
    // First-person walking, looking, and pressing E on things.
    //   WASD / arrows  walk
    //   Mouse          look
    //   E              use what you're looking at
    //   Left Shift     hold: the reticle stays on that thing and only your head turns, so you can
    //                  use it with E while watching something else. Let go and you look back at it.
    //                  While you walk, Shift is for running instead.
    //   Esc            let go of the mouse (click to grab it again)
    [RequireComponent(typeof(CharacterController))]
    public class RoomPlayer : MonoBehaviour
    {
        public Transform eyes; // the camera
        public RoomHud hud;
        public float walkSpeed = 2.4f;      // metres per second
        public float mouseSpeed = 0.1f;     // degrees per pixel
        public float reach = 2.2f;          // metres

        public const int WallLayer = 19;    // what you can't use things through: see MarkWalls

        // Running is Left Shift, everywhere. Where there's a crowd, PitPlayer does it and turns this off.
        [System.NonSerialized] public bool runsByItself = true;
        const float RunSpeed = 1.9f;        // times walking speed
        const float RunCosts = 2.2f;         // breath per second, out of 100. You get it back when you walk
        const float WindedBelow = 35f;      // from there on you slow down
        bool walking;

        [Header("How far the head turns while you hold Shift (degrees)")]
        public float headTurn = 80f;
        public float headUp = 65f;
        public float headDown = 70f;
        public float headReturn = 14f; // how fast you look back afterwards

        CharacterController body;
        Camera view;
        RoomSpot[] spots;
        float yaw, pitch;
        int grabbedFrame;

        RoomSpot held;     // what Shift keeps the reticle on, or null
        Vector3 heldPoint; // exactly where, in the world
        bool holding;      // false while the head is on its way back
        float headYaw, headPitch; // on top of yaw and pitch

        // Drunk: your feet don't quite do what you tell them.
        Vector3 steering;       // what you do with the keys, as your feet get it
        Vector3 lurch;          // in the world, metres per second
        float nextLurch = 3f;

        public Vector2 Look => new Vector2(yaw, pitch);

        // Something else moves you: the crowd carries you, or you're climbing. You can still look around.
        // line: what to show where the E prompts go.
        string carriedLine;
        public void Carry(string line) => carriedLine = line;
        public void PutDown() => carriedLine = null;

        // Something else can keep your eyes on a point, like the middle of a circle pit. Forwards then takes
        // you around it, with the middle on your left: A goes in and D goes out. The mouse only glances aside.
        Vector3? eyesOn;
        public bool UsingSomething => held != null;
        public void LockEyes(Vector3 point) => eyesOn = point;

        public void FreeEyes()
        {
            if (eyesOn == null) return;
            eyesOn = null;
            yaw += headYaw; // keep looking where you were looking
            pitch = Mathf.Clamp(pitch + headPitch, -85f, 85f);
            headYaw = headPitch = 0f;
        }

        // Back from a duel, so take the mouse again.
        void OnEnable() => GrabMouse();

        void OnDisable()
        {
            ReleaseMouse();
            FreeEyes();
            LetGo();
            steering = lurch = Vector3.zero;
        }

        void Start()
        {
            body = GetComponent<CharacterController>();
            view = eyes.GetComponent<Camera>();
            spots = FindObjectsByType<RoomSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None); // somebody who is out now can still come home
            MarkWalls();
            yaw = transform.eulerAngles.y;
            eyes.gameObject.AddComponent<DrunkView>();

            if (RoomVisit.TryGetPlace(out Vector3 place, out Vector2 look))
            {
                body.enabled = false; // otherwise it moves us straight back
                transform.position = place;
                body.enabled = true;
                yaw = look.x;
                pitch = look.y;
            }
            Turn(Vector2.zero);
        }

        void Update()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            if (hud.Panel.IsOpen) // it takes all the keys
            {
                body.SimpleMove(Vector3.zero);
                hud.ShowPrompt("");
                hud.Panel.HandleKeys(kb);
                return;
            }

            bool grabbed = Cursor.lockState == CursorLockMode.Locked;
            if (grabbed && Time.frameCount > grabbedFrame && kb.escapeKey.wasPressedThisFrame) ReleaseMouse();
            else if (!grabbed && mouse.leftButton.wasPressedThisFrame) GrabMouse();
            // Grabbing the mouse makes it jump, so skip that movement.
            else if (grabbed && Time.frameCount > grabbedFrame + 2) Turn(mouse.delta.ReadValue() * mouseSpeed);

            if (carriedLine != null)
            {
                LetGo();
                lurch = Vector3.zero;
                hud.ShowPrompt(carriedLine);
                hud.CentreReticle();
                return;
            }

            if (eyesOn.HasValue) FollowWithEyes(eyesOn.Value);
            if (held != null) HoldStill(kb);
            if (held == null) Walk(kb);

            RoomSpot spot = held != null ? held : FindSpot();
            if (held == null && eyesOn == null && spot != null && !walking && kb.leftShiftKey.wasPressedThisFrame) Hold(spot);

            hud.ShowPrompt(spot != null ? "E    " + spot.prompt + (held == null ? ShiftHint : "") : grabbed ? "" : "Click to look around");
            if (held != null) hud.PinReticle(view, heldPoint);
            else hud.CentreReticle();
            if (spot != null) spot.LookedAt(this);
            if (spot != null && kb.eKey.wasPressedThisFrame) TryToUse(spot);
        }

        void TryToUse(RoomSpot spot)
        {
            string problem = spot.whyNot?.Invoke();
            if (problem == null) spot.Use(this);
            else hud.Say(problem);
        }

        const string ShiftHint = "\n<size=60%><color=#FFFFFF99>Hold Shift to look around while you use it</color></size>";

        void Hold(RoomSpot spot)
        {
            held = spot;
            heldPoint = eyes.position + eyes.forward * spot.DistanceAlong(eyes.position, eyes.forward, reach);
            holding = true;
        }

        // The feet stay put. Once Shift is up, the head glides back to where it was.
        void HoldStill(Keyboard kb)
        {
            body.SimpleMove(Vector3.zero);
            lurch = Vector3.zero;
            holding = kb.leftShiftKey.isPressed;
            if (holding) return;

            float left = Mathf.Exp(-Time.deltaTime * headReturn);
            headYaw *= left;
            headPitch *= left;
            if (Mathf.Abs(headYaw) + Mathf.Abs(headPitch) < 0.3f) LetGo();
            Aim();
        }

        void LetGo()
        {
            held = null;
            holding = false;
            headYaw = headPitch = 0f;
        }

        void FollowWithEyes(Vector3 point)
        {
            Vector3 way = point - eyes.position;
            float flat = new Vector2(way.x, way.z).magnitude;
            if (flat < 0.3f) return; // you're standing in it
            float keepUp = 1f - Mathf.Exp(-12f * Time.deltaTime);
            yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, keepUp);
            pitch = Mathf.Lerp(pitch, -Mathf.Atan2(way.y, flat) * Mathf.Rad2Deg, keepUp);
            float glance = Mathf.Exp(-1.5f * Time.deltaTime); // a glance aside drifts back
            headYaw *= glance;
            headPitch *= glance;
            Aim();
        }

        void Walk(Keyboard kb)
        {
            float sideways = Pressed(kb.dKey.isPressed || kb.rightArrowKey.isPressed) - Pressed(kb.aKey.isPressed || kb.leftArrowKey.isPressed);
            float forwards = Pressed(kb.wKey.isPressed || kb.upArrowKey.isPressed) - Pressed(kb.sKey.isPressed || kb.downArrowKey.isPressed);
            Vector3 direction = Vector3.ClampMagnitude(new Vector3(sideways, 0f, forwards), 1f); // diagonals aren't faster
            walking = direction != Vector3.zero;
            float speed = walkSpeed;
            if (runsByItself && walking && kb.leftShiftKey.isPressed)
            {
                speed *= Mathf.Lerp(1.25f, RunSpeed, PlayerBody.Breath / WindedBelow);
                PlayerBody.Spend(RunCosts * Time.deltaTime);
            }
            bool wasOnFloor = body.isGrounded;
            Vector3 feet = transform.rotation * (eyesOn.HasValue ? new Vector3(direction.z, 0f, -direction.x) : direction) * speed;
            body.SimpleMove(Stagger(feet)); // adds gravity by itself
            if (wasOnFloor && !body.isGrounded) StayOnStairs();
        }

        // What's left of where you wanted to go. feet: metres per second, in the world.
        Vector3 Stagger(Vector3 feet)
        {
            float drunk = PlayerBody.Wobble, frame = Time.deltaTime;
            if (drunk < 0.05f || walkSpeed <= 0f) // sober, or on the floor
            {
                lurch = Vector3.zero;
                return steering = feet;
            }
            // You start late and stop late, and while you walk you can't tell where the next step goes or how big it is.
            // Standing still you stay where you are: the swaying is only in your head.
            steering = Vector3.Lerp(steering, feet, 1f - Mathf.Exp(-12f / drunk * frame));
            float turn = Noise(0.55f, 3f) + 0.5f * Noise(1.6f, 40f), push = Noise(0.8f, 80f);
            Vector3 way = Quaternion.Euler(0f, turn * 14f * drunk, 0f) * steering * Mathf.Clamp(1f + push * 0.2f * drunk, 0.35f, 1.4f);

            // Nearly out, your feet also go somewhere without you.
            float stumbling = PlayerBody.Stumbling;
            bool moving = steering.magnitude > walkSpeed * 0.3f;
            if (stumbling > 0f && moving) nextLurch -= frame * stumbling;
            if (nextLurch <= 0f)
            {
                nextLurch = Random.Range(0.9f, 2.5f);
                lurch += Quaternion.Euler(0f, Random.Range(-110f, 110f), 0f) * transform.forward * Random.Range(1.3f, 3f);
            }
            lurch *= Mathf.Exp(-3.2f * frame);
            return way + lurch;

            static float Noise(float speed, float row) => Mathf.Clamp(Mathf.PerlinNoise(Time.time * speed, row) * 2f - 1f, -1f, 1f);
        }

        // Walking down, the feet follow the stairs. Without this you'd float off every step and drop.
        void StayOnStairs()
        {
            const float above = 0.1f, stepDown = 0.35f;
            if (Physics.Raycast(transform.position + Vector3.up * above, Vector3.down, out RaycastHit floor, above + stepDown, ~0, QueryTriggerInteraction.Ignore))
                body.Move(Vector3.down * Mathf.Max(0f, floor.distance - above));
        }

        static float Pressed(bool key) => key ? 1f : 0f;

        // The body turns left and right, only the eyes go up and down.
        void Turn(Vector2 degrees)
        {
            if (holding || eyesOn.HasValue)
            {
                headYaw = Mathf.Clamp(headYaw + degrees.x, -headTurn, headTurn);
                // If you were already looking further up or down than the limit, that stays allowed.
                float highest = Mathf.Min(-headUp, pitch), lowest = Mathf.Max(headDown, pitch);
                headPitch = Mathf.Clamp(pitch + headPitch - degrees.y, highest, lowest) - pitch;
            }
            else if (held == null)
            {
                yaw += degrees.x;
                pitch = Mathf.Clamp(pitch - degrees.y, -85f, 85f);
            }
            Aim();
        }

        void Aim()
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 swim = PlayerBody.Swim; // drunk, dizzy or out of breath
            Vector3 tip = transform.InverseTransformDirection(lurch) * 4f; // your head goes along with your feet
            eyes.localRotation = Quaternion.Euler(pitch + headPitch + swim.x + tip.z, headYaw + swim.y, swim.z - tip.x);
        }

        // Invisible blocks with one of these names are walls, in every scene. Nothing behind them can be used.
        // Furniture, fences and counters aren't in here, because you can reach over or around those.
        static readonly HashSet<string> Walls = new HashSet<string>
        {
            "Wall block", "Window block", "Building block", "Front wall", "Door block", "Floor block", "Ceiling block", "Landing block",
            "Left block", "Right block", "Entrance block", "East block", "West block", "North block", "South block",
        };

        static void MarkWalls()
        {
            foreach (BoxCollider block in FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (Walls.Contains(block.name)) block.gameObject.layer = WallLayer;
        }

        // The closest spot along the line of sight, or null. Not through a wall.
        RoomSpot FindSpot()
        {
            RoomSpot closest = null;
            float closestDistance = reach;
            foreach (RoomSpot spot in spots)
            {
                if (spot == null || !spot.isActiveAndEnabled) continue;
                float distance = spot.DistanceAlong(eyes.position, eyes.forward, reach);
                if (distance > closestDistance || BehindWall(spot, distance)) continue;
                closest = spot;
                closestDistance = distance;
            }
            return closest;
        }

        // The box around a thing on a wall can stick out on the other side, and you can even stand in it there.
        // So it's not enough that the box comes first: the middle of it has to be on your side as well.
        bool BehindWall(RoomSpot spot, float distance)
        {
            if (!Physics.Raycast(eyes.position, eyes.forward, out RaycastHit wall, reach, 1 << WallLayer, QueryTriggerInteraction.Ignore)) return false;
            if (wall.distance < distance) return true;
            Vector3 middle = spot.MiddleAt(eyes.position.y);
            if (!Physics.Linecast(eyes.position, middle, out wall, 1 << WallLayer, QueryTriggerInteraction.Ignore)) return false;
            return (wall.collider.ClosestPoint(middle) - middle).sqrMagnitude > 0.0001f; // a door is in the wall itself, and that's fine
        }

        void GrabMouse()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            grabbedFrame = Time.frameCount;
        }

        static void ReleaseMouse()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
