# MUD RuntimeGizmos2D

`MUD.Modules.RuntimeGizmos2D` is a runtime 2D gizmo/shape hint system for Unity sprite/map editors. It is runtime-only (no persistence) and uses a thin ALINE-backed renderer.

![Shape Gallery](images/demo-shape-gallery.png)

## Highlights

- Runtime 2D shape hints: Circle, Ellipse, Rectangle, Triangle, Sector, Line, Polygon, Polyline, Arc, Capsule, Bezier, RoundedRectangle
- Stable `GizmoId` store with explicit update APIs
- Screen-pixel or world-unit stroke width, dash support, ALINE `automaticJoins`
- Camera culling and render diagnostics
- Playable demo scenes

## Package

- **Name**: `com.mud.modules.runtimegizmos2d.aline`
- **Unity**: 2022.3 LTS+
- **Dependencies**: `com.arongranberg.aline`, `com.unity.mathematics`

## Related

- **[MUD.Modules.RuntimeGizmos2D.Shapes](https://github.com/MUDV587/com.mud.modules.runtimegizmos2d.shapes)** - Independent Shapes-backed implementation with the same core structure, adapted for Shapes capabilities.
