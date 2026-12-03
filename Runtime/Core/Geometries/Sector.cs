using System;
using Unity.Mathematics;

namespace MUD.Modules.RuntimeGizmos2D.Aline
{
    [Serializable]
    public struct Sector
    {
        public float2 Center;
        public float Radius;
        public float StartAngle; // radians
        public float SweepAngle; // radians
    }
}
