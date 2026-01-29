using System.Collections.Generic;

namespace SupremeCommander2D.UI
{
    public struct MinimapUnitDot
    {
        public double NX;
        public double NY;
        public int Team;
        public bool IsStructure;
    }

    public struct MinimapUnitsSnapshot
    {
        public List<MinimapUnitDot> Units;
    }
}
