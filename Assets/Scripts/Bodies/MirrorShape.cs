using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Shredmancer.Bodies
{
    // The shape that calls somebody into the mirror. It counts wherever on the glass you draw it, but with nothing else
    // next to it. It's kept in StreamingAssets/MirrorShape.json. To change it: draw a new one on the glass, step back,
    // and use "my drawing is the shape" in the notepad, on the page "The mirror".
    public static class MirrorShape
    {
        const float Wanders = 0.35f; // boxes

        static string FilePath => Path.Combine(Application.streamingAssetsPath, "MirrorShape.json");

        public static GlassMarks Load()
        {
            try
            {
                return JsonUtility.FromJson<GlassMarks>(File.ReadAllText(FilePath)) ?? new GlassMarks();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                Debug.LogWarning($"[Body] Couldn't read {FilePath}: {e.Message}");
                return new GlassMarks();
            }
        }

        public static void Save(GlassMarks marks) => File.WriteAllText(FilePath, JsonUtility.ToJson(marks, true));

        // The circles have to be right. For the lines it doesn't matter whether you drew them in one go or in pieces.
        public static bool Fits(GlassMarks drawn, GlassMarks shape)
        {
            if (shape.circles.Count + shape.lines.Count == 0) return false;
            (HashSet<Vector2> circles, List<Vector2> lines) mine = Traced(drawn), right = Traced(shape);
            return mine.circles.SetEquals(right.circles) && AllNear(mine.lines, right.lines) && AllNear(right.lines, mine.lines);
        }

        static bool AllNear(List<Vector2> some, List<Vector2> others)
            => some.All(point => others.Any(other => (other - point).sqrMagnitude <= Wanders * Wanders));

        // Counted in boxes from the corner of the drawing, so it doesn't matter where it is. A line is a row of points.
        static (HashSet<Vector2>, List<Vector2>) Traced(GlassMarks marks)
        {
            List<int> boxes = marks.circles.Concat(marks.lines.SelectMany(line => new[] { line / 1000, line % 1000 })).ToList();
            if (boxes.Count == 0) return (new HashSet<Vector2>(), new List<Vector2>());
            var corner = new Vector2(boxes.Min(box => box % GlassDrawing.Across), boxes.Min(box => box / GlassDrawing.Across));
            var points = new List<Vector2>();
            foreach (int line in marks.lines)
            {
                Vector2 from = At(line / 1000), to = At(line % 1000);
                int steps = Mathf.CeilToInt((to - from).magnitude * 4f);
                for (int i = 0; i <= steps; i++) points.Add(Vector2.Lerp(from, to, i / (float)steps));
            }
            return (new HashSet<Vector2>(marks.circles.Select(At)), points);

            Vector2 At(int box) => new Vector2(box % GlassDrawing.Across, box / GlassDrawing.Across) - corner;
        }
    }
}
