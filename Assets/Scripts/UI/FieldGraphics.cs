using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace WastelandDefense.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class FieldCoverShade : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            AddBand(mesh, rect, .70f, 1, 0, .70f);
            AddBand(mesh, rect, 0, .31f, .83f, 0);
        }

        private static void AddBand(VertexHelper mesh, Rect rect, float low, float high, float bottom, float top)
        {
            int i = mesh.currentVertCount;
            float y1 = Mathf.Lerp(rect.yMin, rect.yMax, low);
            float y2 = Mathf.Lerp(rect.yMin, rect.yMax, high);
            mesh.AddVert(new Vector2(rect.xMin, y1), new Color(.055f, .047f, .033f, bottom), Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax, y1), new Color(.055f, .047f, .033f, bottom), Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax, y2), new Color(.055f, .047f, .033f, top), Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin, y2), new Color(.055f, .047f, .033f, top), Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class FieldMarks : MaskableGraphic
    {
        private MissionBoard board;
        private int selected = -1, closedLane;
        private float radius;

        public void SetSelection(MissionBoard board, int selected, float radius, int closedLane)
        {
            this.board = board;
            this.selected = selected;
            this.radius = radius;
            this.closedLane = closedLane;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (board == null || selected < 0)
                return;
            var rect = GetPixelAdjustedRect();
            var center = FieldLines.OnRect(rect, board.Pads[selected]);
            float scale = rect.width / 600;
            for (int i = 0; i < 40; i++)
            {
                float a = i * Mathf.PI * 2 / 40;
                float b = (i + 1) * Mathf.PI * 2 / 40;
                var first = center + new Vector2(Mathf.Cos(a) * 57, Mathf.Sin(a) * 31) * scale;
                var second = center + new Vector2(Mathf.Cos(b) * 57, Mathf.Sin(b) * 31) * scale;
                FieldLines.Line(mesh, first, second, 7 * scale, new Color(.19f, .30f, .055f, .7f));
                FieldLines.Line(mesh, first, second, 2.6f * scale, FieldUi.Acid);
            }
            if (radius <= 0)
                return;
            var coverage = board.Map.foundations[selected].coverage;
            for (int lane = 0; lane < coverage.Length; lane++)
            {
                if (coverage[lane] < 0 || lane == closedLane) continue;
                float from = Mathf.Max(0, coverage[lane] - radius);
                float to = Mathf.Min(board.Map.lanes[lane].length, coverage[lane] + radius);
                int count = Mathf.Max(2, Mathf.CeilToInt((to - from) * 7));
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)count;
                    var a = FieldLines.OnRect(rect, board.OnLane(lane, Mathf.Lerp(from, to, t)));
                    var b = FieldLines.OnRect(rect, board.OnLane(lane, Mathf.Lerp(from, to, t + .57f / count)));
                    FieldLines.Line(mesh, a, b, 8 * scale, new Color(.12f, .20f, .04f, .7f));
                    FieldLines.Line(mesh, a, b, 3.4f * scale, FieldUi.Acid);
                }
            }
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class FieldStreak : MaskableGraphic
    {
        private Vector2 start, end;
        private bool arc, breach;

        public void Set(Vector2 start, Vector2 end, Color tint, bool arc, bool breach)
        {
            this.start = start;
            this.end = end;
            this.arc = arc;
            this.breach = breach;
            color = tint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            var a = FieldLines.OnRect(rect, start);
            var b = FieldLines.OnRect(rect, end);
            float scale = Mathf.Max(.45f, rect.width / 600);
            var glow = color;
            glow.a = .36f;
            if (arc)
            {
                var side = Vector2.Perpendicular((b - a).normalized) * (6 * scale);
                var current = a;
                for (int i = 1; i <= 6; i++)
                {
                    var next = Vector2.Lerp(a, b, i / 6f);
                    if (i < 6)
                        next += side * (i % 2 == 0 ? 1 : -1);
                    FieldLines.Line(mesh, current, next, 9 * scale, glow);
                    FieldLines.Line(mesh, current, next, 2.3f * scale, new Color(.87f, 1f, .98f));
                    if (i % 2 == 0 && i < 6)
                        FieldLines.Line(mesh, next, next + side * 2 + (b - a) * .07f, 1.5f * scale, color);
                    current = next;
                }
            }
            else if (!breach)
            {
                FieldLines.Line(mesh, a, b, 6 * scale, glow);
                FieldLines.Line(mesh, a, Vector2.Lerp(a, b, .20f), 3.4f * scale, FieldUi.Paper);
                FieldLines.Line(mesh, Vector2.Lerp(a, b, .24f), b, 1.9f * scale, color);
            }

            int spokes = breach ? 12 : 5;
            for (int i = 0; i < spokes; i++)
            {
                float angle = i * Mathf.PI * 2 / spokes;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float length = (breach ? 46 : 13) * scale;
                FieldLines.Line(mesh, b + direction * length * .24f, b + direction * length, 2.5f * scale, color);
            }
        }
    }

    internal static class FieldLines
    {
        public static Vector2 OnRect(Rect rect, Vector2 uv) =>
            new Vector2(rect.xMin + uv.x * rect.width, rect.yMin + uv.y * rect.height);

        public static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color color)
        {
            if ((b - a).sqrMagnitude < .0001f)
                return;
            var normal = Vector2.Perpendicular((b - a).normalized) * width * .5f;
            int i = mesh.currentVertCount;
            mesh.AddVert(a - normal, color, Vector2.zero);
            mesh.AddVert(a + normal, color, Vector2.zero);
            mesh.AddVert(b + normal, color, Vector2.zero);
            mesh.AddVert(b - normal, color, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }
    }

    // Deform the feet and lower silhouette of the painted cutout, keeping its torso and props rigid.
    internal sealed class FieldCutout : Image
    {
        private const int Columns = 4, Rows = 5;
        private float stride;

        public void SetStride(float value)
        {
            if (Mathf.Abs(value - stride) < .035f)
                return;
            stride = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if (sprite == null || Mathf.Abs(stride) < .001f)
            {
                base.OnPopulateMesh(mesh);
                return;
            }
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            var uv = DataUtility.GetOuterUV(sprite);
            for (int y = 0; y <= Rows; y++)
            for (int x = 0; x <= Columns; x++)
            {
                float u = x / (float)Columns;
                float v = y / (float)Rows;
                var point = FieldLines.OnRect(rect, new Vector2(u, v));
                float lower = Mathf.Clamp01(1 - v * 2.4f);
                point.y += rect.height * .085f * lower * stride * (u - .5f) * 2;
                point.x += rect.height * .034f * lower * stride;
                mesh.AddVert(point, color, new Vector2(Mathf.Lerp(uv.x, uv.z, u), Mathf.Lerp(uv.y, uv.w, v)));
                if (x > 0 && y > 0)
                {
                    int i = y * (Columns + 1) + x;
                    mesh.AddTriangle(i - Columns - 2, i - 1, i);
                    mesh.AddTriangle(i - Columns - 2, i, i - Columns - 1);
                }
            }
        }
    }
}

