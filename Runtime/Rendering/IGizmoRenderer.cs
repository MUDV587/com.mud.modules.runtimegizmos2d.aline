using System;

namespace MUD.Modules.RuntimeGizmos2D
{
    public interface IGizmoRenderer : IDisposable
    {
        void Draw(GizmoStore store, in GizmoRenderContext context);
    }
}
