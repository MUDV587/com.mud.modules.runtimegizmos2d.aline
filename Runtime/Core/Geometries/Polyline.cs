using System;

namespace MUD.Modules.RuntimeGizmos2D.Aline
{
    [Serializable]
    public struct Polyline
    {
        public VertexRange Vertices;
        public bool Closed;
    }
}
