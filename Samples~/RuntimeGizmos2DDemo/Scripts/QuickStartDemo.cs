using Unity.Mathematics;
using UnityEngine;

namespace MUD.Modules.RuntimeGizmos2D.Samples
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class QuickStartDemo : MonoBehaviour
    {
        RuntimeGizmos2DManager _manager;
        RuntimeGizmos2DDemoUI _ui;

        void Awake()
        {
            var cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.94f, 0.97f, 0.93f, 1f);
            cam.transform.position = new Vector3(0f, 0f, -10f);
            if (GetComponent<Simple2DCameraController>() == null) gameObject.AddComponent<Simple2DCameraController>();

            _manager = GetComponent<RuntimeGizmos2DManager>();
            if (_manager == null) _manager = gameObject.AddComponent<RuntimeGizmos2DManager>();
            _manager.Clear();

            var store = _manager.Store;
            store.CreateRectangle(new Rectangle { Center = new float2(0f, 0f), Size = new float2(6f, 4f), Rotation = 0f },
                GizmoStyle.Stroke(new Color32(86, 140, 114, 255), 2.5f));
            store.CreateCircle(new Circle { Center = new float2(-1.5f, 0.5f), Radius = 0.8f },
                GizmoStyle.Fill(new Color32(246, 196, 142, 170)));
            store.CreateLine(new Line { Start = new float2(-3f, -2f), End = new float2(3f, -2f) },
                GizmoStyle.Stroke(new Color32(120, 170, 200, 255), 2.5f));
            store.CreatePolyline(new float2[] { new float2(-2.5f, -1.5f), new float2(-1.5f, -0.5f), new float2(-0.5f, -1.2f), new float2(0.5f, -0.4f) }, false,
                GizmoStyle.Stroke(new Color32(232, 140, 120, 255), 2.5f));
            store.CreateTriangle(new Triangle { A = new float2(1.2f, -0.2f), B = new float2(2.6f, -0.2f), C = new float2(1.9f, 1.2f) },
                GizmoStyle.FillAndStroke(new Color32(154, 196, 235, 120), new Color32(88, 132, 180, 255), 2f));

            _ui = new RuntimeGizmos2DDemoUI("00 Quick Start", new Vector2(430f, 180f));
        }

        void OnGUI() { }

        void Update()
        {
            if (_ui == null) return;
            _ui.Begin();
            _ui.Line("Minimal RuntimeGizmos2D setup", new Color(0.22f, 0.50f, 0.36f), true);
            _ui.Line("1) Add RuntimeGizmos2DManager");
            _ui.Line("2) Create shapes via GizmoStore");
            _ui.Line("3) Shapes render every frame via ALINE");
            _ui.Space();
            _ui.Line($"Shape count: {_manager.Store.Count}", new Color(0.35f, 0.45f, 0.40f));
            _ui.Line("Camera: MMB drag pan, Wheel zoom, R reset", new Color(0.45f, 0.55f, 0.50f));
            _ui.Draw();
        }
    }
}
