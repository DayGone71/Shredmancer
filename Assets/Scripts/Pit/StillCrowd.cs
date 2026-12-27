using System.Collections.Generic;
using System.Linq;
using Shredmancer.Characters;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shredmancer.Pit
{
    // Everybody who is only standing there. Each of them is a simple copy of a real person that takes over
    // whatever pose the real one was in. After that only the feet, the neck and sometimes an arm move.
    // All their clothes and faces go into one big picture, so ten people are drawn as if they were one thing.
    // The real person waits, switched off, until somebody gets close. See PitMosher.Wake.
    public class StillCrowd
    {
        const int PerMesh = 10, AtlasHeight = 4096;
        int atlasWidth = 2048;

        // A picture on somebody, and which part of it they use. No picture = just a colour.
        readonly struct Look : System.IEquatable<Look>
        {
            public readonly Texture picture;
            public readonly Color colour;
            public readonly Rect window;
            public readonly bool face;

            public Look(Texture picture, Color colour, Rect window, bool face)
            {
                this.picture = picture;
                this.colour = colour;
                this.window = window;
                this.face = face;
            }

            public bool Equals(Look other) => picture == other.picture && colour.Equals(other.colour) && window.Equals(other.window);
            public override bool Equals(object other) => other is Look look && Equals(look);
            public override int GetHashCode() => (picture != null ? picture.GetHashCode() : 0) ^ colour.GetHashCode() ^ window.GetHashCode();
        }

        class Copy
        {
            public readonly List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<int> triangles = new List<int>();
            public readonly List<(int first, Look look)> parts = new List<(int, Look)>();
            public Vector3 neck, start, last;
            public Transform feet;
            public readonly List<byte> joints = new List<byte>(); // for every corner, the joint it hangs on
            public Vector3[] places;                              // where the joints were when the copy was made
            public Quaternion[] turns;
            public Transform[] bones;                             // the joints, then the things in their hand
            public readonly Vector3[] posePlace = new Vector3[Held]; // the joints as they stand there
            public readonly Quaternion[] poseTurn = new Quaternion[Held];
            public readonly Vector3[] armPlace = new Vector3[3];  // the right arm in the middle of a gesture
            public readonly Quaternion[] armTurn = new Quaternion[3];
            public bool strode;
            public int mouth, eyes;
            public SkinnedMeshRenderer drawnBy;
        }

        struct Shape
        {
            public Vector3[] vertices, normals;
            public Vector2[] uvs;
            public int[] triangles;
        }

        readonly List<Copy> copies = new List<Copy>();
        readonly Dictionary<(string, bool), Shape> simple = new Dictionary<(string, bool), Shape>();
        Material shared;
        readonly List<Object> made = new List<Object>();

        const int Torso = 0, Head = 1, RightArm = 5, RightHand = 7, Legs = 8, Held = 14; // see PitFigure.Joints
        // After the two things in their hand come the faces: a few mouths and eyes, of which one each is shown.
        const int Mouths = Held + 2, Lids = Mouths + 4, Bones = Lids + 3;
        static readonly CrowdLook[] mouthLooks = { CrowdLook.Plain, CrowdLook.Focused, CrowdLook.Smile, CrowdLook.Stoked };
        static readonly float[] eyeLids = { 0f, 0.45f, 1f };

        // The eyelids Add is going to need. They're kept, so this can be done beforehand.
        public static void PaintEyes(WindmillBody body)
        {
            EyeLook look = body.GetComponentInChildren<Eyes>().look;
            Color skin = body.GetComponent<Person>().recipe.skin;
            for (int i = 1; i < eyeLids.Length; i++) look.PictureWithLids(skin, eyeLids[i]);
        }

        // Copies somebody exactly as they stand now, hair and all. Do this before PartMerger gets to them.
        // held: things in their right hand, which Hold shows and hides.
        public int Add(Transform person, Transform[] joints, Color skin, params Transform[] held)
        {
            var copy = new Copy { start = person.position };
            Matrix4x4 home = Matrix4x4.TRS(person.position, person.rotation, Vector3.one).inverse;
            copy.neck = home.MultiplyPoint3x4(joints[Head].position);
            Quaternion back = Quaternion.Inverse(person.rotation);
            copy.places = joints.Select(joint => back * (joint.position - person.position)).ToArray();
            copy.turns = joints.Select(joint => back * joint.rotation).ToArray();
            var all = joints.Concat(held).ToArray();
            var block = new MaterialPropertyBlock();

            foreach (MeshRenderer renderer in person.GetComponentsInChildren<MeshRenderer>())
            {
                var filter = renderer.GetComponent<MeshFilter>();
                Mesh mesh = filter != null ? filter.sharedMesh : null;
                Material material = renderer.sharedMaterial;
                if (!renderer.enabled || mesh == null || !mesh.isReadable || material == null) continue;

                Matrix4x4 place = home * renderer.transform.localToWorldMatrix;
                Matrix4x4 tilt = place.inverse.transpose; // keeps the shading right on stretched parts
                bool mirrored = place.determinant < 0f;
                // Eyes and mouths have a picture of their own on top of the shared material.
                renderer.GetPropertyBlock(block);
                Texture own = block.isEmpty ? null : block.GetTexture("_MainTex");
                Vector2 scale = material.mainTextureScale, shift = material.mainTextureOffset;
                Vector4 moved = own != null ? block.GetVector("_MainTex_ST") : Vector4.zero;
                if (moved.x != 0f)
                {
                    scale = new Vector2(moved.x, moved.y);
                    shift = new Vector2(moved.z, moved.w);
                }

                // A simpler face is flatter, so the eyes have to lie deeper to stay behind their lids.
                var eyes = renderer.GetComponent<Eyes>();
                var mouth = renderer.GetComponent<Mouth>();
                if (own != null && eyes != null) place *= Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * 0.97f);

                if (mouth != null && mouth.set != null)
                    for (int i = 0; i < mouthLooks.Length; i++)
                        AddPart(CrowdFaces.Bent(mesh, CrowdFaces.Curl(mouthLooks[i])), mouth.set.Picture(CrowdFaces.Mouth(mouthLooks[i])), Mouths + i);
                else if (eyes != null)
                    for (int i = 0; i < eyeLids.Length; i++)
                        AddPart(mesh, i == 0 ? own : eyes.look.PictureWithLids(skin, eyeLids[i]), Lids + i);
                else AddPart(mesh, own != null ? own : material.mainTexture, JointOf(renderer.transform));

                void AddPart(Mesh part, Texture picture, int joint)
                {
                    Shape shape = Simplify(part, renderer.transform.lossyScale);
                    int first = copy.vertices.Count;
                    Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
                    for (int i = 0; i < shape.vertices.Length; i++)
                    {
                        copy.vertices.Add(place.MultiplyPoint3x4(shape.vertices[i]));
                        copy.normals.Add(tilt.MultiplyVector(shape.normals[i]).normalized);
                        Vector2 uv = Vector2.Scale(shape.uvs[i], scale) + shift;
                        low = Vector2.Min(low, uv);
                        high = Vector2.Max(high, uv);
                        copy.uvs.Add(uv);
                        copy.joints.Add((byte)joint);
                    }
                    for (int i = 0; i < shape.triangles.Length; i += 3)
                    {
                        copy.triangles.Add(first + shape.triangles[i]);
                        copy.triangles.Add(first + shape.triangles[i + (mirrored ? 2 : 1)]);
                        copy.triangles.Add(first + shape.triangles[i + (mirrored ? 1 : 2)]);
                    }
                    copy.parts.Add((first, picture == null
                        ? new Look(null, material.color, new Rect(), false)
                        : new Look(picture, Color.white, Window(low, high), renderer.name == "Head")));
                }
            }
            copies.Add(copy);
            return copies.Count - 1;

            int JointOf(Transform part)
            {
                for (; part != null && part != person; part = part.parent)
                {
                    int joint = System.Array.IndexOf(all, part);
                    if (joint >= 0) return joint;
                }
                return Torso;
            }
        }

        // The whole picture, unless they use more than that because it repeats.
        static Rect Window(Vector2 low, Vector2 high)
        {
            float left = Mathf.Min(0f, Mathf.Floor(low.x * 10f) / 10f), bottom = Mathf.Min(0f, Mathf.Floor(low.y * 10f) / 10f);
            float right = Mathf.Max(1f, Mathf.Ceil(high.x * 10f) / 10f), top = Mathf.Max(1f, Mathf.Ceil(high.y * 10f) / 10f);
            return new Rect(left, bottom, right - left, top - bottom);
        }

        // Call once, when everybody has been added.
        public void Finish(Transform parent, Material material)
        {
            if (copies.Count == 0) return;
            material = shared = Keep(new Material(material));
            Dictionary<Look, Rect> places = PaintAtlas(material);

            // People who stand together are drawn together, so those behind you can be skipped.
            Copy[] order = copies.OrderBy(copy => copy.start.x).ToArray();
            for (int i = 0; i < order.Length; i += PerMesh)
                Join(order.Skip(i).Take(PerMesh).ToArray(), places, parent, material);

            foreach (Copy copy in copies) // the graphics card has it all now
            {
                copy.vertices.Clear();
                copy.normals.Clear();
                copy.uvs.Clear();
                copy.joints.Clear();
                copy.triangles.Clear();
                copy.parts.Clear();
            }
        }

        Dictionary<Look, Rect> PaintAtlas(Material material)
        {
            var looks = copies.SelectMany(copy => copy.parts).Select(part => part.look).Distinct().ToList();
            bool many = copies.Count > 60; // then most of them are far away
            int faceHeight = copies.Count > 24 ? 128 : 256;
            if (many) atlasWidth = 4096;
            var atlas = Keep(new Texture2D(atlasWidth, AtlasHeight, TextureFormat.RGBA32, 4, false) { name = "Still crowd", anisoLevel = 2 });
            var places = new Dictionary<Look, Rect>();
            RenderTexture before = RenderTexture.active;
            int x = 0, y = 0, row = 0;

            foreach (Look look in looks.OrderByDescending(Height))
            {
                int height = Height(look), width = look.face ? height * 2 : height;
                if (height != row || x + width > atlasWidth)
                {
                    x = 0;
                    y += row;
                    row = height;
                }
                if (y + height > AtlasHeight)
                {
                    Debug.LogWarning("[Pit] The crowd wears more pictures than fit. Some clothes will look wrong.");
                    break;
                }
                if (look.picture == null)
                {
                    var paint = new Color32[width * height];
                    Color32 colour = new Color(look.colour.r, look.colour.g, look.colour.b, 1f);
                    for (int i = 0; i < paint.Length; i++) paint[i] = colour;
                    atlas.SetPixels32(x, y, width, height, paint);
                }
                else
                {
                    // The pictures can only be read by the graphics card, so it makes the small versions.
                    RenderTexture small = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    Graphics.Blit(look.picture, small, look.window.size, look.window.position);
                    RenderTexture.active = small;
                    atlas.ReadPixels(new Rect(0f, 0f, width, height), x, y, false);
                    RenderTexture.active = null;
                    RenderTexture.ReleaseTemporary(small);
                }
                float edge = look.picture == null ? width * 0.5f - 0.5f : 1.5f; // stay clear of the neighbours
                places[look] = new Rect((x + edge) / atlasWidth, (y + edge) / AtlasHeight, (width - 2f * edge) / atlasWidth, (height - 2f * edge) / AtlasHeight);
                x += width;
            }
            RenderTexture.active = before;
            atlas.Apply(true, true);
            material.mainTexture = atlas;
            return places;

            int Height(Look look) => look.picture == null ? 16 : look.face ? faceHeight : look.picture.width <= 128 ? (many ? 32 : 64) : look.picture.width < 1024 ? 128 : 256;
        }

        void Join(Copy[] group, Dictionary<Look, Rect> places, Transform parent, Material material)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var weights = new List<BoneWeight>();
            var bones = new List<Transform>();
            var poses = new List<Matrix4x4>();
            var holder = new GameObject("Still crowd").transform;
            holder.SetParent(parent, false);
            var renderer = holder.gameObject.AddComponent<SkinnedMeshRenderer>();
            var bounds = new Bounds(holder.InverseTransformPoint(group[0].start), Vector3.one);

            foreach (Copy copy in group)
            {
                int start = vertices.Count, first = bones.Count;
                vertices.AddRange(copy.vertices);
                normals.AddRange(copy.normals);
                foreach (int corner in copy.triangles) triangles.Add(start + corner);
                for (int p = 0; p < copy.parts.Count; p++)
                {
                    (int from, Look look) = copy.parts[p];
                    int end = p + 1 < copy.parts.Count ? copy.parts[p + 1].first : copy.uvs.Count;
                    places.TryGetValue(look, out Rect place);
                    for (int i = from; i < end; i++)
                    {
                        float across = look.picture == null ? 0.5f : Mathf.InverseLerp(look.window.xMin, look.window.xMax, copy.uvs[i].x);
                        float up = look.picture == null ? 0.5f : Mathf.InverseLerp(look.window.yMin, look.window.yMax, copy.uvs[i].y);
                        uvs.Add(new Vector2(place.x + place.width * across, place.y + place.height * up));
                    }
                }
                for (int i = 0; i < copy.vertices.Count; i++)
                {
                    int joint = copy.joints[i];
                    // The head nods. Long hair comes along at the top and stays on the back further down.
                    float share = joint == Head ? Mathf.Clamp01(1f + (copy.vertices[i].y - copy.neck.y) / 0.2f) : 1f;
                    weights.Add(new BoneWeight { boneIndex0 = first + joint, weight0 = share, boneIndex1 = first + Torso, weight1 = 1f - share });
                }
                copy.feet = new GameObject("Feet").transform;
                copy.feet.SetParent(holder, false);
                copy.drawnBy = renderer;
                copy.bones = new Transform[Bones];
                for (int joint = 0; joint < copy.bones.Length; joint++)
                {
                    bool held = joint >= Held, face = joint >= Mouths;
                    Transform bone = copy.bones[joint] = new GameObject("Joint").transform;
                    int on = face ? Head : held ? RightHand : joint;
                    bone.SetParent(held ? copy.bones[on] : copy.feet, false);
                    Vector3 place = copy.places[on];
                    Quaternion turn = copy.turns[on];
                    if (held) bone.localScale = joint == Mouths || joint == Lids ? Vector3.one : Vector3.zero;
                    else
                    {
                        bone.localPosition = place;
                        bone.localRotation = turn;
                    }
                    bones.Add(bone);
                    poses.Add(Matrix4x4.TRS(place, turn, Vector3.one).inverse);
                }
                bounds.Encapsulate(Room(holder, copy.start));
            }

            var mesh = Keep(new Mesh { name = "Still crowd", indexFormat = IndexFormat.UInt32 });
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = poses.ToArray();
            renderer.sharedMesh = mesh;
            renderer.sharedMaterial = material;
            renderer.bones = bones.ToArray();
            renderer.rootBone = holder;
            renderer.localBounds = bounds;
            renderer.quality = SkinQuality.Bone2;
        }

        static Bounds Room(Transform holder, Vector3 place) =>
            new Bounds(holder.InverseTransformPoint(place) + Vector3.up * 1.2f, new Vector3(1.6f, 2.8f, 1.6f));

        public void Show(int who, bool shown) => copies[who].feet.localScale = shown ? Vector3.one : Vector3.zero;

        // Takes over the pose of the real body. gesture: remember this one as the end of a gesture of the right arm.
        public void Pose(int who, Transform[] joints, Vector3 position, float yaw, bool gesture)
        {
            Copy copy = copies[who];
            Quaternion back = Quaternion.Euler(0f, -yaw, 0f);
            for (int i = 0; i < joints.Length; i++)
            {
                Vector3 place = back * (joints[i].position - position);
                Quaternion turn = back * joints[i].rotation;
                if (i >= RightArm && i <= RightHand)
                {
                    copy.armPlace[i - RightArm] = place;
                    copy.armTurn[i - RightArm] = turn;
                }
                if (gesture) continue;
                copy.posePlace[i] = place;
                copy.poseTurn[i] = turn;
                copy.bones[i].localPosition = place;
                copy.bones[i].localRotation = turn;
            }
        }

        public void Hold(int who, int thing, bool shown) => copies[who].bones[Held + thing].localScale = shown ? Vector3.one : Vector3.zero;

        // Far away and in the dark: used while you're on stage. dark: 0 to 1.
        public void Darken(float dark)
        {
            if (copies.Count == 0) return;
            float left = 1f - 0.75f * dark;
            shared.color = new Color(left, left, left, 1f);
            foreach (SkinnedMeshRenderer renderer in copies.Select(copy => copy.drawnBy).Distinct())
                renderer.shadowCastingMode = dark > 0.5f ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }

        public void Face(int who, CrowdLook look) => Face(who, System.Math.Max(0, System.Array.IndexOf(mouthLooks, look == CrowdLook.EyesClosed ? CrowdLook.Smile : look)),
            System.Math.Max(0, System.Array.IndexOf(eyeLids, CrowdFaces.Lids(look))));

        // Halfway through a word.
        public void OpenMouth(int who) => Face(who, mouthLooks.Length - 1, copies[who].eyes);

        void Face(int who, int mouth, int eyes)
        {
            Copy copy = copies[who];
            if (mouth != copy.mouth) Swap(Mouths, ref copy.mouth, mouth);
            if (eyes != copy.eyes) Swap(Lids, ref copy.eyes, eyes);

            void Swap(int first, ref int now, int next)
            {
                copy.bones[first + now].localScale = Vector3.zero;
                copy.bones[first + next].localScale = Vector3.one;
                now = next;
            }
        }

        // gesture: 0 to 1, how far the right arm is. stride: degrees, how far the left leg is forward. 0 = standing.
        public void Place(int who, Vector3 position, float yaw, CrowdMotion motion, float gesture = 0f, float stride = 0f)
        {
            Copy copy = copies[who];
            // Hips go one way, shoulders come back the other.
            copy.feet.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, 2.6f * motion.weight));
            Quaternion bend = Quaternion.Euler(motion.bend, 0f, motion.lean - 2.6f * motion.weight);
            Vector3 hips = copy.posePlace[Torso];
            for (int i = Torso; i < Legs; i++)
            {
                Vector3 place = copy.posePlace[i];
                Quaternion turn = copy.poseTurn[i];
                if (gesture > 0f && i >= RightArm)
                {
                    place = Vector3.Lerp(place, copy.armPlace[i - RightArm], gesture);
                    turn = Quaternion.Slerp(turn, copy.armTurn[i - RightArm], gesture);
                }
                if (i == Head) turn = Quaternion.Euler(motion.pitch, 0f, motion.roll) * turn;
                copy.bones[i].localPosition = hips + bend * (place - hips);
                copy.bones[i].localRotation = bend * turn;
            }
            if (stride != 0f || copy.strode)
                for (int i = Legs; i < Held; i++)
                {
                    // Stiff legs. From where you stand it's walking.
                    Quaternion swing = Quaternion.Euler(i < Legs + 3 ? -stride : stride, 0f, 0f);
                    copy.bones[i].localPosition = hips + swing * (copy.posePlace[i] - hips);
                    copy.bones[i].localRotation = swing * copy.poseTurn[i];
                }
            copy.strode = stride != 0f;

            if ((position - copy.last).sqrMagnitude < 0.0001f) return;
            copy.last = position;
            Bounds bounds = copy.drawnBy.localBounds;
            Vector3 here = copy.drawnBy.transform.InverseTransformPoint(position) + Vector3.up;
            if (bounds.Contains(here)) return;
            bounds.Encapsulate(Room(copy.drawnBy.transform, position)); // they've been pushed somewhere new
            copy.drawnBy.localBounds = bounds;
        }

        public void Clear()
        {
            foreach (Object thing in made) Object.Destroy(thing);
            made.Clear();
        }

        T Keep<T>(T thing) where T : Object
        {
            made.Add(thing);
            return thing;
        }

        // ---- simpler shapes

        // Unity's own balls and capsules have about 500 corners. From where you stand, 60 will do.
        Shape Simplify(Mesh mesh, Vector3 size)
        {
            bool tiny = Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) < 0.05f;
            var key = (mesh.name, tiny);
            if (simple.TryGetValue(key, out Shape shape)) return shape;
            int sides = tiny ? 4 : 9;
            switch (mesh.name)
            {
                case "Sphere":
                    return simple[key] = Turned(sides, Arc(-90f, 90f, tiny ? 2 : 6, 0f).ToArray());
                case "Capsule":
                    return simple[key] = Turned(sides, Arc(-90f, 0f, tiny ? 1 : 3, -0.5f).Concat(Arc(0f, 90f, tiny ? 1 : 3, 0.5f)).ToArray());
                case "Cylinder":
                    return simple[key] = Turned(sides, new[]
                    {
                        (new Vector2(0f, -1f), Vector2.down), (new Vector2(0.5f, -1f), Vector2.down), (new Vector2(0.5f, -1f), Vector2.right),
                        (new Vector2(0.5f, 1f), Vector2.right), (new Vector2(0.5f, 1f), Vector2.up), (new Vector2(0f, 1f), Vector2.up),
                    });
            }
            shape = new Shape { vertices = mesh.vertices, normals = mesh.normals, uvs = mesh.uv, triangles = mesh.triangles };
            if (shape.uvs.Length != shape.vertices.Length) shape.uvs = new Vector2[shape.vertices.Length];
            return Thinned(shape);
        }

        // Heads, shirts and short hair are bent grids (CharacterMeshes.GridTriangles), one or two to a mesh.
        // Every second row and column is enough. Anything else stays as it is.
        static Shape Thinned(Shape shape)
        {
            int[] old = shape.triangles;
            int count = shape.vertices.Length;
            if (old.Length < 6) return shape;
            int ring = Mathf.Abs(old[1] - old[0]) > 1 ? Mathf.Abs(old[1] - old[0]) : Mathf.Abs(old[2] - old[0]);
            for (int sheets = 1; sheets <= 2; sheets++)
            {
                int rows = count / (ring * sheets);
                if (ring < 9 || rows < 9 || rows * ring * sheets != count || (ring - 1) * (rows - 1) * 6 * sheets != old.Length) continue;

                int[] keepColumns = EverySecond(ring), keepRows = EverySecond(rows);
                int[] grid = CharacterMeshes.GridTriangles(keepColumns.Length - 1, keepRows.Length - 1);
                int each = keepColumns.Length * keepRows.Length;
                var thin = new Shape
                {
                    vertices = new Vector3[each * sheets], normals = new Vector3[each * sheets], uvs = new Vector2[each * sheets],
                    triangles = new int[grid.Length * sheets],
                };
                for (int s = 0; s < sheets; s++)
                {
                    int n = s * each;
                    foreach (int r in keepRows)
                    foreach (int c in keepColumns)
                    {
                        int from = s * rows * ring + r * ring + c;
                        thin.vertices[n] = shape.vertices[from];
                        thin.normals[n] = shape.normals[from];
                        thin.uvs[n++] = shape.uvs[from];
                    }
                    int first = s * old.Length / sheets;
                    bool insideOut = old[first + 1] - old[first] != ring; // the lining of an open jacket
                    for (int t = 0; t < grid.Length; t += 3)
                    {
                        int to = s * grid.Length + t;
                        thin.triangles[to] = s * each + grid[t];
                        thin.triangles[to + 1] = s * each + grid[t + (insideOut ? 2 : 1)];
                        thin.triangles[to + 2] = s * each + grid[t + (insideOut ? 1 : 2)];
                    }
                }
                return thin;
            }
            return shape;
        }

        static int[] EverySecond(int count) => Enumerable.Range(0, count).Where(i => i % 2 == 0 || i == count - 1).ToArray();

        // Points on half a circle, from the bottom up: how far out and how high, and which way it faces.
        static IEnumerable<(Vector2 point, Vector2 normal)> Arc(float from, float to, int steps, float lift)
        {
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.Lerp(from, to, (float)i / steps) * Mathf.Deg2Rad;
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                yield return (way * 0.5f + new Vector2(0f, lift), way);
            }
        }

        // Spins an outline around the Y axis.
        static Shape Turned(int sides, (Vector2 point, Vector2 normal)[] outline)
        {
            int ring = sides + 1, count = outline.Length * ring;
            var shape = new Shape
            {
                vertices = new Vector3[count], normals = new Vector3[count], uvs = new Vector2[count],
                triangles = CharacterMeshes.GridTriangles(sides, outline.Length - 1),
            };
            float low = outline[0].point.y, high = outline[outline.Length - 1].point.y;
            for (int i = 0; i < count; i++)
            {
                (Vector2 point, Vector2 normal) = outline[i / ring];
                float around = i % ring * 2f * Mathf.PI / sides;
                Vector3 way = new Vector3(Mathf.Cos(around), 0f, Mathf.Sin(around));
                shape.vertices[i] = way * point.x + Vector3.up * point.y;
                shape.normals[i] = way * normal.x + Vector3.up * normal.y;
                shape.uvs[i] = new Vector2(i % ring / (float)sides, Mathf.InverseLerp(low, high, point.y));
            }
            return shape;
        }
    }
}
