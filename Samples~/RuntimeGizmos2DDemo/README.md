# RuntimeGizmos2D Demos

Playable demo scenes for `MUD.Modules.RuntimeGizmos2D`, a runtime 2D shape-hint/overlay system for sprite/map editors (no persistence, ALINE-backed rendering).

## Import & Play

1. Import the **RuntimeGizmos2D Demos** sample from Unity Package Manager.
2. Open any scene under `Samples/RuntimeGizmos2DDemo/Scenes/`.
3. Press Play.

## Scenes

### 00_QuickStart
Minimal integration example:
- Add `RuntimeGizmos2DManager` to an orthographic camera
- Create basic shapes via `GizmoStore`
- Use `GizmoStyle.Stroke/Fill/FillAndStroke`

**Keys**: none (camera controls only)

### 01_ShapeGallery
Demonstrates built-in shape types and style features:
- Circle, Ellipse, Rectangle, RoundedRectangle, Triangle, Sector, Arc, Capsule, Bezier, Arrow, Line, Polygon, Polyline, Text
- Fill / Stroke / Fill+Stroke
- Dashed stroke, rotation, concave polygon

**Keys**: `F` toggle fill, `S` toggle stroke, `W` stroke width preset

### 02_SpriteHints
Demonstrates the primary use case: runtime sprite shape hints.
- Auto-creates SpriteRenderers and bounds hints
- Click selection
- Show/hide and rebuild hints

**Keys**: `H` toggle hints, `R` rebuild hints, Left click select

### 03_DynamicEditing
Demonstrates runtime editing and visibility/culling behavior.
- Move selected shape with mouse drag
- Toggle camera culling, layer visibility
- Delete selected shape, reset scene
- Uses `GizmoStore.HitTest`

**Keys**: Left drag move, `C` camera culling, `L` toggle layer 1 visibility, `Delete` remove selected, `Backspace` reset

## Camera Controls (all scenes)

- **MMB drag**: pan
- **Mouse wheel**: zoom
- **R**: reset camera view

## Notes

- Demos use old Input Manager APIs (`Input.mousePosition`, `Input.GetMouseButtonDown`, `Input.GetKeyDown`). If the project uses only New Input System, replace input calls.
- Scripts auto-configure required components at runtime for easy "import and play".
- RuntimeGizmos2D is runtime-only state display; nothing is persisted.
- In URP, ensure the active Renderer Asset includes `AlineURPRenderPassFeature`.
- Thin ALINE wrapper: stroke join/cap styles are limited to ALINE `automaticJoins` (`GizmoStyle.DisableAutomaticJoins`); HitTest/Query are best-effort convenience APIs.
