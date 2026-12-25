using System.Collections.Generic;
using UnityEngine;

namespace Shredmancer.Characters
{
    // Somebody's hair on their head: the short hair close to the skin and the long strands. After you've
    // changed the style, call Refresh, or Regrow when the lines, the type or the thickness changed.
    public class Hairdo : MonoBehaviour
    {
        public HairStyle style;

        WindmillBody body;
        Transform head;
        Material colours;
        float headSize;
        bool crowd;
        Mesh scalp, beard;
        MeshRenderer scalpRenderer, beardRenderer;
        HairStrands strands;

        public Transform Head => head;
        public HairStrands Strands => strands;
        public float HeadSize => headSize;

        internal void Build(WindmillBody owner, Transform onHead, HairStyle newStyle, Material hairColours, bool forCrowd)
        {
            body = owner;
            head = onHead;
            style = newStyle;
            colours = hairColours;
            crowd = forCrowd;
            headSize = head.localScale.x * body.transform.localScale.x;
            scalpRenderer = Cap("Scalp hair", true, ref scalp);
            beardRenderer = Cap("Beard", false, ref beard);
            GrowStrands();
        }

        void OnDestroy()
        {
            if (scalp != null) Destroy(scalp);
            if (beard != null) Destroy(beard);
        }

        // A crowd doesn't carry empty meshes around, but in the creator hair can still grow there.
        MeshRenderer Cap(string part, bool onScalp, ref Mesh mesh)
        {
            mesh = new Mesh { name = part };
            bool any = HairCap.Shape(mesh, style, onScalp, headSize);
            if (crowd && !any)
            {
                Destroy(mesh);
                mesh = null;
                return null;
            }
            Transform cap = MetalheadBuilder.MeshPart(mesh, part, head, colours, Vector3.zero, Vector3.one);
            var drawn = cap.GetComponent<MeshRenderer>();
            drawn.enabled = any;
            return drawn;
        }

        void GrowStrands()
        {
            if (strands == null)
            {
                var hairObject = new GameObject("Hair", typeof(MeshFilter), typeof(MeshRenderer));
                hairObject.transform.SetParent(body.transform, false);
                hairObject.GetComponent<MeshRenderer>().sharedMaterial = colours;
                strands = hairObject.AddComponent<HairStrands>();
                strands.head = head;
                strands.hips = body.hips;
                strands.torso = body.hips.Find("Torso");
                strands.shoulderWidth = body.shoulderWidth;
                strands.bodyDepth = Mathf.Max(body.chestDepth, body.bellyDepth * 0.5f);
            }
            if (strands.Grow(style, headSize, crowd) || !crowd) return;
            DestroyImmediate(strands.gameObject);
            strands = null;
        }

        // From now on it listens to another copy of the same style.
        public void Follow(HairStyle same)
        {
            style = same;
            if (strands != null) strands.Follow(same);
        }

        // The lengths or the gel changed. The hair stays where it is.
        public void Refresh()
        {
            Shape();
            if (strands != null) strands.Refit();
        }

        // The lines, the type or the thickness changed, so other hair grows now.
        public void Regrow()
        {
            Shape();
            GrowStrands();
        }

        void Shape()
        {
            if (scalpRenderer != null) scalpRenderer.enabled = HairCap.Shape(scalp, style, true, headSize);
            if (beardRenderer != null) beardRenderer.enabled = HairCap.Shape(beard, style, false, headSize);
        }

        // Where the hair from one place in HairRoots is right now, from the root to the tip. Short hair, and
        // an afro, stick straight out of the head. False where nothing grows. "loose" = it's a lock that hangs and swings.
        public bool Path(int root, List<Vector3> path, out bool loose)
        {
            loose = strands != null && strands.Path(root, path);
            if (loose) return true;
            path.Clear();
            if (style.Edge(root) < 0.35f || style.lengths[root] <= 0f) return false;
            Vector3 skin = head.TransformPoint(HairRoots.Directions[root] * 0.5f);
            path.Add(skin);
            path.Add(skin + head.rotation * HairRoots.Directions[root] * CapHeight(root, style.lengths[root]));
            return true;
        }

        public float CapHeight(int root, float metres) =>
            HairCap.Height(style, HairRoots.OnScalp(root), metres * style.Type.reach, style.Hold(style.gel[root]));
    }
}
