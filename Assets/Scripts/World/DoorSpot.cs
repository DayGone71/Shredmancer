using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.World
{
    // A door to another scene. Doors aren't saved in the scenes: they're hung on their markers when a scene
    // opens, so every scene has its doors, however old it is. Places has the list.
    public class DoorSpot : RoomSpot
    {
        const float StepsIn = 1.1f; // metres from the door where you come out

        public Places.Door door;

        static string arriveAt; // the marker of the door you're coming out of

        public override void Use(RoomPlayer player)
        {
            arriveAt = door.toMarker;
            if (GameMenu.Go(door.toScene)) return;
            arriveAt = null;
            player.hud.Say("There's nothing behind this door yet. Stop, then run Shredmancer > Play the Game, which builds what's missing.");
        }

        // For the menu: the next scene starts at this object instead of its usual start.
        public static void StartAt(string marker) => arriveAt = marker;

        // Called when a scene has opened, before anything in it starts.
        public static void Hang(string scene)
        {
            foreach (Places.Door door in Places.DoorsIn(scene))
            {
                GameObject old = door.replaces == null ? null : GameObject.Find(door.replaces);
                if (old != null) old.SetActive(false);

                GameObject marker = GameObject.Find(door.marker);
                if (marker == null && door.place != null)
                {
                    marker = new GameObject(door.marker);
                    marker.transform.SetPositionAndRotation(door.place.Value, Quaternion.Euler(0f, door.turn, 0f));
                }
                if (marker == null)
                {
                    Debug.LogWarning($"[World] {scene} has no object called \"{door.marker}\", so there's no door to {door.toScene}.");
                    continue;
                }
                var spot = new GameObject("Door to " + door.toScene).AddComponent<DoorSpot>();
                spot.transform.SetPositionAndRotation(marker.transform.position, marker.transform.rotation);
                spot.door = door;
                spot.prompt = door.prompt;
                spot.boxCentre = new Vector3(0f, 1.05f, 0f);
                spot.boxSize = new Vector3(1.1f, 2.1f, door.wide);
                if (door.marker == arriveAt)
                {
                    PutPlayerAt(marker.transform, StepsIn);
                    arriveAt = null;
                }
            }
            if (arriveAt == null) return;

            // Not a door, but a place in the scene that the menu goes to.
            GameObject start = GameObject.Find(arriveAt);
            if (start != null) PutPlayerAt(start.transform, 0f);
            else Debug.LogWarning($"[World] {scene} has no object called \"{arriveAt}\". It was built before that existed: run Shredmancer > Scenes > {Places.Find(scene)?.builder}.");
            arriveAt = null;
        }

        static void PutPlayerAt(Transform marker, float steps)
        {
            var player = FindFirstObjectByType<RoomPlayer>();
            if (player == null) return;
            var body = player.GetComponent<CharacterController>();
            body.enabled = false; // otherwise it moves the player straight back
            player.transform.SetPositionAndRotation(marker.position + marker.forward * steps + Vector3.up * 0.05f, Quaternion.Euler(0f, marker.eulerAngles.y, 0f));
            body.enabled = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => arriveAt = null;
    }
}
