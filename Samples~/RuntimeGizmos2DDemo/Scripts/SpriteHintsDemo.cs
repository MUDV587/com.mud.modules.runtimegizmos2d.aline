using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace MUD.Modules.RuntimeGizmos2D.Samples
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class SpriteHintsDemo : MonoBehaviour
    {
        sealed class HintEntry
        {
            public SpriteRenderer Renderer;
            public GizmoId Id;
        }

        RuntimeGizmos2DManager _manager;
        RuntimeGizmos2DDemoUI _ui;
        readonly List<HintEntry> _entries = new List<HintEntry>();
        readonly List<SpriteRenderer> _sprites = new List<SpriteRenderer>();
        bool _showHints = true;
        int _selected = -1;

        void Awake()
        {
            SetupCamera();
            SetupManager();
            CreateSprites();
            RebuildHints();
            _ui = new RuntimeGizmos2DDemoUI("02 Sprite Hints", new Vector2(490f, 230f));
        }

        void SetupCamera()
        {
            var cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.93f, 0.96f, 0.92f, 1f);
            cam.transform.position = new Vector3(0f, 0f, -10f);
            if (GetComponent<Simple2DCameraController>() == null) gameObject.AddComponent<Simple2DCameraController>();
        }

        void SetupManager()
        {
            _manager = GetComponent<RuntimeGizmos2DManager>();
            if (_manager == null) _manager = gameObject.AddComponent<RuntimeGizmos2DManager>();
        }

        void CreateSprites()
        {
            var tex = Texture2D.whiteTexture;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);

            Spawn(sprite, new Vector3(-3.5f, 1.5f, 0f), new Vector3(2.5f, 1.5f, 1f), new Color(0.72f, 0.85f, 0.76f));
            Spawn(sprite, new Vector3(0f, 1.5f, 0f), new Vector3(1.5f, 2.5f, 1f), new Color(0.98f, 0.86f, 0.72f));
            Spawn(sprite, new Vector3(3.5f, 1.5f, 0f), new Vector3(2f, 2f, 1f), new Color(0.75f, 0.87f, 0.95f));
            Spawn(sprite, new Vector3(-2f, -2f, 0f), new Vector3(3f, 1.2f, 1f), new Color(0.96f, 0.78f, 0.76f));
            Spawn(sprite, new Vector3(2.5f, -2f, 0f), new Vector3(1.8f, 2.2f, 1f), new Color(0.86f, 0.82f, 0.93f));
        }

        void Spawn(Sprite sprite, Vector3 pos, Vector3 scale, Color color)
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
            _entries.Clear();
            for (int i = 0; i < _sprites.Count; i++)
            {
                var sr = _sprites[i];
                if (sr == null) continue;
                var id = _manager.AddSpriteBoundsHint(sr, new Color(0.45f, 0.62f, 0.52f, 0.95f), 2f);
                _entries.Add(new HintEntry { Renderer = sr, Id = id });
            }
            _selected = -1;
            ApplyHintStyles(-1);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.H))
            {
                _showHints = !_showHints;
                for (int i = 0; i < _entries.Count; i++) _manager.Store.SetVisible(_entries[i].Id, _showHints);
            }
            if (Input.GetKeyDown(KeyCode.R)) RebuildHints();

            if (Input.GetMouseButtonDown(0))
            {
                var world = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                var p = new float2(world.x, world.y);
                int hit = FindHit(p);
                _selected = hit;
                ApplyHintStyles(hit);
            }

            if (_ui == null) return;
            _ui.Begin();
            _ui.Line("Runtime sprite shape hints (primary use case)", new Color(0.22f, 0.50f, 0.36f), true);
            _ui.Line("Hints are runtime-only state; no persistence.");
            _ui.Space();
            _ui.Line($"Sprites: {_sprites.Count}  Hints visible: {_showHints}  Selected: {(_selected >= 0 ? _selected.ToString() : "none")}", new Color(0.35f, 0.45f, 0.40f));
            _ui.Line($"Store count: {_manager.Store.Count}", new Color(0.35f, 0.45f, 0.40f));
            _ui.Space();
            _ui.Line("Left click: select  H: toggle hints  R: rebuild  MMB/Wheel: camera", new Color(0.45f, 0.55f, 0.50f));
            _ui.Draw();
        }

        int FindHit(float2 p)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                var sr = _entries[i].Renderer;
                if (sr == null) continue;
                if (sr.bounds.Contains(new Vector3(p.x, p.y, sr.bounds.center.z))) return i;
            }
            return -1;
        }

        void ApplyHintStyles(int selected)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                var id = _entries[i].Id;
                if (i == selected)
                    _manager.Store.SetStyle(id, GizmoStyle.Stroke(new Color32(224, 150, 92, 255), 3.5f));
                else
                    _manager.Store.SetStyle(id, GizmoStyle.Stroke(new Color32(102, 148, 118, 220), 2f));
            }
        }

        void OnGUI() { }
    }
}
