namespace MUD.Modules.RuntimeGizmos2D
{
    public interface IGizmoRenderer
    {
        void Draw(GizmoStore store, in GizmoRenderContext context);
    }
}
