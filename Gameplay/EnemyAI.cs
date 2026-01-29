using SupremeCommander2D.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SupremeCommander2D.Gameplay
{
    public sealed class EnemyAI
    {
        readonly WorldMap _map;
        readonly Func<List<Unit>> _units;
        readonly Func<int, Unit> _byId;
        readonly Func<UnitType, double, double, int, Unit> _spawn;
        readonly Func<UnitType, double, double, int, Unit> _spawnConstruction;

        readonly int _enemyTeam;
        readonly int _playerTeam;
        readonly int[] _targetTeams;
        int _focusTeam;
        readonly Random _rng;

        readonly Func<ResourceSpots> _spots;

        double _baseX;
        double _baseY;
        double _rallyX;
        double _rallyY;

        double _thinkAcc;
        double _scoutAcc;
        double _waveAcc;

        double _focusAcc;
        double _raidAcc;

        double _warmupAcc;
        readonly List<Unit> _u = new List<Unit>(2048);
        readonly Dictionary<UnitType, int> _counts = new Dictionary<UnitType, int>(64);
        readonly HashSet<long> _mexSpotKeys = new HashSet<long>();

        double _lastPlayerX;
        double _lastPlayerY;

        int _prodCounter;
        int _waveSize = 14;

        public EnemyAI(
            WorldMap map,
            int enemyTeam,
            int playerTeam,
            double baseX,
            double baseY,
            Func<List<Unit>> units,
            Func<int, Unit> byId,
            Func<UnitType, double, double, int, Unit> spawn,
            Func<UnitType, double, double, int, Unit> spawnConstruction)
            : this(map, enemyTeam, playerTeam, baseX, baseY, units, byId, spawn, spawnConstruction, null, new[] { playerTeam })
        {
        }

        public EnemyAI(
            WorldMap map,
            int enemyTeam,
            int playerTeam,
            double baseX,
            double baseY,
            Func<List<Unit>> units,
            Func<int, Unit> byId,
            Func<UnitType, double, double, int, Unit> spawn,
            Func<UnitType, double, double, int, Unit> spawnConstruction,
            Func<ResourceSpots> spots,
            int[] targetTeams)
        {
            _map = map;
            _enemyTeam = enemyTeam;
            _playerTeam = playerTeam;
            _targetTeams = (targetTeams != null && targetTeams.Length > 0) ? targetTeams : new[] { playerTeam };
            _focusTeam = _targetTeams[0];
            _rng = new Random(enemyTeam * 10007 + playerTeam * 31 + (int)(baseX + baseY));

            _spots = spots;

            _units = units;
            _byId = byId;
            _spawn = spawn;
            _spawnConstruction = spawnConstruction;

            SetBase(baseX, baseY);
            _lastPlayerX = baseX;
            _lastPlayerY = baseY;
        }

        public void SetBase(double baseX, double baseY)
        {
            _baseX = baseX;
            _baseY = baseY;
            _rallyX = baseX - _map.TileSize * 10;
            _rallyY = baseY + _map.TileSize * 6;
        }

        void RefreshUnitCache()
        {
            _u.Clear();
            foreach (var uu in _units())
            {
                if (uu != null && uu.Hp > 0) _u.Add(uu);
            }

            _counts.Clear();
            for (int i = 0; i < _u.Count; i++)
            {
                var t = _u[i].Type;
                if (_counts.TryGetValue(t, out int c)) _counts[t] = c + 1;
                else _counts[t] = 1;
            }

            _mexSpotKeys.Clear();
            for (int i = 0; i < _u.Count; i++)
            {
                var uu = _u[i];
                if (uu.Team != _enemyTeam) continue;
                if (uu.UnderConstruction) continue;
                if (uu.Type != UnitType.MexT1) continue;
                _mexSpotKeys.Add(SpotKeyFromWorld(uu.X, uu.Y));
            }
        }

        int Count(UnitType t)
        {
            return _counts.TryGetValue(t, out int c) ? c : 0;
        }

        long SpotKeyFromWorld(double x, double y)
        {
            int ts = _map.TileSize;
            int tx = (int)Math.Floor(x / ts);
            int ty = (int)Math.Floor(y / ts);
            return ((long)tx << 32) ^ (uint)ty;
        }

        public void Tick(double dt)
        {
            _warmupAcc += dt;
            if (_warmupAcc < 1.25) return;

            _thinkAcc += dt;
            _scoutAcc += dt;
            _waveAcc += dt;
            _focusAcc += dt;
            _raidAcc += dt;

            bool doWork = _thinkAcc >= 1.0 || _scoutAcc >= 26.0 || _waveAcc >= 30.0 || _raidAcc >= 36.0 || (_targetTeams.Length > 1 && _focusAcc >= 8.0);
            if (!doWork) return;

            RefreshUnitCache();

            if (_targetTeams.Length > 1 && _focusAcc >= 8.0)
            {
                _focusAcc = 0;
                double p = 0.25;
                if (_waveSize >= 24) p = 0.18;
                if (_rng.NextDouble() < p)
                    _focusTeam = _targetTeams[_rng.Next(_targetTeams.Length)];
                else
                    _focusTeam = _targetTeams[0];
            }

            Unit pAcu = null;
            for (int i = 0; i < _u.Count; i++)
            {
                var uu = _u[i];
                if (uu.Team == _focusTeam && uu.Type == UnitType.ACU)
                {
                    pAcu = uu;
                    break;
                }
            }
            if (pAcu != null)
            {
                _lastPlayerX = pAcu.X;
                _lastPlayerY = pAcu.Y;
            }

            if (_thinkAcc >= 1.0)
            {
                _thinkAcc = 0;
                EnsureBaseCore();

                TryUpgradeFactory();
                EnsureEconomy();
                EnsureProduction();
                DefensiveResponse();
                RetreatDamaged();
            }

            if (_scoutAcc >= 26.0)
            {
                _scoutAcc = 0;
                ScoutLogic();
            }

            if (_waveAcc >= 30.0)
            {
                _waveAcc = 0;
                LaunchWaveLogic();
            }

            if (_raidAcc >= 36.0)
            {
                _raidAcc = 0;
                RaidLogic();
            }
        }

        void EnsureBaseCore()
        {
            var builder = GetBuilder();
            if (builder == null) return;
            if (builder.BuildTargetId != 0) return;

            if (!Has(UnitType.LandFactoryT1))
            {
                TryBuild(builder, UnitType.LandFactoryT1, _baseX - _map.TileSize * 6.0, _baseY + _map.TileSize * 1.0);
                return;
            }

            if (!Has(UnitType.RadarT1))
            {
                TryBuild(builder, UnitType.RadarT1, _baseX - _map.TileSize * 3.0, _baseY - _map.TileSize * 2.0);
                return;
            }

            if (!Has(UnitType.PointDefenseT1))
            {
                TryBuild(builder, UnitType.PointDefenseT1, _baseX - _map.TileSize * 2.0, _baseY + _map.TileSize * 4.0);
                return;
            }

            if (!Has(UnitType.AATurretT1))
            {
                TryBuild(builder, UnitType.AATurretT1, _baseX - _map.TileSize * 4.0, _baseY + _map.TileSize * 3.0);
                return;
            }
        }

        void EnsureEconomy()
        {
            var builder = GetBuilder();
            if (builder == null) return;
            if (builder.BuildTargetId != 0) return;

            int mex = Count(UnitType.MexT1);
            int pgen = Count(UnitType.PGenT1);

            if (mex < 7)
            {
                if (TryBuildMexOnSpot(builder, _baseX, _baseY, _map.TileSize * 120))
                    return;

                var p = FindLandNear(_baseX - _map.TileSize * 2, _baseY + _map.TileSize * 2, 11);
                TryBuild(builder, UnitType.MexT1, p.x, p.y);
                return;
            }

            if (pgen < 6)
            {
                var p = FindLandNear(_baseX - _map.TileSize * 5, _baseY - _map.TileSize * 1, 10);
                TryBuild(builder, UnitType.PGenT1, p.x, p.y);
                return;
            }
        }

        void EnsureProduction()
        {
            Unit fac = null;
            for (int i = 0; i < _u.Count; i++)
            {
                var uu = _u[i];
                if (uu.Team == _enemyTeam && !uu.UnderConstruction && uu.Type == UnitType.LandFactoryT1)
                {
                    fac = uu;
                    break;
                }
            }
            if (fac == null) return;

            fac.RallyX = _rallyX;
            fac.RallyY = _rallyY;

            if (fac.IsProducing) return;

            int tanks = Count(UnitType.TankT1);
            int aa = Count(UnitType.MobileAAT1);
            int art = Count(UnitType.ArtilleryT1);
            int scouts = Count(UnitType.ScoutT1);

            UnitType next;

            if (scouts < 2) next = UnitType.ScoutT1;
            else if (tanks < 10) next = UnitType.TankT1;
            else if (aa * 4 < tanks) next = UnitType.MobileAAT1;
            else if (art * 6 < tanks) next = UnitType.ArtilleryT1;
            else
            {
                _prodCounter++;
                next = (_prodCounter % 4 == 0) ? UnitType.ArtilleryT1 : UnitType.TankT1;
            }

            fac.ProducingType = next;
            fac.IsProducing = true;
            fac.ProduceProgress01 = 0.0;
        }

        void DefensiveResponse()
        {
            double defenseR = _map.TileSize * 14;
            double r2 = defenseR * defenseR;

            var intr = _units()
                .Where(u => u.Team == _focusTeam && u.Hp > 0 && !u.UnderConstruction && Dist2(u.X, u.Y, _baseX, _baseY) <= r2)
                .OrderBy(u => Dist2(u.X, u.Y, _baseX, _baseY))
                .FirstOrDefault();

            if (intr == null) return;

            for (int i = 0; i < _u.Count; i++)
            {
                var u = _u[i];
                if (u.Team != _enemyTeam) continue;
                if (u.Hp <= 0) continue;
                if (u.UnderConstruction) continue;
                if (u.Stats.IsStructure) continue;
                if (u.Type == UnitType.ScoutT1) continue;

                u.ClearOrderTarget();
                u.SetAttackMoveGoal(intr.X, intr.Y);
            }
        }

        void RetreatDamaged()
        {
            for (int i = 0; i < _u.Count; i++)
            {
                var u = _u[i];
                if (u.Team != _enemyTeam) continue;
                if (u.Hp <= 0) continue;
                if (u.UnderConstruction) continue;
                if (u.Stats.IsStructure) continue;

                double hp01 = u.Hp / u.Stats.MaxHp;
                if (hp01 < 0.25)
                    u.SetMoveTarget(_baseX, _baseY);
            }
        }

        void ScoutLogic()
        {
            Unit scout = null;
            for (int i = 0; i < _u.Count; i++)
            {
                var uu = _u[i];
                if (uu.Team == _enemyTeam && !uu.UnderConstruction && uu.Type == UnitType.ScoutT1)
                {
                    scout = uu;
                    break;
                }
            }
            if (scout == null) return;

            double jitter = _map.TileSize * 10;
            double tx = _lastPlayerX + Rand(-jitter, jitter);
            double ty = _lastPlayerY + Rand(-jitter, jitter);

            var p = SnapToLand(tx, ty);
            scout.SetMoveTarget(p.x, p.y);
        }

        void TryUpgradeFactory()
        {
            for (int i = 0; i < _u.Count; i++)
            {
                var f = _u[i];
                if (f.Team != _enemyTeam) continue;
                if (f.Hp <= 0) continue;
                if (f.UnderConstruction) continue;
                if (f.Type != UnitType.LandFactoryT1) continue;
                if (f.TechLevel >= 2) return;
                if (f.IsUpgrading) return;

                int mex = Count(UnitType.MexT1);
                int pgen = Count(UnitType.PGenT1);
                if (mex < 6 || pgen < 3) return;

                f.Queue.Clear();
                f.IsProducing = false;
                f.ProduceProgress01 = 0.0;

                f.IsUpgrading = true;
                f.UpgradeToLevel = 2;
                f.UpgradeTime = 38.0;
                f.UpgradeCostMass = 520.0;
                f.UpgradeCostEnergy = 6800.0;
                f.UpgradeProgress01 = 0.0;
                return;
            }
        }

        void LaunchWaveLogic()
        {
            var mobiles = _units()
                .Where(u => u.Team == _enemyTeam && u.Hp > 0 && !u.UnderConstruction && !u.Stats.IsStructure && u.Type != UnitType.ScoutT1)
                .ToList();

            if (mobiles.Count < _waveSize) return;

            double rr = _map.TileSize * 18;
            double rr2 = rr * rr;

            var atRally = mobiles
                .Where(u => Dist2(u.X, u.Y, _rallyX, _rallyY) <= rr2)
                .ToList();

            if (atRally.Count < _waveSize)
            {
                foreach (var u in mobiles)
                {
                    if (u.HasOrderTarget) continue;
                    if (u.HasMoveTarget) continue;
                    if (u.HasAttackMoveGoal) continue;
                    u.SetMoveTarget(_rallyX, _rallyY);
                }
                return;
            }

            var target = SnapToLand(_lastPlayerX, _lastPlayerY);

            foreach (var u in atRally.Take(_waveSize))
            {
                u.ClearOrderTarget();
                u.SetAttackMoveGoal(target.x, target.y);
            }

            _waveSize = Math.Min(34, _waveSize + 2);
        }

        int TotalAiMobileCount()
        {
            int c = 0;
            for (int i = 0; i < _u.Count; i++)
            {
                var u = _u[i];
                if (u.Hp <= 0) continue;
                if (u.UnderConstruction) continue;
                if (u.Team == _playerTeam) continue;
                if (u.Stats.IsStructure) continue;
                c++;
            }
            return c;
        }

        bool TryBuildMexOnSpot(Unit builder, double cx, double cy, double maxRadiusWorld)
        {
            var spots = _spots != null ? _spots() : null;
            if (spots == null) return false;

            double bestD2 = double.MaxValue;
            double bx = 0;
            double by = 0;

            double r2 = maxRadiusWorld * maxRadiusWorld;
            double occ = _map.TileSize * 2.0;
            double occ2 = occ * occ;

            var list = spots.Spots;
            for (int i = 0; i < list.Count; i++)
            {
                double sx = list[i].X;
                double sy = list[i].Y;

                double dx0 = sx - cx;
                double dy0 = sy - cy;
                double d20 = dx0 * dx0 + dy0 * dy0;
                if (d20 > r2) continue;

                bool occupied = false;
                for (int j = 0; j < _u.Count; j++)
                {
                    var u = _u[j];
                    if (u.Hp <= 0) continue;
                    if (u.Type != UnitType.MexT1) continue;
                    double dx = u.X - sx;
                    double dy = u.Y - sy;
                    if (dx * dx + dy * dy <= occ2)
                    {
                        occupied = true;
                        break;
                    }
                }

                if (occupied) continue;
                if (!CanPlace(sx, sy, UnitType.MexT1)) continue;

                if (d20 < bestD2)
                {
                    bestD2 = d20;
                    bx = sx;
                    by = sy;
                }
            }

            if (bestD2 == double.MaxValue) return false;

            TryBuildExact(builder, UnitType.MexT1, bx, by);
            return true;
        }

        void RaidLogic()
        {
            var mobiles = _units()
                .Where(u => u.Team == _enemyTeam && u.Hp > 0 && !u.UnderConstruction && !u.Stats.IsStructure)
                .ToList();

            if (mobiles.Count < 8) return;

            var targetMex = FindTargetMex();
            double tx = targetMex != null ? targetMex.X : _lastPlayerX;
            double ty = targetMex != null ? targetMex.Y : _lastPlayerY;

            var tgt = SnapToLand(tx, ty);

            int want = Math.Min(10, Math.Max(6, _waveSize / 3));
            int sent = 0;

            foreach (var u in mobiles)
            {
                if (u.Type == UnitType.ScoutT1) continue;
                if (u.HasOrderTarget || u.HasMoveTarget || u.HasAttackMoveGoal) continue;

                u.ClearOrderTarget();
                u.SetAttackMoveGoal(tgt.x, tgt.y);

                sent++;
                if (sent >= want) break;
            }

            if (sent == 0)
            {
                var any = mobiles.FirstOrDefault(u => u.Type != UnitType.ScoutT1);
                if (any != null)
                    any.SetAttackMoveGoal(tgt.x, tgt.y);
            }
        }

        Unit FindTargetMex()
        {
            Unit best = null;
            double bestD2 = double.MaxValue;

            for (int i = 0; i < _u.Count; i++)
            {
                var u = _u[i];
                if (u.Hp <= 0) continue;
                if (u.UnderConstruction) continue;
                if (u.Team != _focusTeam) continue;
                if (u.Type != UnitType.MexT1) continue;

                double d2 = Dist2(u.X, u.Y, _baseX, _baseY);
                if (d2 < bestD2)
                {
                    bestD2 = d2;
                    best = u;
                }
            }

            return best;
        }

        void TryBuildExact(Unit builder, UnitType type, double x, double y)
        {
            var p = SnapToTileCenter(x, y);
            if (!CanPlace(p.x, p.y, type)) return;

            var site = _spawnConstruction(type, p.x, p.y, _enemyTeam);
            builder.BuildTargetId = site.Id;
            builder.SetMoveTarget(site.X, site.Y);
        }

        (double x, double y) SnapToTileCenter(double x, double y)
        {
            int ts = _map.TileSize;

            int tx = (int)Math.Floor(x / ts);
            int ty = (int)Math.Floor(y / ts);

            if (tx < 0) tx = 0;
            if (ty < 0) ty = 0;
            if (tx >= _map.TilesX) tx = _map.TilesX - 1;
            if (ty >= _map.TilesY) ty = _map.TilesY - 1;

            return (tx * ts + ts * 0.5, ty * ts + ts * 0.5);
        }

        Unit GetBuilder()
        {
            for (int i = 0; i < _u.Count; i++)
            {
                var u = _u[i];
                if (u.Team == _enemyTeam && !u.UnderConstruction && u.Type == UnitType.EngineerT1) return u;
            }

            for (int i = 0; i < _u.Count; i++)
            {
                var u = _u[i];
                if (u.Team == _enemyTeam && !u.UnderConstruction && u.Type == UnitType.ACU) return u;
            }

            return null;
        }

        void TryBuild(Unit builder, UnitType type, double x, double y)
        {
            var p0 = SnapToLand(x, y);
            var p = SnapToTileCenter(p0.x, p0.y);
            if (!CanPlace(p.x, p.y, type)) return;

            var site = _spawnConstruction(type, p.x, p.y, _enemyTeam);
            builder.BuildTargetId = site.Id;
            builder.SetMoveTarget(site.X, site.Y);
        }

        bool CanPlace(double x, double y, UnitType type)
        {
            var s = UnitCatalog.Get(type);

            double worldW = _map.TilesX * _map.TileSize;
            double worldH = _map.TilesY * _map.TileSize;

            double border = _map.TileSize;

            double minX = border + s.Radius;
            double minY = border + s.Radius;
            double maxX = worldW - border - s.Radius;
            double maxY = worldH - border - s.Radius;

            if (x < minX || y < minY || x > maxX || y > maxY) return false;
            if (IsWaterWorld(x, y)) return false;

            double rr = s.Radius + 22;

            for (int i = 0; i < _u.Count; i++)
            {
                var u = _u[i];
                if (u.Hp <= 0) continue;
                double dx = u.X - x;
                double dy = u.Y - y;
                double r = u.Stats.Radius + rr;
                if (dx * dx + dy * dy < r * r) return false;
            }

            return true;
        }

        (double x, double y) FindLandNear(double cx, double cy, int radiusTiles)
        {
            double step = _map.TileSize * 2.0;

            for (int r = 1; r <= radiusTiles; r++)
            {
                double rr = r * step;
                for (int i = 0; i < 24; i++)
                {
                    double a = i * (Math.PI * 2.0 / 24.0);
                    double x = cx + Math.Cos(a) * rr;
                    double y = cy + Math.Sin(a) * rr;
                    var p = SnapToLand(x, y);
                    if (!IsWaterWorld(p.x, p.y)) return p;
                }
            }

            return SnapToLand(cx, cy);
        }

        (double x, double y) SnapToLand(double x, double y)
        {
            double worldW = _map.TilesX * _map.TileSize;
            double worldH = _map.TilesY * _map.TileSize;

            double border = _map.TileSize;

            x = Clamp(x, border, worldW - border);
            y = Clamp(y, border, worldH - border);

            if (!IsWaterWorld(x, y)) return (x, y);

            double step = _map.TileSize;

            for (int r = 1; r <= 18; r++)
            {
                double rr = r * step;
                for (int k = 0; k < 16; k++)
                {
                    double a = (k / 16.0) * Math.PI * 2.0;
                    double nx = x + Math.Cos(a) * rr;
                    double ny = y + Math.Sin(a) * rr;
                    if (nx < 0 || ny < 0 || nx > worldW || ny > worldH) continue;
                    if (!IsWaterWorld(nx, ny)) return (nx, ny);
                }
            }

            return (x, y);
        }

        bool IsWaterWorld(double wx, double wy)
        {
            int tx = (int)(wx / _map.TileSize);
            int ty = (int)(wy / _map.TileSize);

            if (tx < 0) tx = 0;
            if (ty < 0) ty = 0;
            if (tx >= _map.TilesX) tx = _map.TilesX - 1;
            if (ty >= _map.TilesY) ty = _map.TilesY - 1;

            byte t = _map.GetTile(tx, ty);
            return t == 0 || t == 1;
        }

        bool Has(UnitType type)
        {
            return Count(type) > 0;
        }

        static double Dist2(double ax, double ay, double bx, double by)
        {
            double dx = ax - bx;
            double dy = ay - by;
            return dx * dx + dy * dy;
        }

        static double Clamp(double v, double a, double b)
        {
            if (v < a) return a;
            if (v > b) return b;
            return v;
        }

        double Rand(double a, double b)
        {
            unchecked
            {
                _seed = _seed * 1103515245 + 12345;
                double t = ((_seed >> 8) & 0x00FFFFFF) / (double)0x01000000;
                return a + (b - a) * t;
            }
        }

        int _seed = 1337;
    }
}
