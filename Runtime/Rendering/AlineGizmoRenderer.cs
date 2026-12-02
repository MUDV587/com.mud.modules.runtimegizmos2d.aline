using System.Collections.Generic;
using Drawing;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace MUD.Modules.RuntimeGizmos2D
{
    /// <summary>
    /// Thin ALINE-backed renderer for RuntimeGizmos2D. Draws in XY plane.
    /// Reuses ALINE primitives where available; only composes minimal geometry when ALINE lacks a 2D primitive.
    /// </summary>
    public sealed class AlineGizmoRenderer : IGizmoRenderer
    {
        readonly List<float2> _vertexBuffer = new List<float2>(256);
        readonly List<Vector3> _vector3Buffer = new List<Vector3>(256);
        readonly List<int> _triIndices = new List<int>(512);
        readonly List<int> _drawOrder = new List<int>(256);
        readonly RecordOrderComparer _orderComparer = new RecordOrderComparer();

        public int LastDrawnCount { get; private set; }
        /// <summary>Number of records culled by view-bounds test in the last Draw call.</summary>
        public int LastCulledCount { get; private set; }
        public int LastTotalCount { get; private set; }

        public void Draw(GizmoStore store, in GizmoRenderContext context)
        {
            LastTotalCount = store != null ? store.Count : 0;
            LastDrawnCount = 0;
            LastCulledCount = 0;
            if (store == null || store.Count == 0) return;

            var records = store.Records;
            _drawOrder.Clear();
            for (int i = 0; i < records.Count; i++)
            {
                var rec = records[i];
                if ((rec.Flags & GizmoFlags.Visible) == 0) continue;
                if (!context.LayerVisible(rec.LayerId)) continue;
                if (context.UseViewCulling && !IntersectsView(rec, in context)) { LastCulledCount++; continue; }
                _drawOrder.Add(i);
            }

            _orderComparer.Records = records;
            _drawOrder.Sort(_orderComparer);

            for (int i = 0; i < _drawOrder.Count; i++)
                DrawRecord(store, records[_drawOrder[i]], in context);
            LastDrawnCount = _drawOrder.Count;
        }

        void DrawRecord(GizmoStore store, in GizmoRecord rec, in GizmoRenderContext context)
        {
            var style = rec.Style;
            bool fill = style.RenderMode == GizmoRenderMode.Fill || style.RenderMode == GizmoRenderMode.FillAndStroke;
            bool stroke = style.RenderMode == GizmoRenderMode.Stroke || style.RenderMode == GizmoRenderMode.FillAndStroke;
            Color fillColor = (Color)style.FillColor;
            Color strokeColor = (Color)style.StrokeColor;
            float strokeWidth = ResolveStrokeWidth(style, context);
            bool pushedWidth = false;

            if (stroke && strokeWidth > 0f)
            {
                Drawing.Draw.ingame.xy.PushLineWidth(strokeWidth, automaticJoins: !style.DisableAutomaticJoins);
                pushedWidth = true;
            }

            switch (rec.Type)
            {
                case GizmoShapeType.Circle:
                    if (store.TryGetCircle(rec.Id, out var circle))
                    {
                        float r = math.max(0f, circle.Radius);
                        if (fill) Drawing.Draw.ingame.xy.SolidCircle(circle.Center, r, fillColor);
                        if (stroke) DrawCircleStroke(circle.Center, r, style, strokeColor, in context);
                    }
                    break;
                case GizmoShapeType.Ellipse:
                    if (store.TryGetEllipse(rec.Id, out var ellipse))
                        DrawEllipse(in ellipse, fill, stroke, style, fillColor, strokeColor, in context);
                    break;
                case GizmoShapeType.Rectangle:
                    if (store.TryGetRectangle(rec.Id, out var rect))
                        DrawRectangle(in rect, fill, stroke, style, fillColor, strokeColor, in context);
                    break;
                case GizmoShapeType.Triangle:
                    if (store.TryGetTriangle(rec.Id, out var tri))
                    {
                        if (fill) Drawing.Draw.ingame.xy.SolidTriangle(tri.A, tri.B, tri.C, fillColor);
                        if (stroke) StrokePolyline(tri.A, tri.B, tri.C, true, style, strokeColor, in context);
                    }
                    break;
                case GizmoShapeType.Sector:
                    if (store.TryGetSector(rec.Id, out var sector))
                        DrawSector(in sector, fill, stroke, style, fillColor, strokeColor, in context);
                    break;
                case GizmoShapeType.Line:
                    if (store.TryGetLine(rec.Id, out var line))
                        DrawLine(line.Start, line.End, style, stroke ? strokeColor : fillColor, stroke || fill, in context);
                    break;
                case GizmoShapeType.Polygon:
                    if (store.TryGetPolygon(rec.Id, out _, out var pRange))
                    {
                        store.CopyPathVertices(pRange, _vertexBuffer);
                        DrawPolygon(_vertexBuffer, fill, stroke, style, fillColor, strokeColor, in context);
                    }
                    break;
                case GizmoShapeType.Polyline:
                    if (store.TryGetPolyline(rec.Id, out var polyline, out var plRange))
                    {
                        store.CopyPathVertices(plRange, _vertexBuffer);
                        DrawPolyline(_vertexBuffer, polyline.Closed, stroke || fill, style, stroke ? strokeColor : fillColor, in context);
                    }
                    break;
                case GizmoShapeType.Arc:
                    if (store.TryGetArc(rec.Id, out var arc))
                        DrawArc(in arc, style, stroke ? strokeColor : fillColor, in context);
                    break;
                case GizmoShapeType.Capsule:
                    if (store.TryGetCapsule(rec.Id, out var capsule))
                        DrawCapsule(in capsule, fill, stroke, style, fillColor, strokeColor, in context);
                    break;
                case GizmoShapeType.Bezier:
                    if (store.TryGetBezier(rec.Id, out var bezier))
                        DrawBezier(in bezier, style, stroke ? strokeColor : fillColor, in context);
                    break;
                case GizmoShapeType.Arrow:
                    if (store.TryGetArrow(rec.Id, out var arrow))
                        DrawArrow(in arrow, style, stroke ? strokeColor : fillColor, in context);
                    break;
                case GizmoShapeType.RoundedRectangle:
                    if (store.TryGetRoundedRectangle(rec.Id, out var rr))
                        DrawRoundedRectangle(in rr, fill, stroke, style, fillColor, strokeColor, in context);
                    break;
                case GizmoShapeType.Text:
                    if (store.TryGetText(rec.Id, out var text))
                        DrawText(in text, style);
                    break;
            }

            if (pushedWidth)
                Drawing.Draw.ingame.xy.PopLineWidth();
        }

        static bool IntersectsView(in GizmoRecord rec, in GizmoRenderContext ctx)
        {
            var bounds = rec.Bounds;
            if (rec.Style.StrokeSpace == GizmoStrokeSpace.Screen && rec.Style.RenderMode != GizmoRenderMode.Fill)
            {
                // Stored bounds used a conservative fallback when ppwu was unknown at creation time.
                // Re-evaluate with current ppwu for accurate culling.
                float storedExpand = GizmoBoundsUtility.StrokeExpand(rec.Style);
                float preciseExpand = GizmoBoundsUtility.StrokeExpand(rec.Style, ctx.PixelsPerWorldUnit);
                float delta = preciseExpand - storedExpand;
                if (delta > 0f) bounds = bounds.Expanded(delta);
            }
            return bounds.Intersects(ctx.ViewBounds);
        }

        static float ResolveStrokeWidth(in GizmoStyle style, in GizmoRenderContext ctx)
        {
            float w = math.max(0f, style.StrokeWidth);
            if (w <= 0f) return 0f;
            if (style.StrokeSpace == GizmoStrokeSpace.World && ctx.PixelsPerWorldUnit > 0f)
                return w * ctx.PixelsPerWorldUnit;
            return w;
        }

        static float ResolveDashValue(float value, in GizmoStyle style, in GizmoRenderContext ctx)
        {
            if (value <= 0f) return value;
            if (style.StrokeSpace == GizmoStrokeSpace.World && ctx.PixelsPerWorldUnit > 0f)
                return value * ctx.PixelsPerWorldUnit;
            return value;
        }

        void DrawCircleStroke(float2 center, float radius, in GizmoStyle style, Color color, in GizmoRenderContext context)
        {
            if (style.HasDash)
            {
                BuildCirclePoints(center, radius, _vertexBuffer);
                StrokePolyline(_vertexBuffer, true, style, color, in context);
            }
            else
            {
                PushColor(color);
                Drawing.Draw.ingame.xy.Circle(center, radius);
                PopColor();
            }
        }

        void DrawEllipse(in Ellipse ellipse, bool fill, bool stroke, in GizmoStyle style, Color fillColor, Color strokeColor, in GizmoRenderContext context)
        {
            float2 radii = math.max(0f, ellipse.Radii);
            int segments = EllipseSegments(radii);
            float c = math.cos(ellipse.Rotation);
            float s = math.sin(ellipse.Rotation);

            _vertexBuffer.Clear();
            for (int i = 0; i < segments; i++)
            {
                float t = (i / (float)segments) * math.PI * 2f;
                float2 local = new float2(math.cos(t) * radii.x, math.sin(t) * radii.y);
                _vertexBuffer.Add(ellipse.Center + new float2(c * local.x - s * local.y, s * local.x + c * local.y));
            }

            if (fill) FillPolygon(_vertexBuffer, fillColor);
            if (stroke) StrokePolyline(_vertexBuffer, true, style, strokeColor, in context);
        }

        void DrawRectangle(in Rectangle rect, bool fill, bool stroke, in GizmoStyle style, Color fillColor, Color strokeColor, in GizmoRenderContext context)
        {
            var r = rect;
            float2 half = math.max(0f, r.Size) * 0.5f;
            float c = math.cos(r.Rotation);
            float s = math.sin(r.Rotation);
            float2 Local(float2 local) => r.Center + new float2(c * local.x - s * local.y, s * local.x + c * local.y);
            float2 p0 = Local(new float2(-half.x, -half.y));
            float2 p1 = Local(new float2(half.x, -half.y));
            float2 p2 = Local(new float2(half.x, half.y));
            float2 p3 = Local(new float2(-half.x, half.y));

            if (fill)
            {
                Drawing.Draw.ingame.xy.SolidTriangle(p0, p1, p2, fillColor);
                Drawing.Draw.ingame.xy.SolidTriangle(p0, p2, p3, fillColor);
            }
            if (stroke)
                StrokePolyline(p0, p1, p2, p3, true, style, strokeColor, in context);
        }

        void DrawSector(in Sector sector, bool fill, bool stroke, in GizmoStyle style, Color fillColor, Color strokeColor, in GizmoRenderContext context)
        {
            float radius = math.max(0f, sector.Radius);
            float sweep = sector.SweepAngle;
            int segments = math.max(8, (int)math.ceil(math.abs(sweep) / (math.PI / 24f)));

            _vertexBuffer.Clear();
            _vertexBuffer.Add(sector.Center);
            for (int i = 0; i <= segments; i++)
            {
                float t = sector.StartAngle + sweep * (i / (float)segments);
                _vertexBuffer.Add(sector.Center + new float2(math.cos(t), math.sin(t)) * radius);
            }

            if (fill)
            {
                for (int i = 1; i < _vertexBuffer.Count - 1; i++)
                    Drawing.Draw.ingame.xy.SolidTriangle(_vertexBuffer[0], _vertexBuffer[i], _vertexBuffer[i + 1], fillColor);
            }

            if (stroke)
                StrokePolyline(_vertexBuffer, true, style, strokeColor, in context);
        }

        void DrawPolygon(List<float2> vertices, bool fill, bool stroke, in GizmoStyle style, Color fillColor, Color strokeColor, in GizmoRenderContext context)
        {
            if (vertices.Count < 2) return;
            if (fill && vertices.Count >= 3) FillPolygon(vertices, fillColor);
            if (stroke) StrokePolyline(vertices, true, style, strokeColor, in context);
        }

        void DrawPolyline(List<float2> vertices, bool closed, bool stroke, in GizmoStyle style, Color color, in GizmoRenderContext context)
        {
            if (!stroke) return;
            StrokePolyline(vertices, closed, style, color, in context);
        }

        void FillPolygon(List<float2> vertices, Color fillColor)
        {
            int count = vertices.Count;
            if (count < 3) return;
            PolygonTriangulator.Triangulate(vertices, 0, count, _triIndices);
            for (int i = 0; i + 2 < _triIndices.Count; i += 3)
            {
                int a = _triIndices[i];
                int b = _triIndices[i + 1];
                int c = _triIndices[i + 2];
                if ((uint)a < (uint)count && (uint)b < (uint)count && (uint)c < (uint)count)
                    Drawing.Draw.ingame.xy.SolidTriangle(vertices[a], vertices[b], vertices[c], fillColor);
            }
        }

        void DrawArc(in Arc arc, in GizmoStyle style, Color color, in GizmoRenderContext context)
        {
            if (style.HasDash)
            {
                BuildArcPoints(arc.Center, arc.Radius, arc.StartAngle, arc.SweepAngle, _vertexBuffer);
                StrokePolyline(_vertexBuffer, false, style, color, in context);
                return;
            }
            PushColor(color);
            Drawing.Draw.ingame.xy.Circle(arc.Center, math.max(0f, arc.Radius), arc.StartAngle, arc.StartAngle + arc.SweepAngle);
            PopColor();
        }

        void DrawCapsule(in Capsule capsule, bool fill, bool stroke, in GizmoStyle style, Color fillColor, Color strokeColor, in GizmoRenderContext context)
        {
            BuildCapsulePoints(capsule, _vertexBuffer);
            if (fill) FillPolygon(_vertexBuffer, fillColor);
            if (stroke)
            {
                if (style.HasDash)
                {
                    StrokePolyline(_vertexBuffer, true, style, strokeColor, in context);
                }
                else
                {
                    var cap = capsule;
                    float2 size = math.max(0f, cap.Size);
                    float radius = math.min(size.x, size.y) * 0.5f;
                    float2 inner = math.max(0f, size - new float2(radius * 2f));
                    float2 halfInner = inner * 0.5f;
                    float rot = cap.Rotation;
                    float rc = math.cos(rot), rs = math.sin(rot);
                    float2 AxisX() => new float2(rc, rs);
                    float2 AxisY() => new float2(-rs, rc);
                    float2 ax = AxisX();
                    float2 ay = AxisY();
                    float2 a = cap.Center - ax * halfInner.x;
                    float2 b = cap.Center + ax * halfInner.x;
                    // WirePill takes endpoints along main axis; if degenerate, draw circle.
                    PushColor(strokeColor);
                    if (math.lengthsq(b - a) < 0.000001f)
                        Drawing.Draw.ingame.xy.Circle(cap.Center, radius);
                    else
                        Drawing.Draw.ingame.xy.WirePill(a, b, radius);
                    PopColor();
                }
            }
        }

        void DrawBezier(in Bezier bezier, in GizmoStyle style, Color color, in GizmoRenderContext context)
        {
            if (style.HasDash)
            {
                _vertexBuffer.Clear();
                const int steps = 32;
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    float u = 1f - t;
                    float2 p = u * u * u * bezier.P0 + 3f * u * u * t * bezier.P1 + 3f * u * t * t * bezier.P2 + t * t * t * bezier.P3;
                    _vertexBuffer.Add(p);
                }
                StrokePolyline(_vertexBuffer, false, style, color, in context);
                return;
            }

            PushColor(color);
            Drawing.Draw.ingame.Bezier(new float3(bezier.P0, 0f), new float3(bezier.P1, 0f), new float3(bezier.P2, 0f), new float3(bezier.P3, 0f));
            PopColor();
        }

        void DrawArrow(in Arrow arrow, in GizmoStyle style, Color color, in GizmoRenderContext context)
        {
            float2 dir = arrow.End - arrow.Start;
            float len = math.length(dir);
            if (len < 0.0001f) return;

            float2 n = dir / len;
            float headLen = arrow.HeadLength > 0f ? arrow.HeadLength : math.min(len * 0.25f, 0.35f);
            headLen = math.clamp(headLen, 0.0001f, len * 0.95f);
            float headWid = arrow.HeadWidth > 0f ? arrow.HeadWidth : headLen * 0.6f;
            float2 basePt = arrow.End - n * headLen;
            float2 perp = new float2(-n.y, n.x) * (headWid * 0.5f);

            DrawLine(arrow.Start, basePt, style, color, true, in context);
            PushColor(color);
            Drawing.Draw.ingame.xy.SolidTriangle(arrow.End, basePt + perp, basePt - perp);
            // Draw head edges with the line shader to avoid color/AA mismatch vs shaft.
            float2 left = basePt + perp;
            float2 right = basePt - perp;
            Drawing.Draw.ingame.xy.Line(left, arrow.End);
            Drawing.Draw.ingame.xy.Line(arrow.End, right);
            PopColor();
        }

        void DrawRoundedRectangle(in RoundedRectangle rr, bool fill, bool stroke, in GizmoStyle style, Color fillColor, Color strokeColor, in GizmoRenderContext context)
        {
            BuildRoundedRectanglePoints(rr, _vertexBuffer);
            if (fill) FillPolygon(_vertexBuffer, fillColor);
            if (stroke) StrokePolyline(_vertexBuffer, true, style, strokeColor, in context);
        }

        static void DrawText(in TextLabel text, in GizmoStyle style)
        {
            string s = text.Text ?? string.Empty;
            if (s.Length == 0) return;
            Color color = style.RenderMode == GizmoRenderMode.Fill ? (Color)style.FillColor : (Color)style.StrokeColor;
            float size = text.Size > 0f ? text.Size : math.max(8f, style.StrokeWidth * 6f);
            Drawing.Draw.ingame.Label2D(new float3(text.Position.x, text.Position.y, 0f), s, size, color);
        }

        void DrawLine(float2 a, float2 b, in GizmoStyle style, Color color, bool stroke, in GizmoRenderContext context)
        {
            if (!stroke) return;
            if (style.HasDash)
            {
                float dash = math.max(0.01f, ResolveDashValue(style.DashLength, style, in context));
                float gap = math.max(0.01f, ResolveDashValue(style.DashGap, style, in context));
                PushColor(color);
                Drawing.Draw.ingame.xy.DashedLine(a, b, dash, gap);
                PopColor();
                return;
            }
            PushColor(color);
            Drawing.Draw.ingame.xy.Line(a, b);
            PopColor();
        }

        void StrokePolyline(IReadOnlyList<float2> vertices, bool closed, in GizmoStyle style, Color color, in GizmoRenderContext context)
        {
            int count = vertices.Count;
            if (count < 2) return;

            if (style.HasDash)
            {
                float dash = math.max(0.01f, ResolveDashValue(style.DashLength, style, in context));
                float gap = math.max(0.01f, ResolveDashValue(style.DashGap, style, in context));
                _vector3Buffer.Clear();
                for (int i = 0; i < count; i++)
                    _vector3Buffer.Add(new Vector3(vertices[i].x, vertices[i].y, 0f));
                if (closed && count > 2)
                    _vector3Buffer.Add(_vector3Buffer[0]);
                PushColor(color);
                Drawing.Draw.ingame.DashedPolyline(_vector3Buffer, dash, gap);
                if (closed && count > 2)
                {
                    float strokePx = ResolveStrokeWidth(style, context);
                    float ppwu = context.PixelsPerWorldUnit;
                    if (strokePx > 0f && ppwu > 0.0001f)
                    {
                        float radius = strokePx * 0.5f / ppwu;
                        Drawing.Draw.ingame.xy.SolidCircle(vertices[0], radius);
                    }
                }
                PopColor();
                return;
            }

            var tmp = new NativeArray<float2>(count, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            for (int i = 0; i < count; i++) tmp[i] = vertices[i];
            PushColor(color);
            Drawing.Draw.ingame.xy.Polyline(tmp, closed);
            if (closed && count > 2)
            {
                float strokePx = ResolveStrokeWidth(style, context);
                float ppwu = context.PixelsPerWorldUnit;
                if (strokePx > 0f && ppwu > 0.0001f)
                {
                    // ALINE Polyline draws separate Lines; the closing corner (last->first) is not auto-joined.
                    float radius = strokePx * 0.5f / ppwu;
                    Drawing.Draw.ingame.xy.SolidCircle(vertices[0], radius);
                }
            }
            PopColor();
            tmp.Dispose();
        }

        void StrokePolyline(float2 a, float2 b, float2 c, bool closed, in GizmoStyle style, Color color, in GizmoRenderContext context)
        {
            _vertexBuffer.Clear();
            _vertexBuffer.Add(a); _vertexBuffer.Add(b); _vertexBuffer.Add(c);
            StrokePolyline(_vertexBuffer, closed, style, color, in context);
        }

        void StrokePolyline(float2 a, float2 b, float2 c, float2 d, bool closed, in GizmoStyle style, Color color, in GizmoRenderContext context)
        {
            _vertexBuffer.Clear();
            _vertexBuffer.Add(a); _vertexBuffer.Add(b); _vertexBuffer.Add(c); _vertexBuffer.Add(d);
            StrokePolyline(_vertexBuffer, closed, style, color, in context);
        }

        void BuildCirclePoints(float2 center, float radius, List<float2> output)
        {
            output.Clear();
            int segments = math.clamp((int)math.ceil(math.max(0f, radius) * 2f * math.PI / 0.15f), 24, 128);
            for (int i = 0; i < segments; i++)
            {
                float t = (i / (float)segments) * math.PI * 2f;
                output.Add(center + new float2(math.cos(t), math.sin(t)) * radius);
            }
        }

        void BuildArcPoints(float2 center, float radius, float start, float sweep, List<float2> output)
        {
            output.Clear();
            int segments = math.max(8, (int)math.ceil(math.abs(sweep) / (math.PI / 24f)));
            for (int i = 0; i <= segments; i++)
            {
                float t = start + sweep * (i / (float)segments);
                output.Add(center + new float2(math.cos(t), math.sin(t)) * math.max(0f, radius));
            }
        }

        void BuildCapsulePoints(in Capsule cap, List<float2> output)
        {
            var capsule = cap;
            output.Clear();
            float2 size = math.max(0f, capsule.Size);
            float radius = math.min(size.x, size.y) * 0.5f;
            float2 inner = math.max(0f, size - new float2(radius * 2f));
            float2 halfInner = inner * 0.5f;
            int arcSeg = 12;
            float rot = capsule.Rotation;
            float rc = math.cos(rot), rs = math.sin(rot);
            float2 Tr(float2 local) => capsule.Center + new float2(rc * local.x - rs * local.y, rs * local.x + rc * local.y);

            for (int i = 0; i <= arcSeg; i++)
            {
                float t = -math.PI * 0.5f + math.PI * (i / (float)arcSeg);
                output.Add(Tr(new float2(halfInner.x + math.cos(t) * radius, halfInner.y + math.sin(t) * radius)));
            }
            for (int i = 0; i <= arcSeg; i++)
            {
                float t = math.PI * 0.5f + math.PI * (i / (float)arcSeg);
                output.Add(Tr(new float2(-halfInner.x + math.cos(t) * radius, -halfInner.y + math.sin(t) * radius)));
            }
        }

        void BuildRoundedRectanglePoints(in RoundedRectangle rr, List<float2> output)
        {
            var rect = rr;
            output.Clear();
            float2 half = math.max(0f, rect.Size) * 0.5f;
            float radius = math.clamp(rect.CornerRadius, 0f, math.cmin(half));
            float2 inner = math.max(0f, half - new float2(radius));
            float rot = rect.Rotation;
            float rc = math.cos(rot), rs = math.sin(rot);
            float2 Tr(float2 local) => rect.Center + new float2(rc * local.x - rs * local.y, rs * local.x + rc * local.y);
            int arcSeg = math.max(4, (int)math.ceil(radius * 2f));

            void AddArc(float2 c, float start, float end)
            {
                for (int i = 0; i <= arcSeg; i++)
                {
                    float t = start + (end - start) * (i / (float)arcSeg);
                    output.Add(Tr(c + new float2(math.cos(t), math.sin(t)) * radius));
                }
            }

            AddArc(new float2(inner.x, inner.y), 0f, math.PI * 0.5f);
            AddArc(new float2(-inner.x, inner.y), math.PI * 0.5f, math.PI);
            AddArc(new float2(-inner.x, -inner.y), math.PI, math.PI * 1.5f);
            AddArc(new float2(inner.x, -inner.y), math.PI * 1.5f, math.PI * 2f);
        }

        static void PushColor(Color color)
        {
            ref var cmd = ref Drawing.Draw.ingame;
            cmd.PushColor(color);
        }

        static void PopColor()
        {
            ref var cmd = ref Drawing.Draw.ingame;
            cmd.PopColor();
        }

        static int EllipseSegments(float2 radii)
        {
            float r = math.cmax(math.abs(radii));
            int s = (int)math.ceil(math.max(0f, r) * 2f * math.PI / 0.2f);
            return math.clamp(s, 24, 128);
        }

        sealed class RecordOrderComparer : IComparer<int>
        {
            public IReadOnlyList<GizmoRecord> Records;
            public int Compare(int a, int b)
            {
                var records = Records;
                int cmp = records[a].Order.CompareTo(records[b].Order);
                return cmp != 0 ? cmp : a.CompareTo(b);
            }
        }
    }
}
