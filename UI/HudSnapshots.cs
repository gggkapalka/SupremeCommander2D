namespace SupremeCommander2D.UI
{
    public struct EconomySnapshot
    {
        public double MassStored;
        public double MassNet;
        public double EnergyStored;
        public double EnergyNet;
    }

    public struct SelectionSnapshot
    {
        public string Title;
        public int Count;
        public double Hp01;
    }

    public struct CameraSnapshot
    {
        public double NX;
        public double NY;
        public double NW;
        public double NH;
        public double Zoom;
    }

    public struct GameStatsSnapshot
    {
        public int ElapsedSeconds;
        public int Units;
        public int UnitCap;
        public string ActiveCommand;
    }
}
