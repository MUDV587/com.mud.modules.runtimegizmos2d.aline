using System;

namespace MUD.Modules.RuntimeGizmos2D.Aline
{
    [Serializable]
    public struct VertexRange
    {
        public int Start;
        public int Count;

        public bool IsValid => Start >= 0 && Count >= 0;
    }
}
