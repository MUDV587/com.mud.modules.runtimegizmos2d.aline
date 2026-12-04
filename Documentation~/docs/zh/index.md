# MUD RuntimeGizmos2D

`MUD.Modules.RuntimeGizmos2D` 是用于 Unity 精灵/地图编辑器的运行时 2D Gizmo/形状提示系统。仅运行时状态展示，无持久化，基于 ALINE 的薄封装渲染。

![Shape Gallery](../images/demo-shape-gallery.png)

## 特性

- 运行时 2D 形状提示：Circle、Ellipse、Rectangle、Triangle、Sector、Line、Polygon、Polyline、Arc、Capsule、Bezier、RoundedRectangle
- 稳定 `GizmoId` 的 Store，显式更新 API
- 屏幕像素/世界单位描边宽度、虚线支持、ALINE `automaticJoins`
- 相机裁剪与渲染诊断
- 可直接运行的示例场景

## 包信息

- **名称**: `com.mud.modules.runtimegizmos2d.aline`
- **Unity**: 2022.3 LTS+
- **依赖**: `com.arongranberg.aline`, `com.unity.mathematics`

## 相关包

- **[MUD.Modules.RuntimeGizmos2D.Shapes](https://github.com/MUDV587/com.mud.modules.runtimegizmos2d.shapes)** - 独立的 Shapes 后端实现，核心结构一致，并针对 Shapes 能力做了适配。
