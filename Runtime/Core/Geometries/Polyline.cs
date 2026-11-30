using System;

namespace MUD.Modules.RuntimeGizmos2D
{
    [Serializable]
    public struct Polyline
    {
        public VertexRange Vertices;
        public bool Closed;
    }
}
