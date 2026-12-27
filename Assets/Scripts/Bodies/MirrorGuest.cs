using Shredmancer.Characters;
using Shredmancer.Room;
using Shredmancer.Talk;
using Shredmancer.World;
using UnityEngine;

namespace Shredmancer.Bodies
{
    // Somebody in the mirror. The glass is a window into the dark then: a camera of its own looks through it from where
    // your eyes are, and only sees its own layer. They really stand behind the wall, where nobody else can see them.
    //
    // They come closer only while you're looking. Get near, and they talk to you (StreamingAssets/Talk/Mirror.txt).
    // Stay away and they wait in the shadows. Don't look for a while and they're gone.
    [DefaultExecutionOrder(100)] // after the talk screen has turned your head
    public class MirrorGuest : MonoBehaviour
    {
        // ---------- Change these as you like ----------

        const float EmptySeconds = 2.5f;                    // the dark is empty for this long
        const float GivesUpAfter = 30f;                     // seconds without being looked at
        const float StartsAt = 7f, ShadowsAt = 3.2f, StopsAt = 0.75f; // metres behind the glass
        const float StandsLower = 0.42f;                    // metres, so their eyes are where yours are
        const float Pace = 0.85f;                           // metres a second
        const float TalksWithin = 1.7f, SeenWithin = 7f;    // metres from you to the glass
        const float SeenAngle = 24f;                        // degrees from the middle of your view
        const float DarkensIn = 1.2f, ClearsIn = 2.5f;      // seconds

        const int Layer = 30;

        public static MirrorGuest Current { get; private set; }

        enum Doing { Empty, Coming, Standing, Leaving, Gone }

        Doing doing = Doing.Empty;
        MirrorSpot mirror;
        RoomPlayer player;
        MirrorDemon demon;
        Camera window;
        RenderTexture picture;
        Renderer glass, night;
        Material glassPaint, auraPaint, nightPaint;
        Transform[] aura;
        float waited, unseen, dark, away = StartsAt;
        bool talked;

        // They stand at the glass, so you can talk to them.
        public bool IsHere => doing == Doing.Standing;

        public static void Call(MirrorSpot mirror, RoomPlayer player, bool isDark = false)
        {
            if (Current != null || !PersonBuilder.Ready) return;
            Current = new GameObject("Mirror Guest").AddComponent<MirrorGuest>();
            Current.mirror = mirror;
            Current.player = player;
            Current.dark = isDark ? 1f : 0f; // it was already dark when you stepped back
            Current.Open();
        }

        public void SendAway()
        {
            if (doing != Doing.Gone) doing = Doing.Leaving;
        }

        // ---------- Every frame ----------

        void Update()
        {
            float time = Time.deltaTime;
            bool seen = IsSeen();
            unseen = seen || TalkScreen.Current != null ? 0f : unseen + time;
            if (unseen > GivesUpAfter && doing != Doing.Gone) doing = Doing.Leaving;

            switch (doing)
            {
                case Doing.Empty:
                    waited += time;
                    if (waited > EmptySeconds) doing = Doing.Coming;
                    break;
                case Doing.Coming:
                    // Out of the shadows only when you're there.
                    float goal = Near ? StopsAt : ShadowsAt;
                    if (seen && away > goal) Drift(-time, goal);
                    if (away <= StopsAt + 0.01f)
                    {
                        doing = Doing.Standing;
                        if (!talked && CanTalk) Talk();
                    }
                    break;
                case Doing.Standing:
                    if (!talked && seen && Near && CanTalk) Talk();
                    break;
                case Doing.Leaving:
                    Drift(time, StartsAt);
                    if (away >= StartsAt - 0.01f) doing = Doing.Gone;
                    break;
                case Doing.Gone:
                    dark -= time / ClearsIn;
                    if (dark > 0f) break;
                    Destroy(gameObject);
                    return;
            }
            if (doing != Doing.Gone) dark = Mathf.Min(1f, dark + time / DarkensIn);
            Place();
        }

        bool CanTalk => player.isActiveAndEnabled && TalkScreen.Current == null && !player.hud.Panel.IsOpen && !GameMenu.IsOpen;
        float Distance => Vector3.Distance(player.eyes.position, mirror.Glass);
        bool Near => Distance < TalksWithin && Vector3.Dot(player.eyes.position - mirror.Glass, mirror.Facing) > 0.1f;

        bool IsSeen()
        {
            Vector3 way = mirror.Glass - player.eyes.position;
            if (way.magnitude > SeenWithin || Vector3.Dot(way, mirror.Facing) > -0.1f || !glass.gameObject.activeInHierarchy) return false;
            if (Vector3.Angle(player.eyes.forward, way) > SeenAngle) return false;
            // The wall it hangs on is right behind it, so stop a little before.
            return !Physics.Raycast(player.eyes.position, way.normalized, way.magnitude - 0.35f, 1 << RoomPlayer.WallLayer, QueryTriggerInteraction.Ignore);
        }

        void Drift(float step, float goal)
        {
            away = Mathf.MoveTowards(away, goal, Mathf.Abs(step) * Pace);
        }

        void Place()
        {
            Vector3 back = -mirror.Facing;
            Transform body = demon.transform;
            body.position = new Vector3(mirror.Glass.x, mirror.FloorY - StandsLower, mirror.Glass.z) + back * away;
            bool turned = doing == Doing.Leaving || doing == Doing.Gone;
            body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(turned ? back : -back), 200f * Time.deltaTime);
            demon.Light(Mathf.Pow(Mathf.InverseLerp(StartsAt * 0.85f, StopsAt + 0.6f, away), 2.4f));
            mirror.enabled = doing == Doing.Standing; // until then there's nothing to press E on
            demon.gameObject.SetActive(doing != Doing.Empty && doing != Doing.Gone);

            float shown = Mathf.SmoothStep(0f, 1f, dark);
            glassPaint.color = new Color(1f, 1f, 1f, shown);
            nightPaint.color = new Color(0f, 0f, 0f, shown);
            float breath = Mathf.Sin(Time.time * 0.9f);
            for (int i = 0; i < aura.Length; i++)
            {
                aura[i].localRotation = Quaternion.Euler(0f, 0f, (i == 0 ? 7f : -9f) * Mathf.Sin(Time.time * (0.31f + i * 0.17f)) + i * 180f);
                aura[i].localScale = new Vector3(1.25f, 1.5f, 1f) * (0.9f + 0.1f * shown + (0.035f + i * 0.02f) * (i == 0 ? breath : -breath));
            }
            auraPaint.color = new Color(1f, 1f, 1f, shown * (0.85f + 0.1f * breath));
        }

        // ---------- Talking ----------

        public void Talk()
        {
            talked = true;
            var guide = new TalkGuide();
            guide.actions["nope"] = () =>
            {
                TalkScreen.Current.Close();
                SendAway();
            };
            // CLAUDE WROTE THIS: a placeholder. Who the name over the words says it is.
            TalkScreen.Open(player, "Mirror", "???", demon.transform, guide).Go("sup");
        }

        // ---------- The window ----------

        void Open()
        {
            demon = MirrorDemon.Create();
            demon.transform.SetParent(transform, false);
            demon.transform.rotation = Quaternion.LookRotation(mirror.Facing);
            foreach (Transform part in demon.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = Layer;
            // Nobody else's lamps reach them, and nobody else's eyes.
            foreach (Light light in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)) light.cullingMask &= ~(1 << Layer);
            player.eyes.GetComponent<Camera>().cullingMask &= ~(1 << Layer);
            Lamp(mirror.Glass + mirror.Facing * 0.3f + Vector3.up * 0.55f, new Color(0.98f, 0.90f, 0.72f), 1.1f, 5f);
            Lamp(mirror.Glass - mirror.Facing * 1.6f + new Vector3(0f, -1.2f, 0.9f), new Color(0.62f, 0.30f, 0.85f), 1.2f, 4f);

            picture = new RenderTexture(512, 648, 24) { antiAliasing = 4 };
            window = new GameObject("Mirror Window").AddComponent<Camera>();
            window.transform.SetParent(transform, false);
            window.gameObject.AddComponent<WithoutFog>();
            window.clearFlags = CameraClearFlags.SolidColor;
            window.backgroundColor = Color.black;
            window.cullingMask = 1 << Layer;
            window.targetTexture = picture;
            window.depth = player.eyes.GetComponent<Camera>().depth - 1f;

            Shader see = Shader.Find("Sprites/Default");
            auraPaint = new Material(see) { mainTexture = Resources.Load<Texture2D>("Body/Aura") };
            glassPaint = new Material(see) { mainTexture = picture };
            nightPaint = new Material(see);
            aura = new[] { Sheet("Aura", 0.006f, auraPaint, 1).transform, Sheet("Aura", 0.008f, auraPaint, 2).transform };
            night = Sheet("Night", 0.009f, nightPaint, 3); // so the old glass never shines through
            glass = Sheet("Dark glass", 0.010f, glassPaint, 4);
            night.transform.localScale = glass.transform.localScale = new Vector3(mirror.glassSize.x, mirror.glassSize.y, 1f);
            Place();
        }

        // With the room it's in, so it's only drawn when that is.
        Renderer Sheet(string name, float before, Material paint, int order)
        {
            GameObject sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sheet.name = name;
            Destroy(sheet.GetComponent<Collider>());
            var holder = new GameObject(name + " place").transform;
            var rooms = FindFirstObjectByType<RoomsInView>();
            int room = rooms == null ? -1 : rooms.PlaceAt(mirror.Glass + mirror.Facing * 0.3f);
            holder.SetParent(room < 0 ? mirror.transform : rooms.places[room].look.transform, false);
            holder.SetPositionAndRotation(mirror.Glass + mirror.Facing * before, Quaternion.LookRotation(-mirror.Facing));
            sheet.transform.SetParent(holder, false);
            sheet.layer = room < 0 ? 0 : rooms.places[room].layer;
            var paper = sheet.GetComponent<Renderer>();
            paper.sharedMaterial = paint;
            paper.sortingOrder = order;
            paper.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return paper;
        }

        void Lamp(Vector3 place, Color colour, float strength, float range)
        {
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.position = place;
            lamp.type = LightType.Point;
            lamp.color = colour;
            lamp.intensity = strength;
            lamp.range = range;
            lamp.cullingMask = 1 << Layer;
        }

        // From your eyes through the four corners of the glass, so it looks as deep as it is.
        void LateUpdate()
        {
            Vector3 eyes = player.eyes.position, from = eyes - mirror.Glass;
            float distance = Vector3.Dot(from, mirror.Facing);
            window.enabled = distance > 0.05f && glass.isVisible;
            if (!window.enabled) return;
            Quaternion inwards = Quaternion.LookRotation(-mirror.Facing);
            window.transform.SetPositionAndRotation(eyes, inwards);
            float across = Vector3.Dot(from, inwards * Vector3.right), up = from.y;
            float near = Mathf.Max(0.02f, distance), share = near / distance;
            Vector2 half = mirror.glassSize * 0.5f;
            window.nearClipPlane = near;
            window.farClipPlane = near + StartsAt + 3f;
            window.projectionMatrix = Matrix4x4.Frustum((-half.x - across) * share, (half.x - across) * share, (-half.y - up) * share, (half.y - up) * share, near, near + StartsAt + 3f);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (mirror != null) mirror.enabled = true;
            if (glass != null) Destroy(glass.transform.parent.gameObject);
            if (night != null) Destroy(night.transform.parent.gameObject);
            if (aura != null) foreach (Transform sheet in aura) if (sheet != null) Destroy(sheet.parent.gameObject);
            Destroy(glassPaint);
            Destroy(auraPaint);
            Destroy(nightPaint);
            if (picture == null) return;
            picture.Release();
            Destroy(picture);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Current = null;
    }

    // The fog of the street doesn't reach into a mirror.
    public class WithoutFog : MonoBehaviour
    {
        bool fog;

        void OnPreRender()
        {
            fog = RenderSettings.fog;
            RenderSettings.fog = false;
        }

        void OnPostRender() => RenderSettings.fog = fog;
    }
}
