using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace MUD.Modules.RuntimeGizmos2D.Samples
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class DynamicEditingDemo : MonoBehaviour
    {
        struct Entry
        {
            public GizmoId Id;
            public GizmoShapeType Type;
        }

        RuntimeGizmos2DManager _manager;
        RuntimeGizmos2DDemoUI _ui;
        readonly List<Entry> _entries = new List<Entry>();
        int _selected = -1;
        bool _layer1Visible = true;
        Vector3 _lastMouseWorld;

        void Awake()
        {
            SetupCamera();
            SetupManager();
            BuildScene();
            _ui = new RuntimeGizmos2DDemoUI("03 Dynamic Editing", new Vector2(500f, 250f));
        }

        void SetupCamera()
        {
            var cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.94f, 0.96f, 0.95f, 1f);
            cam.transform.position = new Vector3(0f, 0f, -10f);
            if (GetComponent<Simple2DCameraController>() == null) gameObject.AddComponent<Simple2DCameraController>();
        }

        void SetupManager()
        {
            _manager = GetComponent<RuntimeGizmos2DManager>();
            if (_manager == null) _manager = gameObject.AddComponent<RuntimeGizmos2DManager>();
            _manager.UseCameraCulling = false;
        }

        void BuildScene()
        {
            _manager.Clear();
            _entries.Clear();
            _selected = -1;
            _layer1Visible = true;

            var store = _manager.Store;
            Add(store.CreateCircle(new Circle { Center = new float2(-4f, 2f), Radius = 1f }, GizmoStyle.FillAndStroke(new Color32(164, 210, 190, 120), new Color32(74, 132, 96, 255), 2f), 0), GizmoShapeType.Circle);
            Add(store.CreateRectangle(new Rectangle { Center = new float2(0f, 2f), Size = new float2(2.2f, 1.4f), Rotation = 0.3f }, GizmoStyle.Stroke(new Color32(196, 128, 82, 255), 2.5f), 0), GizmoShapeType.Rectangle);
            Add(store.CreatePolygon(new float2[] { new float2(3f, 1f), new float2(5.5f, 1f), new float2(5.5f, 3.2f), new float2(4.2f, 3.2f), new float2(4.2f, 2.2f), new float2(3f, 2.2f) }, GizmoStyle.FillAndStroke(new Color32(248, 206, 170, 120), new Color32(196, 128, 82, 255), 2f), 0), GizmoShapeType.Polygon);
            Add(store.CreatePolyline(new float2[] { new float2(-5f, -2.5f), new float2(-3f, -1f), new float2(-1f, -2.2f), new float2(1f, -0.8f) }, false, GizmoStyle.Stroke(new Color32(116, 164, 206, 255), 2.5f), 1), GizmoShapeType.Polyline);
            Add(store.CreateLine(new Line { Start = new float2(2.5f, -2.8f), End = new float2(6f, -1f) }, GizmoStyle.Stroke(new Color32(184, 152, 206, 255), 2.5f), 1), GizmoShapeType.Line);
        }

        void Add(GizmoId id, GizmoShapeType type) => _entries.Add(new Entry { Id = id, Type = type });

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Backspace)) BuildScene();
            if (Input.GetKeyDown(KeyCode.C)) _manager.UseCameraCulling = !_manager.UseCameraCulling;
            if (Input.GetKeyDown(KeyCode.L))
            {
                _layer1Visible = !_layer1Visible;
                for (int i = 0; i < _entries.Count; i++)
                {
                    if (_manager.Store.TryGetRecord(_entries[i].Id, out var rec) && rec.LayerId == 1)
                        _manager.Store.SetVisible(_entries[i].Id, _layer1Visible);
                }
            }
            if (Input.GetKeyDown(KeyCode.Delete) && _selected >= 0 && _selected < _entries.Count)
            {
                _manager.Store.Remove(_entries[_selected].Id);
                _entries.RemoveAt(_selected);
                _selected = -1;
            }

            var mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            if (Input.GetMouseButtonDown(0))
            {
                _selected = FindHit(new float2(mouseWorld.x, mouseWorld.y));
                _lastMouseWorld = mouseWorld;
            }
            if (Input.GetMouseButton(0) && _selected >= 0 && _selected < _entries.Count)
            {
                var delta = mouseWorld - _lastMouseWorld;
                if (delta.sqrMagnitude > 0.000001f)
                {
                    MoveShape(_entries[_selected], new float2(delta.x, delta.y));
                    _lastMouseWorld = mouseWorld;
                }
            }

            if (_ui == null) return;
            _ui.Begin();
            _ui.Line("Runtime editing / culling / layers", new Color(0.22f, 0.50f, 0.36f), true);
            _ui.Line("Drag shapes, toggle camera culling, hide layer 1, delete selection.");
            _ui.Space();
            _ui.Line($"Count: {_manager.Store.Count}  Version: {_manager.Store.Version}", new Color(0.35f, 0.45f, 0.40f));
            _ui.Line($"Selected: {(_selected >= 0 ? _entries[_selected].Type.ToString() : "none")}  Culling: {_manager.UseCameraCulling}  Layer1 visible: {_layer1Visible}", new Color(0.35f, 0.45f, 0.40f));
            _ui.Space();
            _ui.Line("Left drag: move  C: culling  L: layer1  Delete: remove  Backspace: reset", new Color(0.45f, 0.55f, 0.50f));
            _ui.Draw();
        }

        int FindHit(float2 p)
        {
            var cam = Camera.main;
            float ppwu = cam != null && cam.orthographic ? Screen.height / (cam.orthographicSize * 2f) : 0f;
            var id = _manager.Store.HitTest(p, ppwu);
            if (!id.IsValid) return -1;
            for (int i = 0; i < _entries.Count; i++)
                if (_entries[i].Id == id) return i;
            return -1;
        }

        void MoveShape(Entry entry, float2 delta)
        {
            var store = _manager.Store;
            switch (entry.Type)
            {
                case GizmoShapeType.Circle:
                    if (store.TryGetCircle(entry.Id, out var c)) { c.Center += delta; store.SetCircle(entry.Id, in c); }
                    break;
                case GizmoShapeType.Rectangle:
                    if (store.TryGetRectangle(entry.Id, out var r)) { r.Center += delta; store.SetRectangle(entry.Id, in r); }
                    break;
                case GizmoShapeType.Line:
                    if (store.TryGetLine(entry.Id, out var l)) { l.Start += delta; l.End += delta; store.SetLine(entry.Id, in l); }
                    break;
                case GizmoShapeType.Polygon:
                    if (store.TryGetPolygon(entry.Id, out _, out var pr))
                    {
                        var pts = new List<float2>(pr.Count);
                        store.CopyPathVertices(pr, pts);
                        for (int i = 0; i < pts.Count; i++) pts[i] += delta;
                        store.SetPolygonVertices(entry.Id, pts.ToArray());
                    }
                    break;
                case GizmoShapeType.Polyline:
                    if (store.TryGetPolyline(entry.Id, out var pl, out var lr))
                    {
                        var pts = new List<float2>(lr.Count);
                        store.CopyPathVertices(lr, pts);
                        for (int i = 0; i < pts.Count; i++) pts[i] += delta;
                        store.SetPolylineVertices(entry.Id, pts.ToArray(), pl.Closed);
                    }
                    break;
            }
        }

        void OnGUI() { }
    }
}
