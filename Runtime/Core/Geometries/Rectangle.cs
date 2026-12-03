using System;
using Unity.Mathematics;

namespace MUD.Modules.RuntimeGizmos2D.Aline
{
    [Serializable]
    public struct Rectangle
    {
        public float2 Center;
        public float2 Size;
        public float Rotation; // radians
    }
}
