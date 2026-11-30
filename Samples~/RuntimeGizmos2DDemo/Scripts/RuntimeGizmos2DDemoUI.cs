using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace MUD.Modules.RuntimeGizmos2D.Samples
{
    public sealed class RuntimeGizmos2DDemoUI
    {
        readonly string _title;
        readonly Vector2 _size;
        readonly List<(string text, Color color, bool bold)> _lines = new List<(string, Color, bool)>(32);
        readonly StringBuilder _sb = new StringBuilder(512);

        Canvas _canvas;
        Text _titleText;
        Text _bodyText;

        public RuntimeGizmos2DDemoUI(string title, Vector2 size)
        {
            _title = title;
            _size = size;
        }

        public void Begin() => _lines.Clear();
        public void Line(string text, bool bold = false) => _lines.Add((text, new Color(0.20f, 0.28f, 0.24f, 1f), bold));
        public void Line(string text, Color color, bool bold = false) => _lines.Add((text, color, bold));
        public void Space() => _lines.Add((string.Empty, Color.clear, false));

        public void Draw()
        {
            EnsureCreated();
            if (_titleText != null) _titleText.text = _title;
            if (_bodyText == null) return;

            _sb.Clear();
            for (int i = 0; i < _lines.Count; i++)
            {
                var (text, color, bold) = _lines[i];
                if (string.IsNullOrEmpty(text)) { _sb.AppendLine(); continue; }
                string hex = ColorUtility.ToHtmlStringRGBA(color);
                if (bold) _sb.Append("<b>");
                _sb.Append("<color=#").Append(hex).Append('>').Append(text).Append("</color>");
                if (bold) _sb.Append("</b>");
                _sb.AppendLine();
            }
            _bodyText.text = _sb.ToString();
        }

        void EnsureCreated()
        {
            if (_canvas != null) return;

            var canvasGo = new GameObject("RuntimeGizmos2D_DemoUI");
            Object.DontDestroyOnLoad(canvasGo);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<GraphicRaycaster>();

            var panel = CreateRect("Panel", canvasGo.transform);
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = new Color(0.96f, 0.98f, 0.95f, 0.94f);
            panel.anchorMin = new Vector2(0f, 1f);
            panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 1f);
            panel.anchoredPosition = new Vector2(16f, -16f);
            panel.sizeDelta = _size;

            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.75f, 0.85f, 0.78f, 1f);
            outline.effectDistance = new Vector2(1f, -1f);

            _titleText = CreateText("Title", panel, 22, FontStyle.Bold, new Color(0.16f, 0.36f, 0.28f, 1f));
            var titleRect = _titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0f, 1f);
            titleRect.anchoredPosition = new Vector2(16f, -14f);
            titleRect.sizeDelta = new Vector2(-32f, 32f);

            _bodyText = CreateText("Body", panel, 16, FontStyle.Normal, new Color(0.20f, 0.28f, 0.24f, 1f));
            var bodyRect = _bodyText.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.pivot = new Vector2(0f, 1f);
            bodyRect.offsetMin = new Vector2(16f, 14f);
            bodyRect.offsetMax = new Vector2(-16f, -52f);
            _bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _bodyText.verticalOverflow = VerticalWrapMode.Overflow;
        }

        static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        static Text CreateText(string name, RectTransform parent, int fontSize, FontStyle style, Color color)
        {
            var rect = CreateRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAnchor.UpperLeft;
            text.supportRichText = true;
            return text;
        }
    }
}
