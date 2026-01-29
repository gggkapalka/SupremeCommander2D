namespace SupremeCommander2D.Core
{
    public sealed class UnitStats
    {
        public UnitType Type { get; set; }

        public double MaxHp { get; set; }
        public double Radius { get; set; }

        public double MoveSpeed { get; set; }

        public double BuildRange { get; set; }
        public double BuildPower { get; set; }

        public bool IsStructure { get; set; }
        public bool CanBuild { get; set; }
        public bool IsFactory { get; set; }

        public double VisionRange { get; set; }

        public double WeaponRange { get; set; }
        public double DamagePerShot { get; set; }
        public double FireCooldown { get; set; }

        public double TurnRate { get; set; }
        public bool IsAir { get; set; }

        public int TechRequired { get; set; } = 1;

        public double BuildCostMass { get; set; }
        public double BuildCostEnergy { get; set; }
        public double BuildTime { get; set; }

        public double MassProduction { get; set; }
        public double EnergyProduction { get; set; }
    }
}
