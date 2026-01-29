using SupremeCommander2D.Core;
using System;
using System.Collections.Generic;

namespace SupremeCommander2D.Gameplay
{
    public sealed class ResourceSpots
    {
        readonly List<ResourceSpot> _spots = new List<ResourceSpot>();

        public IReadOnlyList<ResourceSpot> Spots => _spots;

        public static ResourceSpots Generate(WorldMap map, int seed, int count, int edgePadTiles, int minDistTiles)
        {
            var rs = new ResourceSpots();
            rs.GenerateInternal(map, seed, count, edgePadTiles, minDistTiles);
            return rs;
        }

        void GenerateInternal(WorldMap map, int seed, int count, int edgePadTiles, int minDistTiles)
        {
            _spots.Clear();

            int w = map.TilesX;
            int h = map.TilesY;
            int ts = map.TileSize;

            int pad = Math.Max(2, edgePadTiles);
            int minDist = Math.Max(3, minDistTiles);

            double minDistW = minDist * ts;

            var rnd = new Random(seed ^ 0x71A3E17);

            int tries = Math.Max(2000, count * 150);

            for (int k = 0; k < tries && _spots.Count < count; k++)
            {
                int tx = rnd.Next(pad, w - pad);
                int ty = rnd.Next(pad, h - pad);

                byte t = map.GetTile(tx, ty);
                if (t <= 1) continue;

                double x = (tx + 0.5) * ts;
                double y = (ty + 0.5) * ts;

                bool ok = true;
                for (int i = 0; i < _spots.Count; i++)
                {
                    double dx = _spots[i].X - x;
                    double dy = _spots[i].Y - y;
                    if (dx * dx + dy * dy < minDistW * minDistW)
                    {
                        ok = false;
                        break;
                    }
                }

                if (!ok) continue;

                double yield = 2.0;
                _spots.Add(new ResourceSpot { X = x, Y = y, Yield = yield });
            }

            if (_spots.Count == 0)
            {
                _spots.Add(new ResourceSpot { X = (w * 0.5 + 0.5) * ts, Y = (h * 0.5 + 0.5) * ts, Yield = 2.0 });
            }
        }

        public bool TrySnapToSpot(double x, double y, double snapRadius, out double sx, out double sy)
        {
            sx = 0;
            sy = 0;

            double bestD2 = snapRadius * snapRadius;
            int best = -1;

            for (int i = 0; i < _spots.Count; i++)
            {
                double dx = _spots[i].X - x;
                double dy = _spots[i].Y - y;
                double d2 = dx * dx + dy * dy;
                if (d2 <= bestD2)
                {
                    bestD2 = d2;
                    best = i;
                }
            }

            if (best < 0) return false;

            sx = _spots[best].X;
            sy = _spots[best].Y;
            return true;
        }

        public bool CanPlaceMex(double x, double y, List<Unit> units, double snapRadius, out double sx, out double sy)
        {
            if (!TrySnapToSpot(x, y, snapRadius, out sx, out sy))
                return false;

            double occR = snapRadius * 0.75;
            double occR2 = occR * occR;

            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (u.Hp <= 0) continue;
                if (u.UnderConstruction) continue;
                if (u.Type != UnitType.MexT1) continue;

                double dx = u.X - sx;
                double dy = u.Y - sy;
                if (dx * dx + dy * dy <= occR2)
                    return false;
            }

            return true;
        }
    }
}
