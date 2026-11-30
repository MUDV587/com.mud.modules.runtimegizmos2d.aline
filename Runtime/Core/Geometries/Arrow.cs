using Unity.Mathematics;

namespace MUD.Modules.RuntimeGizmos2D
{
    public struct Arrow
    {
        public float2 Start;
        public float2 End;
        public float HeadLength; // pixels or world units depending on style space; <=0 uses default
        public float HeadWidth;  // <=0 uses default
    }
}
