using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MUD.Modules.RuntimeGizmos2D.Samples
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class RuntimeGizmos2DFeatureDemo : MonoBehaviour
    {
        [Serializable]
        class DemoPage
        {
            public string id;
            public string title;
            [TextArea(3, 8)] public string description;
        }

        struct ShapeEntry
        {
            public GizmoId Id;
            public GizmoShapeType Type;
            public int Layer;
        }

        sealed class HintEntry
        {
            public SpriteRenderer Renderer;
            public GizmoId Id;
        }

        // Radix Slate + Grass (light technical doc), hard corners.
        static readonly Color Slate1 = new Color(0.984f, 0.988f, 0.992f, 1f);   // #FCFCFD app bg
        static readonly Color Slate2 = new Color(0.973f, 0.976f, 0.980f, 1f);   // #F9F9FB panel bg
        static readonly Color Slate3 = new Color(0.945f, 0.953f, 0.961f, 1f);   // #F1F3F5 subtle bg
        static readonly Color Slate4 = new Color(0.925f, 0.933f, 0.941f, 1f);   // #ECEEF0 inner border
        static readonly Color Slate6 = new Color(0.875f, 0.890f, 0.902f, 1f);   // #DFE3E6 border
        static readonly Color Slate11 = new Color(0.408f, 0.439f, 0.463f, 1f);  // #687076 secondary text
        static readonly Color Slate12 = new Color(0.067f, 0.094f, 0.110f, 1f);  // #11181C primary text
        static readonly Color Grass3 = new Color(0.914f, 0.965f, 0.914f, 1f);   // #E9F6E9 accent soft bg
        static readonly Color Grass9 = new Color(0.275f, 0.655f, 0.345f, 1f);   // #46A758 accent
        static readonly Color Grass11 = new Color(0.165f, 0.494f, 0.231f, 1f);  // #2A7E3B accent text
        static readonly Color White = Color.white;

        readonly DemoPage[] _pages =
        {
            new DemoPage { id = "quickstart", title = "Quick Start", description = "最小接入示例。\n\n• 添加 RuntimeGizmos2DManager\n• 通过 GizmoStore 创建形状\n• 每帧由 ALINE 渲染\n\n这是最基础的使用方式。" },
            new DemoPage { id = "gallery", title = "Shape Gallery", description = "内置 2D 形状展示。\n\n• Fill / Stroke / FillAndStroke\n• Screen/World stroke width\n• Dash 虚线\n• Rotation / Rounded / Bezier / Arrow / Text\n\n用于确认形状覆盖和样式语义。" },
            new DemoPage { id = "sprites", title = "Sprite Hints", description = "Sprite bounds 运行时提示（主要用例）。\n\n• 运行时状态，不持久化\n• 点击选择高亮\n• 显示/隐藏/重建\n\n适合地图编辑器中的对象提示。" },
            new DemoPage { id = "editing", title = "Dynamic Editing", description = "运行时编辑与查询。\n\n• 拖拽移动形状\n• HitTest 选中\n• Layer 可见性\n• Camera culling\n• Delete / Reset\n\n验证 Store 更新与渲染联动。" },
        };

        readonly List<Button> _navButtons = new List<Button>();
        readonly List<ShapeEntry> _entries = new List<ShapeEntry>();
        readonly List<HintEntry> _hintEntries = new List<HintEntry>();
        readonly List<SpriteRenderer> _sprites = new List<SpriteRenderer>();

        RuntimeGizmos2DManager _manager;
        int _currentPage = -1;

        GameObject _uiRoot;
        RectTransform _navContent;
        RectTransform _controlsContent;
        Text _titleText;
        Text _descText;
        Text _statsText;

        bool _showFill = true;
        bool _showStroke = true;
        int _widthIndex = 1;
        readonly float[] _widths = { 1f, 2f, 4f };

        bool _showHints = true;
        int _selectedSprite = -1;

        int _selectedEdit = -1;
        bool _layer1Visible = true;
        Vector3 _lastMouseWorld;

        void Awake()
        {
            EnsureCamera();
            EnsureManager();
            EnsureUI();
            SelectPage(0);
        }

        void EnsureCamera()
        {
            var cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Slate1;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            if (GetComponent<Simple2DCameraController>() == null) gameObject.AddComponent<Simple2DCameraController>();
        }

        void EnsureManager()
        {
            _manager = GetComponent<RuntimeGizmos2DManager>();
            if (_manager == null) _manager = gameObject.AddComponent<RuntimeGizmos2DManager>();
        }

        void Update()
        {
            if (_currentPage < 0) return;
            string id = _pages[_currentPage].id;
            if (id == "sprites") UpdateSprites();
            else if (id == "editing") UpdateEditing();
            UpdateStats();
        }

        void OnGUI() { }

        void SelectPage(int index)
        {
            if (index < 0 || index >= _pages.Length) return;
            _currentPage = index;
            for (int i = 0; i < _navButtons.Count; i++)
            {
                bool selected = i == index;
                var img = _navButtons[i].GetComponent<Image>();
                if (img != null) img.color = selected ? Grass9 : Slate3;
                var txt = _navButtons[i].GetComponentInChildren<Text>();
                if (txt != null) txt.color = selected ? White : Slate12;
            }
            var page = _pages[index];
            if (_titleText != null) _titleText.text = page.title;
            if (_descText != null) _descText.text = page.description;
            RebuildPage();
            BuildControls();
        }

        void RebuildPage()
        {
            ClearPageState();
            string id = _pages[_currentPage].id;
            switch (id)
            {
                case "quickstart": BuildQuickStart(); break;
                case "gallery": BuildGallery(); break;
                case "sprites": BuildSprites(); break;
                case "editing": BuildEditing(); break;
            }
        }

        void ClearPageState()
        {
            _manager.Clear();
            _entries.Clear();
            _hintEntries.Clear();
            _selectedSprite = -1;
            _selectedEdit = -1;
            _layer1Visible = true;
            _manager.UseCameraCulling = false;
            for (int i = _sprites.Count - 1; i >= 0; i--)
            {
                if (_sprites[i] != null) DestroyObj(_sprites[i].gameObject);
            }
            _sprites.Clear();
            var cam = GetComponent<Camera>();
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 7f;
                cam.transform.position = new Vector3(0f, 0f, -10f);
                cam.backgroundColor = Slate1;
            }
        }

        void BuildQuickStart()
        {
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
        }

        GizmoStyle GalleryStyle(Color32 fill, Color32 stroke)
        {
            float w = _widths[_widthIndex];
            if (_showFill && _showStroke) return GizmoStyle.FillAndStroke(fill, stroke, w);
            if (_showFill) return GizmoStyle.Fill(fill);
            return GizmoStyle.Stroke(stroke, w);
        }

        void BuildGallery()
        {
            var store = _manager.Store;
            Color32 fillA = new Color32(168, 213, 186, 120);
            Color32 strokeA = new Color32(74, 132, 96, 255);
            Color32 fillB = new Color32(247, 210, 170, 130);
            Color32 strokeB = new Color32(196, 128, 82, 255);
            float w = _widths[_widthIndex];

            store.CreateCircle(new Circle { Center = new float2(-7f, 3.2f), Radius = 0.9f }, GalleryStyle(fillA, strokeA));
            store.CreateEllipse(new Ellipse { Center = new float2(-4.2f, 3.2f), Radii = new float2(1.2f, 0.7f), Rotation = 0.35f }, GalleryStyle(fillB, strokeB));
            store.CreateRectangle(new Rectangle { Center = new float2(-1.2f, 3.2f), Size = new float2(1.8f, 1.1f), Rotation = 0.25f }, GalleryStyle(fillA, strokeA));
            store.CreateRoundedRectangle(new RoundedRectangle { Center = new float2(1.8f, 3.2f), Size = new float2(2.0f, 1.2f), Rotation = 0f, CornerRadius = 0.25f }, GalleryStyle(fillB, strokeB));
            store.CreateTriangle(new Triangle { A = new float2(4.2f, 2.5f), B = new float2(5.8f, 2.5f), C = new float2(5.0f, 4.0f) }, GalleryStyle(fillA, strokeA));

            store.CreateSector(new Sector { Center = new float2(-7f, 0.2f), Radius = 1.0f, StartAngle = 0.2f, SweepAngle = math.radians(220f) }, GalleryStyle(fillA, strokeA));
            store.CreateArc(new Arc { Center = new float2(-4.2f, 0.2f), Radius = 1.0f, StartAngle = -0.2f, SweepAngle = math.radians(250f) }, GizmoStyle.Stroke(strokeB, w));
            store.CreateCapsule(new Capsule { Center = new float2(-1.2f, 0.2f), Size = new float2(2.2f, 1.0f), Rotation = 0.4f }, GalleryStyle(fillB, strokeB));
            store.CreateBezier(new Bezier { P0 = new float2(0.8f, -0.6f), P1 = new float2(1.4f, 1.2f), P2 = new float2(2.8f, -1.0f), P3 = new float2(3.6f, 0.8f) }, GizmoStyle.Stroke(new Color32(130, 170, 210, 255), w));
            store.CreateArrow(new Arrow { Start = new float2(4.4f, -0.5f), End = new float2(6.2f, 0.9f), HeadLength = 0.35f, HeadWidth = 0.22f }, GizmoStyle.Stroke(strokeA, w));

            store.CreateLine(new Line { Start = new float2(-8f, -2.0f), End = new float2(-5.5f, -1.0f) }, GizmoStyle.Stroke(strokeA, w));
            store.CreatePolygon(new float2[]
            {
                new float2(-4.8f, -2.8f), new float2(-2.8f, -2.8f), new float2(-2.8f, -1.2f), new float2(-3.8f, -1.2f),
                new float2(-3.8f, -2.0f), new float2(-4.8f, -2.0f)
            }, GalleryStyle(fillB, strokeB));
            store.CreatePolyline(new float2[]
            {
                new float2(-1.8f, -2.8f), new float2(-1.0f, -1.4f), new float2(-0.2f, -2.3f), new float2(0.6f, -1.2f), new float2(1.4f, -2.6f)
            }, false, GizmoStyle.Stroke(new Color32(130, 170, 210, 255), w));

            var dashed = GizmoStyle.Stroke(new Color32(214, 120, 120, 255), w).WithDash(0.25f, 0.15f);
            store.CreateRectangle(new Rectangle { Center = new float2(3.2f, -2.0f), Size = new float2(1.8f, 1.2f), Rotation = 0f }, dashed);
            store.CreateText(new TextLabel { Position = new float2(5.0f, -2.0f), Text = "Label", Size = 14f }, GizmoStyle.Fill(new Color32(74, 132, 96, 255)));
        }

        void BuildSprites()
        {
            GetComponent<Camera>().orthographicSize = 6f;
            var tex = Texture2D.whiteTexture;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
            SpawnSprite(sprite, new Vector3(-3.5f, 1.5f, 0f), new Vector3(2.5f, 1.5f, 1f), new Color(0.72f, 0.85f, 0.76f));
            SpawnSprite(sprite, new Vector3(0f, 1.5f, 0f), new Vector3(1.5f, 2.5f, 1f), new Color(0.98f, 0.86f, 0.72f));
            SpawnSprite(sprite, new Vector3(3.5f, 1.5f, 0f), new Vector3(2f, 2f, 1f), new Color(0.75f, 0.87f, 0.95f));
            SpawnSprite(sprite, new Vector3(-2f, -2f, 0f), new Vector3(3f, 1.2f, 1f), new Color(0.96f, 0.78f, 0.76f));
            SpawnSprite(sprite, new Vector3(2.5f, -2f, 0f), new Vector3(1.8f, 2.2f, 1f), new Color(0.86f, 0.82f, 0.93f));
            RebuildHints();
        }

        void SpawnSprite(Sprite sprite, Vector3 pos, Vector3 scale, Color color)
        {
            var go = new GameObject("HintSprite_" + _sprites.Count);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            _sprites.Add(sr);
        }

        void RebuildHints()
        {
            _manager.Clear();
            _hintEntries.Clear();
            _selectedSprite = -1;
            for (int i = 0; i < _sprites.Count; i++)
            {
                var sr = _sprites[i];
                if (sr == null) continue;
                var id = _manager.AddSpriteBoundsHint(sr, new Color(0.45f, 0.62f, 0.52f, 0.95f), 2f);
                _hintEntries.Add(new HintEntry { Renderer = sr, Id = id });
            }
            ApplyHintStyles(-1);
        }

        void UpdateSprites()
        {
            if (Input.GetMouseButtonDown(0) && !IsPointerOverUI())
            {
                var world = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                int hit = -1;
                for (int i = 0; i < _hintEntries.Count; i++)
                {
                    var sr = _hintEntries[i].Renderer;
                    if (sr == null) continue;
                    if (sr.bounds.Contains(new Vector3(world.x, world.y, sr.bounds.center.z))) { hit = i; break; }
                }
                _selectedSprite = hit;
                ApplyHintStyles(hit);
            }
        }

        void ApplyHintStyles(int selected)
        {
            for (int i = 0; i < _hintEntries.Count; i++)
            {
                var id = _hintEntries[i].Id;
                if (i == selected)
                    _manager.Store.SetStyle(id, GizmoStyle.Stroke(new Color32(224, 150, 92, 255), 3.5f));
                else
                    _manager.Store.SetStyle(id, GizmoStyle.Stroke(new Color32(102, 148, 118, 220), 2f));
            }
        }

        void BuildEditing()
        {
            var store = _manager.Store;
            AddEntry(store.CreateCircle(new Circle { Center = new float2(-4f, 2f), Radius = 1f }, GizmoStyle.FillAndStroke(new Color32(164, 210, 190, 120), new Color32(74, 132, 96, 255), 2f), 0), GizmoShapeType.Circle, 0);
            AddEntry(store.CreateRectangle(new Rectangle { Center = new float2(0f, 2f), Size = new float2(2.2f, 1.4f), Rotation = 0.3f }, GizmoStyle.Stroke(new Color32(196, 128, 82, 255), 2.5f), 0), GizmoShapeType.Rectangle, 0);
            AddEntry(store.CreatePolygon(new float2[] { new float2(3f, 1f), new float2(5.5f, 1f), new float2(5.5f, 3.2f), new float2(4.2f, 3.2f), new float2(4.2f, 2.2f), new float2(3f, 2.2f) }, GizmoStyle.FillAndStroke(new Color32(248, 206, 170, 120), new Color32(196, 128, 82, 255), 2f), 0), GizmoShapeType.Polygon, 0);
            AddEntry(store.CreatePolyline(new float2[] { new float2(-5f, -2.5f), new float2(-3f, -1f), new float2(-1f, -2.2f), new float2(1f, -0.8f) }, false, GizmoStyle.Stroke(new Color32(116, 164, 206, 255), 2.5f), 1), GizmoShapeType.Polyline, 1);
            AddEntry(store.CreateLine(new Line { Start = new float2(2.5f, -2.8f), End = new float2(6f, -1f) }, GizmoStyle.Stroke(new Color32(184, 152, 206, 255), 2.5f), 1), GizmoShapeType.Line, 1);
        }

        void AddEntry(GizmoId id, GizmoShapeType type, int layer) => _entries.Add(new ShapeEntry { Id = id, Type = type, Layer = layer });

        void UpdateEditing()
        {
            if (Input.GetKeyDown(KeyCode.Delete) && _selectedEdit >= 0 && _selectedEdit < _entries.Count)
            {
                _manager.Store.Remove(_entries[_selectedEdit].Id);
                _entries.RemoveAt(_selectedEdit);
                _selectedEdit = -1;
            }

            var mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            if (Input.GetMouseButtonDown(0) && !IsPointerOverUI())
            {
                _selectedEdit = FindEditHit(new float2(mouseWorld.x, mouseWorld.y));
                _lastMouseWorld = mouseWorld;
            }
            if (Input.GetMouseButton(0) && _selectedEdit >= 0 && _selectedEdit < _entries.Count && !IsPointerOverUI())
            {
                var delta = mouseWorld - _lastMouseWorld;
                if (delta.sqrMagnitude > 0.000001f)
                {
                    MoveShape(_entries[_selectedEdit], new float2(delta.x, delta.y));
                    _lastMouseWorld = mouseWorld;
                }
            }
        }

        int FindEditHit(float2 p)
        {
            var cam = Camera.main;
            float ppwu = cam != null && cam.orthographic ? Screen.height / (cam.orthographicSize * 2f) : 0f;
            var id = _manager.Store.HitTest(p, ppwu);
            if (!id.IsValid) return -1;
            for (int i = 0; i < _entries.Count; i++)
                if (_entries[i].Id == id) return i;
            return -1;
        }

        void MoveShape(ShapeEntry entry, float2 delta)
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

        void BuildControls()
        {
            if (_controlsContent == null) return;
            foreach (Transform c in _controlsContent) DestroyObj(c.gameObject);
            if (_currentPage < 0) return;
            string id = _pages[_currentPage].id;
            switch (id)
            {
                case "quickstart":
                    CreateHint("最小示例无需参数。可用鼠标中键拖拽、滚轮缩放、R 重置相机。");
                    break;
                case "gallery":
                    CreateEnumControl("Fill", new[] { "Off", "On" }, () => _showFill ? 1 : 0, v => { _showFill = v == 1; if (!_showFill && !_showStroke) _showStroke = true; RebuildPage(); BuildControls(); });
                    CreateEnumControl("Stroke", new[] { "Off", "On" }, () => _showStroke ? 1 : 0, v => { _showStroke = v == 1; if (!_showFill && !_showStroke) _showFill = true; RebuildPage(); BuildControls(); });
                    CreateEnumControl("Width", new[] { "1", "2", "4" }, () => _widthIndex, v => { _widthIndex = v; RebuildPage(); BuildControls(); });
                    CreateHint("F/S/W 快捷键也可切换。展示所有内置形状类型。");
                    break;
                case "sprites":
                    CreateEnumControl("Hints", new[] { "Off", "On" }, () => _showHints ? 1 : 0, v => { _showHints = v == 1; for (int i = 0; i < _hintEntries.Count; i++) _manager.Store.SetVisible(_hintEntries[i].Id, _showHints); BuildControls(); });
                    CreateActionButton("Rebuild Hints", () => { RebuildHints(); BuildControls(); });
                    CreateHint("左键点击 Sprite 选中，高亮显示边框。H 可切换显示。");
                    break;
                case "editing":
                    CreateEnumControl("Culling", new[] { "Off", "On" }, () => _manager.UseCameraCulling ? 1 : 0, v => { _manager.UseCameraCulling = v == 1; BuildControls(); });
                    CreateEnumControl("Layer1", new[] { "Hidden", "Visible" }, () => _layer1Visible ? 1 : 0, v => {
                        _layer1Visible = v == 1;
                        for (int i = 0; i < _entries.Count; i++)
                            if (_entries[i].Layer == 1) _manager.Store.SetVisible(_entries[i].Id, _layer1Visible);
                        BuildControls();
                    });
                    CreateActionButton("Reset Scene", () => { RebuildPage(); BuildControls(); });
                    CreateHint("左键拖拽移动，Delete 删除选中，Backspace 重置。");
                    break;
            }
        }

        void UpdateStats()
        {
            if (_statsText == null) return;
            string id = _currentPage >= 0 ? _pages[_currentPage].id : "";
            string extra = "";
            if (id == "sprites") extra = $"Sprites: {_sprites.Count}  Selected: {(_selectedSprite >= 0 ? _selectedSprite.ToString() : "none")}  Visible: {_showHints}\n";
            else if (id == "editing") extra = $"Selected: {(_selectedEdit >= 0 ? _entries[_selectedEdit].Type.ToString() : "none")}  Culling: {_manager.UseCameraCulling}  Layer1: {_layer1Visible}\n";
            _statsText.text =
                extra +
                $"Store count: {_manager.Store.Count}  Version: {_manager.Store.Version}\n" +
                $"Camera: orthoSize={GetComponent<Camera>().orthographicSize:F2}\n" +
                "MMB/Wheel/R: camera";
        }

        bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        void EnsureUI()
        {
            EnsureEventSystem();
            if (_uiRoot != null) return;
            var existing = GameObject.Find("RuntimeGizmos2DFeatureDemoUI");
            if (existing != null)
            {
                _uiRoot = existing;
                BindUI(existing);
                BuildNavButtons();
                BuildControls();
                return;
            }

            var canvasGO = new GameObject("RuntimeGizmos2DFeatureDemoUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _uiRoot = canvasGO;
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var root = canvasGO.GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = Vector2.zero; root.offsetMax = Vector2.zero;

            var left = CreatePanel(root, "LeftNav", Slate2);
            SetRect(left, 0, 0, 0, 1, 0, 0, 260, 0);
            AddBorder(left.gameObject, Slate6);
            CreateText(left, "NavTitle", "RuntimeGizmos2D", 20, FontStyle.Bold, Slate12, TextAnchor.MiddleLeft, new Vector2(16, -16), new Vector2(220, 32));
            var navScroll = CreateScroll(left, "NavScroll", new Vector2(0, 0), new Vector2(1, 1), new Vector2(8, 8), new Vector2(-8, -56));
            _navContent = navScroll.content;

            var right = CreatePanel(root, "RightInfo", Slate2);
            SetRect(right, 1, 1, 0, 1, -360, 0, 0, 0);
            AddBorder(right.gameObject, Slate6);
            _titleText = CreateText(right, "Title", "", 22, FontStyle.Bold, Slate12, TextAnchor.UpperLeft, new Vector2(16, -16), new Vector2(328, 36));
            _descText = CreateText(right, "Desc", "", 14, FontStyle.Normal, Slate11, TextAnchor.UpperLeft, new Vector2(16, -60), new Vector2(328, 220));
            _descText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _descText.verticalOverflow = VerticalWrapMode.Overflow;

            CreateText(right, "CtrlTitle", "参数", 16, FontStyle.Bold, Slate12, TextAnchor.UpperLeft, new Vector2(16, -290), new Vector2(328, 24));
            var ctrlScroll = CreateScroll(right, "CtrlScroll", new Vector2(0, 0), new Vector2(1, 1), new Vector2(8, 180), new Vector2(-8, -320));
            _controlsContent = ctrlScroll.content;

            _statsText = CreateText(right, "Stats", "", 13, FontStyle.Normal, Grass11, TextAnchor.UpperLeft, new Vector2(16, -700), new Vector2(328, 140));
            _statsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _statsText.verticalOverflow = VerticalWrapMode.Overflow;

            BuildNavButtons();
            BuildControls();
        }

        void BindUI(GameObject root)
        {
            _navContent = root.transform.Find("LeftNav/NavScroll/Viewport/Content")?.GetComponent<RectTransform>();
            _controlsContent = root.transform.Find("RightInfo/CtrlScroll/Viewport/Content")?.GetComponent<RectTransform>();
            _titleText = root.transform.Find("RightInfo/Title")?.GetComponent<Text>();
            _descText = root.transform.Find("RightInfo/Desc")?.GetComponent<Text>();
            _statsText = root.transform.Find("RightInfo/Stats")?.GetComponent<Text>();
        }

        void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            if (!Application.isPlaying) es.hideFlags = HideFlags.DontSaveInEditor;
        }

        void BuildNavButtons()
        {
            if (_navContent == null) return;
            foreach (Transform c in _navContent) DestroyObj(c.gameObject);
            _navButtons.Clear();
            for (int i = 0; i < _pages.Length; i++)
            {
                int idx = i;
                var btnGO = new GameObject(_pages[i].id, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                btnGO.transform.SetParent(_navContent, false);
                btnGO.GetComponent<LayoutElement>().preferredHeight = 40;
                var img = btnGO.GetComponent<Image>(); img.color = Slate3;
                AddBorder(btnGO, Slate6);
                var btn = btnGO.GetComponent<Button>();
                btn.targetGraphic = img;
                var colors = btn.colors;
                colors.normalColor = Slate3; colors.highlightedColor = Slate4; colors.selectedColor = Grass9; colors.pressedColor = Grass9;
                colors.colorMultiplier = 1f; colors.fadeDuration = 0.05f;
                btn.colors = colors;
                btn.onClick.AddListener(() => SelectPage(idx));

                var txt = CreateText(btnGO.GetComponent<RectTransform>(), "Label", _pages[i].title, 15, FontStyle.Normal, Slate12, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero);
                var tr = txt.GetComponent<RectTransform>();
                tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(12, 0); tr.offsetMax = new Vector2(-12, 0);
                _navButtons.Add(btn);
            }
        }

        void CreateHint(string text)
        {
            var go = new GameObject("Hint", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(_controlsContent, false);
            go.GetComponent<LayoutElement>().preferredHeight = 60;
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = 13; t.color = Slate11; t.alignment = TextAnchor.UpperLeft;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = text;
        }

        void CreateActionButton(string label, Action onClick)
        {
            var row = CreateRow(label);
            CreateSmallButton(row, label, onClick, 180f);
        }

        void CreateEnumControl(string label, string[] options, Func<int> get, Action<int> set)
        {
            var row = CreateRow(label);
            for (int i = 0; i < options.Length; i++)
            {
                int idx = i;
                bool selected = get() == idx;
                var btn = CreateSmallButton(row, options[i], () => set(idx), Mathf.Max(48, options[i].Length * 10 + 14));
                var img = btn.GetComponent<Image>();
                if (img != null) img.color = selected ? Grass9 : Slate3;
                var txt = btn.GetComponentInChildren<Text>();
                if (txt != null) txt.color = selected ? White : Slate12;
            }
        }

        RectTransform CreateRow(string label)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(_controlsContent, false);
            go.GetComponent<LayoutElement>().preferredHeight = 32;
            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4; hlg.childControlWidth = true; hlg.childControlHeight = true; hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = true;
            hlg.padding = new RectOffset(2, 2, 2, 2);

            var lbl = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            lbl.transform.SetParent(go.transform, false);
            lbl.GetComponent<LayoutElement>().preferredWidth = 64;
            var t = lbl.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = label; t.fontSize = 13; t.color = Slate11; t.alignment = TextAnchor.MiddleLeft;
            return go.GetComponent<RectTransform>();
        }

        Button CreateSmallButton(RectTransform parent, string text, Action onClick, float width = 48f)
        {
            var go = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredWidth = width;
            var img = go.GetComponent<Image>(); img.color = Slate3;
            AddBorder(go, Slate6);
            var btn = go.GetComponent<Button>(); btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Slate3; colors.highlightedColor = Slate4; colors.selectedColor = Grass9; colors.pressedColor = Grass9;
            colors.fadeDuration = 0.05f; colors.colorMultiplier = 1f;
            btn.colors = colors;
            btn.onClick.AddListener(() => onClick());
            var txtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGO.transform.SetParent(go.transform, false);
            var rt = txtGO.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var txt = txtGO.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = text; txt.fontSize = 12; txt.color = Slate12; txt.alignment = TextAnchor.MiddleCenter;
            return btn;
        }

        static RectTransform CreatePanel(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go.GetComponent<RectTransform>();
        }

        static void AddBorder(GameObject go, Color c)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = c;
            o.effectDistance = new Vector2(1, -1);
            o.useGraphicAlpha = false;
        }

        static void SetRect(RectTransform rt, float anchorMinX, float anchorMaxX, float anchorMinY, float anchorMaxY, float offMinX, float offMinY, float offMaxX, float offMaxY)
        {
            rt.anchorMin = new Vector2(anchorMinX, anchorMinY);
            rt.anchorMax = new Vector2(anchorMaxX, anchorMaxY);
            rt.offsetMin = new Vector2(offMinX, offMinY);
            rt.offsetMax = new Vector2(offMaxX, offMaxY);
        }

        static Text CreateText(RectTransform parent, string name, string text, int size, FontStyle style, Color color, TextAnchor anchor, Vector2 pos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text; t.fontSize = size; t.fontStyle = style; t.color = color; t.alignment = anchor;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
            return t;
        }

        static (ScrollRect scroll, RectTransform content) CreateScroll(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewport.transform.SetParent(go.transform, false);
            var vrt = viewport.GetComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.one; vrt.offsetMin = Vector2.zero; vrt.offsetMax = Vector2.zero;
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            var crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0, 1); crt.anchorMax = new Vector2(1, 1); crt.pivot = new Vector2(0.5f, 1); crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 4; vlg.childControlHeight = true; vlg.childControlWidth = true; vlg.childForceExpandHeight = false; vlg.childForceExpandWidth = true;
            vlg.padding = new RectOffset(4, 4, 4, 4);
            var csf = content.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = go.GetComponent<ScrollRect>();
            sr.viewport = vrt; sr.content = crt; sr.horizontal = false; sr.vertical = true;
            return (sr, crt);
        }

        void DestroyObj(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
        }
    }
}


