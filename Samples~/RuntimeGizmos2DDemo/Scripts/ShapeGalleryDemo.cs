using Unity.Mathematics;
using UnityEngine;

namespace MUD.Modules.RuntimeGizmos2D.Samples
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class ShapeGalleryDemo : MonoBehaviour
    {
        RuntimeGizmos2DManager _manager;
        RuntimeGizmos2DDemoUI _ui;
        bool _showFill = true;
        bool _showStroke = true;
        int _widthIndex = 1;
        readonly float[] _widths = { 1f, 2f, 4f };

        void Awake()
        {
            SetupCamera();
            SetupManager();
            Rebuild();
            _ui = new RuntimeGizmos2DDemoUI("01 Shape Gallery", new Vector2(500f, 220f));
        }

        void SetupCamera()
        {
            var cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.95f, 0.97f, 0.94f, 1f);
            cam.transform.position = new Vector3(0f, 0f, -10f);
            if (GetComponent<Simple2DCameraController>() == null) gameObject.AddComponent<Simple2DCameraController>();
        }

        void SetupManager()
        {
            _manager = GetComponent<RuntimeGizmos2DManager>();
            if (_manager == null) _manager = gameObject.AddComponent<RuntimeGizmos2DManager>();
        }

        GizmoStyle Style(Color32 fill, Color32 stroke)
        {
            if (_showFill && _showStroke) return GizmoStyle.FillAndStroke(fill, stroke, _widths[_widthIndex]);
            if (_showFill) return GizmoStyle.Fill(fill);
            return GizmoStyle.Stroke(stroke, _widths[_widthIndex]);
        }

        void Rebuild()
        {
            var store = _manager.Store;
            store.Clear();

            Color32 fillA = new Color32(168, 213, 186, 120);
            Color32 strokeA = new Color32(74, 132, 96, 255);
            Color32 fillB = new Color32(247, 210, 170, 130);
            Color32 strokeB = new Color32(196, 128, 82, 255);
            float w = _widths[_widthIndex];

            store.CreateCircle(new Circle { Center = new float2(-7f, 3.2f), Radius = 0.9f }, Style(fillA, strokeA));
            store.CreateEllipse(new Ellipse { Center = new float2(-4.2f, 3.2f), Radii = new float2(1.2f, 0.7f), Rotation = 0.35f }, Style(fillB, strokeB));
            store.CreateRectangle(new Rectangle { Center = new float2(-1.2f, 3.2f), Size = new float2(1.8f, 1.1f), Rotation = 0.25f }, Style(fillA, strokeA));
            store.CreateRoundedRectangle(new RoundedRectangle { Center = new float2(1.8f, 3.2f), Size = new float2(2.0f, 1.2f), Rotation = 0f, CornerRadius = 0.25f }, Style(fillB, strokeB));
            store.CreateTriangle(new Triangle { A = new float2(4.2f, 2.5f), B = new float2(5.8f, 2.5f), C = new float2(5.0f, 4.0f) }, Style(fillA, strokeA));

            store.CreateSector(new Sector { Center = new float2(-7f, 0.2f), Radius = 1.0f, StartAngle = 0.2f, SweepAngle = math.radians(220f) }, Style(fillA, strokeA));
            store.CreateArc(new Arc { Center = new float2(-4.2f, 0.2f), Radius = 1.0f, StartAngle = -0.2f, SweepAngle = math.radians(250f) }, GizmoStyle.Stroke(strokeB, w));
            store.CreateCapsule(new Capsule { Center = new float2(-1.2f, 0.2f), Size = new float2(2.2f, 1.0f), Rotation = 0.4f }, Style(fillB, strokeB));
            store.CreateBezier(new Bezier { P0 = new float2(0.8f, -0.6f), P1 = new float2(1.4f, 1.2f), P2 = new float2(2.8f, -1.0f), P3 = new float2(3.6f, 0.8f) }, GizmoStyle.Stroke(new Color32(130, 170, 210, 255), w));
            store.CreateArrow(new Arrow { Start = new float2(4.4f, -0.5f), End = new float2(6.2f, 0.9f), HeadLength = 0.35f, HeadWidth = 0.22f }, GizmoStyle.Stroke(strokeA, w));

            store.CreateLine(new Line { Start = new float2(-8f, -2.0f), End = new float2(-5.5f, -1.0f) }, GizmoStyle.Stroke(strokeA, w));
            store.CreatePolygon(new float2[]
            {
                new float2(-4.8f, -2.8f), new float2(-2.8f, -2.8f), new float2(-2.8f, -1.2f), new float2(-3.8f, -1.2f),
                new float2(-3.8f, -2.0f), new float2(-4.8f, -2.0f)
            }, Style(fillB, strokeB));
            store.CreatePolyline(new float2[]
            {
                new float2(-1.8f, -2.8f), new float2(-1.0f, -1.4f), new float2(-0.2f, -2.3f), new float2(0.6f, -1.2f), new float2(1.4f, -2.6f)
            }, false, GizmoStyle.Stroke(new Color32(130, 170, 210, 255), w));

            var dashed = GizmoStyle.Stroke(new Color32(214, 120, 120, 255), w).WithDash(0.25f, 0.15f);
            store.CreateRectangle(new Rectangle { Center = new float2(3.2f, -2.0f), Size = new float2(1.8f, 1.2f), Rotation = 0f }, dashed);
            store.CreateText(new TextLabel { Position = new float2(5.0f, -2.0f), Text = "Label", Size = 14f }, GizmoStyle.Fill(new Color32(74, 132, 96, 255)));
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F)) { _showFill = !_showFill; if (!_showFill && !_showStroke) _showStroke = true; Rebuild(); }
            if (Input.GetKeyDown(KeyCode.S)) { _showStroke = !_showStroke; if (!_showFill && !_showStroke) _showFill = true; Rebuild(); }
            if (Input.GetKeyDown(KeyCode.W)) { _widthIndex = (_widthIndex + 1) % _widths.Length; Rebuild(); }

            if (_ui == null) return;
            _ui.Begin();
            _ui.Line("RuntimeGizmos2D shape gallery", new Color(0.22f, 0.50f, 0.36f), true);
            _ui.Line("Circle, Ellipse, Rect, RoundedRect, Triangle, Sector, Arc, Capsule, Bezier, Arrow, Line, Polygon, Polyline, Dashed, Text");
            _ui.Space();
            _ui.Line($"Fill: {(_showFill ? "ON" : "OFF")}  Stroke: {(_showStroke ? "ON" : "OFF")}  Width: {_widths[_widthIndex]:0.##}", new Color(0.35f, 0.45f, 0.40f));
            _ui.Line($"Shape count: {_manager.Store.Count}", new Color(0.35f, 0.45f, 0.40f));
            _ui.Space();
            _ui.Line("F: fill  S: stroke  W: width  MMB/Wheel/R: camera", new Color(0.45f, 0.55f, 0.50f));
            _ui.Draw();
        }

        void OnGUI() { }
    }
}
