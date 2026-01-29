using SupremeCommander2D.Core;
using System;
using System.Collections.Generic;

namespace SupremeCommander2D.Gameplay
{
    public sealed class EconomySystem
    {
        public sealed class TeamEco
        {
            public int Team;
            public double MassStored;
            public double EnergyStored;

            public double MassIncome;
            public double EnergyIncome;

            public double MassReq;
            public double EnergyReq;

            public double Stall01;

            public double MassSpent;
            public double EnergySpent;

            public double MassNet;
            public double EnergyNet;

            public double MassCap = 99999;
            public double EnergyCap = 999999;
        }

        readonly Dictionary<int, TeamEco> _teams = new Dictionary<int, TeamEco>();

        double _dt;

        public TeamEco Get(int team)
        {
            if (!_teams.TryGetValue(team, out var e))
            {
                e = new TeamEco { Team = team, MassStored = 0, EnergyStored = 0, Stall01 = 1.0 };
                _teams[team] = e;
            }
            return e;
        }

        public void AddMass(int team, double mass)
        {
            if (mass <= 0) return;
            var e = Get(team);
            e.MassStored = Clamp(e.MassStored + mass, 0, e.MassCap);
        }

        public void AddEnergy(int team, double energy)
        {
            if (energy <= 0) return;
            var e = Get(team);
            e.EnergyStored = Clamp(e.EnergyStored + energy, 0, e.EnergyCap);
        }

        public void SetStored(int team, double mass, double energy)
        {
            var e = Get(team);
            e.MassStored = mass;
            e.EnergyStored = energy;
        }

        public void Begin(double dt, List<Unit> units)
        {
            _dt = dt;
            foreach (var kv in _teams)
            {
                var e = kv.Value;
                e.MassIncome = 0;
                e.EnergyIncome = 0;
                e.MassReq = 0;
                e.EnergyReq = 0;
                e.Stall01 = 1.0;
                e.MassSpent = 0;
                e.EnergySpent = 0;
                e.MassNet = 0;
                e.EnergyNet = 0;
            }

            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (u.Hp <= 0) continue;
                if (u.UnderConstruction) continue;

                var e = Get(u.Team);
                e.MassIncome += u.Stats.MassProduction;
                e.EnergyIncome += u.Stats.EnergyProduction;
            }
        }

        public void AddRequest(int team, double massReq, double energyReq)
        {
            if (massReq < 0) massReq = 0;
            if (energyReq < 0) energyReq = 0;
            var e = Get(team);
            e.MassReq += massReq;
            e.EnergyReq += energyReq;
        }

        public void Resolve()
        {
            foreach (var kv in _teams)
            {
                var e = kv.Value;

                double massAvail = e.MassStored + e.MassIncome * _dt;
                double energyAvail = e.EnergyStored + e.EnergyIncome * _dt;

                double fm = 1.0;
                double fe = 1.0;

                if (e.MassReq > 1e-9)
                    fm = Clamp01(massAvail / e.MassReq);

                if (e.EnergyReq > 1e-9)
                    fe = Clamp01(energyAvail / e.EnergyReq);

                e.Stall01 = Math.Min(fm, fe);

                e.MassSpent = e.MassReq * e.Stall01;
                e.EnergySpent = e.EnergyReq * e.Stall01;
            }
        }

        public double GetStall(int team)
        {
            return Get(team).Stall01;
        }

        public void Commit()
        {
            foreach (var kv in _teams)
            {
                var e = kv.Value;

                e.MassStored = Clamp(e.MassStored + e.MassIncome * _dt - e.MassSpent, 0, e.MassCap);
                e.EnergyStored = Clamp(e.EnergyStored + e.EnergyIncome * _dt - e.EnergySpent, 0, e.EnergyCap);

                e.MassNet = e.MassIncome - (e.MassSpent / Math.Max(1e-9, _dt));
                e.EnergyNet = e.EnergyIncome - (e.EnergySpent / Math.Max(1e-9, _dt));
            }
        }

        static double Clamp01(double v)
        {
            if (v < 0) return 0;
            if (v > 1) return 1;
            return v;
        }

        static double Clamp(double v, double min, double max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
