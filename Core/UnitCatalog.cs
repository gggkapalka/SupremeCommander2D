using System.Collections.Generic;

namespace SupremeCommander2D.Core
{
    public static class UnitCatalog
    {
        static readonly Dictionary<UnitType, UnitStats> _stats = new Dictionary<UnitType, UnitStats>
        {
            [UnitType.ACU] = new UnitStats
            {
                Type = UnitType.ACU,
                MaxHp = 10000,
                Radius = 20,
                MoveSpeed = 90,
                CanBuild = true,
                BuildRange = 180,
                BuildPower = 12,
                VisionRange = 420,
                WeaponRange = 260,
                DamagePerShot = 60,
                FireCooldown = 0.5,
                TurnRate = 720,
                EnergyProduction = -5.0,
            },

            [UnitType.EngineerT1] = new UnitStats
            {
                Type = UnitType.EngineerT1,
                MaxHp = 120,
                Radius = 12,
                MoveSpeed = 120,
                CanBuild = true,
                BuildRange = 160,
                BuildPower = 4,
                VisionRange = 240,
                TurnRate = 720,
                BuildCostMass = 25,
                BuildCostEnergy = 90,
                BuildTime = 3.5
            },

            [UnitType.MexT1] = new UnitStats
            {
                Type = UnitType.MexT1,
                MaxHp = 1000,
                Radius = 18,
                IsStructure = true,
                VisionRange = 90,
                EnergyProduction = -2.0,
                BuildCostMass = 36,
                BuildCostEnergy = 180,
                BuildTime = 6.0,
                MassProduction = 2.0
            },

            [UnitType.PGenT1] = new UnitStats
            {
                Type = UnitType.PGenT1,
                MaxHp = 900,
                Radius = 18,
                IsStructure = true,
                VisionRange = 90,
                BuildCostMass = 75,
                BuildCostEnergy = 300,
                BuildTime = 7.0,
                EnergyProduction = 14.0
            },

            [UnitType.LandFactoryT1] = new UnitStats
            {
                Type = UnitType.LandFactoryT1,
                MaxHp = 3500,
                Radius = 30,
                IsStructure = true,
                IsFactory = true,
                BuildPower = 10,
                VisionRange = 140,
                EnergyProduction = -18.0,
                BuildCostMass = 240,
                BuildCostEnergy = 900,
                BuildTime = 18.0
            },

            [UnitType.AirFactoryT1] = new UnitStats
            {
                Type = UnitType.AirFactoryT1,
                MaxHp = 3200,
                Radius = 30,
                IsStructure = true,
                IsFactory = true,
                BuildPower = 10,
                VisionRange = 140,
                EnergyProduction = -18.0,
                BuildCostMass = 260,
                BuildCostEnergy = 980,
                BuildTime = 18.0
            },

            [UnitType.RadarT1] = new UnitStats
            {
                Type = UnitType.RadarT1,
                MaxHp = 650,
                Radius = 18,
                IsStructure = true,
                VisionRange = 600,
                EnergyProduction = -8.0,
                BuildCostMass = 45,
                BuildCostEnergy = 240,
                BuildTime = 6.0
            },

            [UnitType.PointDefenseT1] = new UnitStats
            {
                Type = UnitType.PointDefenseT1,
                MaxHp = 1800,
                Radius = 18,
                IsStructure = true,
                VisionRange = 220,
                WeaponRange = 260,
                DamagePerShot = 45,
                FireCooldown = 0.25,
                EnergyProduction = -6.0,
                BuildCostMass = 120,
                BuildCostEnergy = 500,
                BuildTime = 10.0
            },

            [UnitType.AATurretT1] = new UnitStats
            {
                Type = UnitType.AATurretT1,
                MaxHp = 1600,
                Radius = 18,
                IsStructure = true,
                VisionRange = 220,
                WeaponRange = 320,
                DamagePerShot = 16,
                FireCooldown = 0.12,
                EnergyProduction = -6.0,
                BuildCostMass = 110,
                BuildCostEnergy = 520,
                BuildTime = 10.0
            },

            [UnitType.ScoutT1] = new UnitStats
            {
                Type = UnitType.ScoutT1,
                MaxHp = 60,
                Radius = 10,
                MoveSpeed = 180,
                VisionRange = 520,
                TurnRate = 900,
                BuildCostMass = 18,
                BuildCostEnergy = 60,
                BuildTime = 3.0
            },

            [UnitType.TankT1] = new UnitStats
            {
                Type = UnitType.TankT1,
                MaxHp = 300,
                Radius = 14,
                MoveSpeed = 120,
                VisionRange = 260,
                WeaponRange = 220,
                DamagePerShot = 22,
                FireCooldown = 0.5,
                TurnRate = 540,
                BuildCostMass = 36,
                BuildCostEnergy = 120,
                BuildTime = 4.0
            },

            [UnitType.MobileAAT1] = new UnitStats
            {
                Type = UnitType.MobileAAT1,
                MaxHp = 220,
                Radius = 14,
                MoveSpeed = 120,
                VisionRange = 260,
                WeaponRange = 300,
                DamagePerShot = 10,
                FireCooldown = 0.12,
                TurnRate = 540,
                BuildCostMass = 40,
                BuildCostEnergy = 140,
                BuildTime = 4.5
            },

            [UnitType.ArtilleryT1] = new UnitStats
            {
                Type = UnitType.ArtilleryT1,
                MaxHp = 160,
                Radius = 14,
                MoveSpeed = 105,
                VisionRange = 240,
                WeaponRange = 420,
                DamagePerShot = 55,
                FireCooldown = 2.2,
                TurnRate = 420,
                BuildCostMass = 55,
                BuildCostEnergy = 170,
                BuildTime = 6.0
            },


            [UnitType.TankT2] = new UnitStats
            {
                Type = UnitType.TankT2,
                MaxHp = 950,
                Radius = 15,
                MoveSpeed = 165,
                VisionRange = 160,
                WeaponRange = 420,
                DamagePerShot = 42,
                FireCooldown = 0.85,
                BuildCostMass = 180,
                BuildCostEnergy = 2600,
                BuildTime = 9.0,
                TechRequired = 2
            },

            [UnitType.MobileAAT2] = new UnitStats
            {
                Type = UnitType.MobileAAT2,
                MaxHp = 720,
                Radius = 15,
                MoveSpeed = 175,
                VisionRange = 180,
                WeaponRange = 540,
                DamagePerShot = 30,
                FireCooldown = 0.55,
                BuildCostMass = 160,
                BuildCostEnergy = 2400,
                BuildTime = 8.0,
                TechRequired = 2
            },

            [UnitType.InterceptorT1] = new UnitStats
            {
                Type = UnitType.InterceptorT1,
                MaxHp = 220,
                Radius = 12,
                MoveSpeed = 320,
                VisionRange = 420,
                WeaponRange = 260,
                DamagePerShot = 9,
                FireCooldown = 0.08,
                TurnRate = 1200,
                IsAir = true,
                BuildCostMass = 60,
                BuildCostEnergy = 240,
                BuildTime = 6.0
            },

            [UnitType.BomberT1] = new UnitStats
            {
                Type = UnitType.BomberT1,
                MaxHp = 280,
                Radius = 14,
                MoveSpeed = 260,
                VisionRange = 380,
                TurnRate = 900,
                IsAir = true,
                BuildCostMass = 85,
                BuildCostEnergy = 340,
                BuildTime = 8.0
            },
        };

        public static UnitStats Get(UnitType type) => _stats[type];

        public static bool TryGet(UnitType type, out UnitStats stats) => _stats.TryGetValue(type, out stats);
    }
}
