using System;
using UnityEngine;

namespace MUD.Modules.RuntimeGizmos2D
{
    [Serializable]
    public struct GizmoStyle : IEquatable<GizmoStyle>
    {
        public GizmoRenderMode RenderMode;
        public Color32 FillColor;
        public Color32 StrokeColor;
        public float StrokeWidth;
        public GizmoStrokeSpace StrokeSpace;
        // Maps to ALINE PushLineWidth(..., automaticJoins). ALINE has no cap/join style enums.
        // Default false means automatic joins enabled (ALINE default). Set true to disable.
        public bool DisableAutomaticJoins;
        // Dash: DashLength <= 0 disables dashing. Units follow StrokeSpace semantics (pixels for Screen, world for World).
        public float DashLength;
        public float DashGap;
        public float DashOffset;

        public bool HasDash => DashLength > 0f && DashGap > 0f;

        public static GizmoStyle Stroke(Color32 color, float width = 1f, GizmoStrokeSpace space = GizmoStrokeSpace.Screen)
        {
            return new GizmoStyle
            {
                RenderMode = GizmoRenderMode.Stroke,
                FillColor = default,
                StrokeColor = color,
                StrokeWidth = width,
                StrokeSpace = space,
                DisableAutomaticJoins = false,
            };
        }

        public static GizmoStyle Fill(Color32 color)
        {
            return new GizmoStyle
            {
                RenderMode = GizmoRenderMode.Fill,
                FillColor = color,
                StrokeColor = default,
                StrokeWidth = 0f,
                StrokeSpace = GizmoStrokeSpace.Screen,
                DisableAutomaticJoins = false,
            };
        }

        public static GizmoStyle FillAndStroke(Color32 fill, Color32 stroke, float width = 1f, GizmoStrokeSpace space = GizmoStrokeSpace.Screen)
        {
            return new GizmoStyle
            {
                RenderMode = GizmoRenderMode.FillAndStroke,
                FillColor = fill,
                StrokeColor = stroke,
                StrokeWidth = width,
                StrokeSpace = space,
                DisableAutomaticJoins = false,
            };
        }

        public GizmoStyle WithDash(float dashLength, float gap, float offset = 0f)
        {
            var s = this;
            s.DashLength = dashLength;
            s.DashGap = gap;
            s.DashOffset = offset;
            return s;
        }

        public GizmoStyle WithAutomaticJoins(bool automaticJoins)
        {
            var s = this;
            s.DisableAutomaticJoins = !automaticJoins;
            return s;
        }

        public bool Equals(GizmoStyle other)
        {
            return RenderMode == other.RenderMode
                && FillColor.Equals(other.FillColor)
                && StrokeColor.Equals(other.StrokeColor)
                && StrokeWidth.Equals(other.StrokeWidth)
                && StrokeSpace == other.StrokeSpace
                && DisableAutomaticJoins == other.DisableAutomaticJoins
                && DashLength.Equals(other.DashLength)
                && DashGap.Equals(other.DashGap)
                && DashOffset.Equals(other.DashOffset);
        }

        public override bool Equals(object obj) => obj is GizmoStyle other && Equals(other);
        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)RenderMode;
                hash = (hash * 397) ^ FillColor.GetHashCode();
                hash = (hash * 397) ^ StrokeColor.GetHashCode();
                hash = (hash * 397) ^ StrokeWidth.GetHashCode();
                hash = (hash * 397) ^ (int)StrokeSpace;
                hash = (hash * 397) ^ (DisableAutomaticJoins ? 1 : 0);
                hash = (hash * 397) ^ DashLength.GetHashCode();
                hash = (hash * 397) ^ DashGap.GetHashCode();
                hash = (hash * 397) ^ DashOffset.GetHashCode();
                return hash;
            }
        }
    }
}
