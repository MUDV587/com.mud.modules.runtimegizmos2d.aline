# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0] - 2026-11-30

### Added

- Initial release of `MUD.Modules.RuntimeGizmos2D`.
- `GizmoStore` runtime-only shape store with stable `GizmoId`, typed geometry storage, bounds, visibility/layer/order, and best-effort `HitTest/Query`.
- Shape types: Circle, Ellipse, Rectangle, Triangle, Sector, Line, Polygon, Polyline, Arc, Capsule, Bezier, RoundedRectangle.
- `GizmoStyle` with Fill/Stroke/FillAndStroke, Screen/World stroke space, ALINE `automaticJoins` mapping (`DisableAutomaticJoins`), and dash support (length/gap, ALINE native dashed rendering).
- `AlineGizmoRenderer` thin ALINE-backed renderer with screen-pixel stroke width, view culling, draw-order sorting, render diagnostics, and native buffer reuse.
- `RuntimeGizmos2DManager` MonoBehaviour for easy runtime integration, camera culling, and screen hit testing.
- `RuntimeGizmos2D Aline Demos` sample: single consolidated scene with feature pages (Quick Start, Shape Gallery, Sprite Hints, Dynamic Editing).

### Changed

- Package renamed to `com.mud.modules.runtimegizmos2d.aline`; namespace moved to `MUD.Modules.RuntimeGizmos2D.Aline`. This is a breaking rename to make room for an independent Shapes-backed package.
- Dashed strokes use ALINE native `DashedLine/DashedPolyline`; `GizmoStyle` dash API is `WithDash(length, gap)` / `SetDash(id, length, gap)`.
- `IGizmoRenderer` implements `IDisposable`; `AlineGizmoRenderer` disposes native buffers and `RuntimeGizmos2DManager` disposes its renderer on destroy.
- Capsule stroke-only solid paths skip unnecessary point sampling.

### Notes

- Runtime-only: no persistence/serialization.
- Thin ALINE wrapper: join/cap styles are limited to ALINE `automaticJoins`; no custom cap/join geometry.
- URP requires `AlineURPRenderPassFeature` on the active Renderer Asset for Game View runtime drawing.
