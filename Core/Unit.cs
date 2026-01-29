using System;
using System.Collections.Generic;

namespace SupremeCommander2D.Core
{
    public sealed class Unit
    {
        public int Id { get; }
        public UnitType Type { get; private set; }
        public UnitStats Stats { get; private set; }

        public int Team { get; set; }

        public double X { get; set; }
        public double Y { get; set; }

        public double Hp { get; set; }
        public bool Selected { get; set; }

        public bool HoldPosition { get; set; }


        public int TechLevel { get; set; } = 1;

        public bool IsUpgrading { get; set; }
        public int UpgradeToLevel { get; set; }
        public double UpgradeTime { get; set; }
        public double UpgradeCostMass { get; set; }
        public double UpgradeCostEnergy { get; set; }
        public double UpgradeProgress01 { get; set; }

        public bool HoldHasAnchor { get; set; }
        public double HoldAnchorX { get; set; }
        public double HoldAnchorY { get; set; }

        public double TargetX { get; set; }
        public double TargetY { get; set; }
        public bool HasMoveTarget { get; set; }

        public bool UnderConstruction { get; set; }
        public double BuildProgress01 { get; set; }

        public int BuildTargetId { get; set; }

        public readonly List<int> BuildQueueIds = new List<int>();

        public int RepairTargetId { get; set; }
        public int AssistFactoryId { get; set; }

        public readonly List<UnitType> Queue = new List<UnitType>();
        public UnitType ProducingType { get; set; }
        public bool IsProducing { get; set; }
        public double ProduceProgress01 { get; set; }

        public double RallyX { get; set; }
        public double RallyY { get; set; }

        public double FireCooldownLeft { get; set; }

        public bool HasAttackMoveGoal { get; set; }
        public double AttackMoveX { get; set; }
        public double AttackMoveY { get; set; }

        public int AggroTargetId { get; set; }
        public double AggroTimeLeft { get; set; }

        public bool HasOrderTarget { get; set; }
        public int OrderTargetId { get; set; }

        public Unit(int id, UnitType type, double x, double y, int team)
        {
            Id = id;
            Type = type;
            Stats = UnitCatalog.Get(type);

            Team = team;

            X = x;
            Y = y;

            Hp = Stats.MaxHp;

            HoldPosition = false;
            HoldHasAnchor = false;
            HoldAnchorX = x;
            HoldAnchorY = y;


            TargetX = x;
            TargetY = y;

            UnderConstruction = false;
            BuildProgress01 = 1.0;

            BuildTargetId = 0;

            RepairTargetId = 0;
            AssistFactoryId = 0;

            ProducingType = default(UnitType);
            IsProducing = false;
            ProduceProgress01 = 0.0;

            RallyX = x + 160;
            RallyY = y;

            FireCooldownLeft = 0.0;

            HasAttackMoveGoal = false;
            AttackMoveX = x;
            AttackMoveY = y;

            AggroTargetId = 0;
            AggroTimeLeft = 0.0;

            HasOrderTarget = false;
            OrderTargetId = 0;
        }

        public void ChangeType(UnitType newType)
        {
            if (Type == newType) return;

            double oldMax = Stats != null ? Stats.MaxHp : 1.0;
            double hp01 = oldMax > 0 ? (Hp / oldMax) : 1.0;

            Type = newType;
            Stats = UnitCatalog.Get(newType);

            double newMax = Stats != null ? Stats.MaxHp : oldMax;
            if (newMax <= 0) newMax = oldMax;

            Hp = newMax * hp01;
            if (Hp > newMax) Hp = newMax;
            if (Hp < 1) Hp = 1;

            if (Stats.IsStructure)
            {
                ClearMoveTarget();
                ClearAttackMove();
                ClearOrderTarget();
            }
        }

        public void SetMoveTarget(double x, double y)
        {
            TargetX = x;
            TargetY = y;
            HasMoveTarget = true;
        }

        public void ClearMoveTarget()
        {
            HasMoveTarget = false;
        }

        public void SetAttackMoveGoal(double x, double y)
        {
            HasAttackMoveGoal = true;
            AttackMoveX = x;
            AttackMoveY = y;
            SetMoveTarget(x, y);
        }

        public void ClearAttackMove()
        {
            HasAttackMoveGoal = false;
        }

        public void SetOrderTarget(int targetId)
        {
            HasOrderTarget = true;
            OrderTargetId = targetId;
        }

        public void ClearOrderTarget()
        {
            HasOrderTarget = false;
            OrderTargetId = 0;
        }

        public void TickMove(double dt)
        {
            if (Stats.IsStructure) return;
            if (!HasMoveTarget) return;
            if (Stats.MoveSpeed <= 0) return;

            double dx = TargetX - X;
            double dy = TargetY - Y;

            double d2 = dx * dx + dy * dy;
            if (d2 <= 1.0)
            {
                X = TargetX;
                Y = TargetY;
                HasMoveTarget = false;
                return;
            }

            double d = Math.Sqrt(d2);
            double step = Stats.MoveSpeed * dt;

            if (step >= d)
            {
                X = TargetX;
                Y = TargetY;
                HasMoveTarget = false;
                return;
            }

            double nx = dx / d;
            double ny = dy / d;

            X += nx * step;
            Y += ny * step;
        }
    }
}