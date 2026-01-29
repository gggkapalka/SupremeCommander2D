using SupremeCommander2D.Core;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media.Imaging;

namespace SupremeCommander2D.Render
{
    public sealed class DecalInstance
    {
        public BitmapSource Image;
        public Rect WorldRect;
        public double Opacity;
    }

    public sealed class DecalSystem
    {
        private readonly Dictionary<long, List<DecalInstance>> _bins = new Dictionary<long, List<DecalInstance>>();
        private readonly double _cellSize;

        public DecalSystem(double cellSize)
        {
            _cellSize = cellSize;
        }

        public void Clear() => _bins.Clear();

        public void Add(DecalInstance d)
        {
            int cx0 = (int)Math.Floor(d.WorldRect.Left / _cellSize);
            int cy0 = (int)Math.Floor(d.WorldRect.Top / _cellSize);
            int cx1 = (int)Math.Floor(d.WorldRect.Right / _cellSize);
            int cy1 = (int)Math.Floor(d.WorldRect.Bottom / _cellSize);

            for (int cy = cy0; cy <= cy1; cy++)
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    long key = Key(cx, cy);
                    if (!_bins.TryGetValue(key, out var list))
                    {
                        list = new List<DecalInstance>();
                        _bins[key] = list;
                    }
                    list.Add(d);
                }
        }

        public IEnumerable<DecalInstance> Query(Rect worldView)
        {
            int cx0 = (int)Math.Floor(worldView.Left / _cellSize);
            int cy0 = (int)Math.Floor(worldView.Top / _cellSize);
            int cx1 = (int)Math.Floor(worldView.Right / _cellSize);
            int cy1 = (int)Math.Floor(worldView.Bottom / _cellSize);

            for (int cy = cy0; cy <= cy1; cy++)
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    long key = Key(cx, cy);
                    if (_bins.TryGetValue(key, out var list))
                    {
                        for (int i = 0; i < list.Count; i++)
                            yield return list[i];
                    }
                }
        }

        private static long Key(int x, int y)
        {
            unchecked { return ((long)x << 32) ^ (uint)y; }
        }

        public static void Generate(WorldMap map, int seed, SpriteStore store, DecalSystem decals)
        {
            decals.Clear();

            var crack = store.LoadFromContent("Assets/Decals/crack.png");
            var gravel = store.LoadFromContent("Assets/Decals/gravelSpot.png");
            var ashes = store.LoadFromContent("Assets/Decals/ashes.png");
            var stones = store.LoadFromContent("Assets/Decals/smallStones.png");
            var funnel = store.LoadFromContent("Assets/Decals/explosionFunnel.png");
            var softSpot = store.LoadFromContent("Assets/Decals/decalSpot.png");

            var rnd = new Random(seed);

            double worldW = map.TilesX * (double)map.TileSize;
            double worldH = map.TilesY * (double)map.TileSize;

            // Большие мягкие пятна (редко)
            if (softSpot != null)
            {
                int count = (map.TilesX * map.TilesY) / 900;
                for (int i = 0; i < count; i++)
                {
                    double x = rnd.NextDouble() * worldW;
                    double y = rnd.NextDouble() * worldH;
                    if (IsWater(map, x, y)) continue;

                    double size = map.TileSize * (6.0 + rnd.NextDouble() * 10.0);
                    decals.Add(new DecalInstance
                    {
                        Image = softSpot,
                        WorldRect = new Rect(x - size * 0.5, y - size * 0.5, size, size),
                        Opacity = 0.18 + rnd.NextDouble() * 0.22
                    });
                }
            }

            if (gravel != null)
                Scatter(map, rnd, decals, gravel, densityDiv: 160, minTiles: 2.5, maxTiles: 6.0, minOp: 0.20, maxOp: 0.45);

            if (stones != null)
                Scatter(map, rnd, decals, stones, densityDiv: 130, minTiles: 1.8, maxTiles: 4.8, minOp: 0.16, maxOp: 0.38);

            // Трещины чаще на rock/dirt/mud
            if (crack != null)
                ScatterOnHardGround(map, rnd, decals, crack, densityDiv: 240, minTiles: 2.2, maxTiles: 5.2, minOp: 0.18, maxOp: 0.40);

            // Следы войны (редко)
            if (ashes != null)
                Scatter(map, rnd, decals, ashes, densityDiv: 900, minTiles: 2.5, maxTiles: 6.5, minOp: 0.18, maxOp: 0.33);

            if (funnel != null)
                Scatter(map, rnd, decals, funnel, densityDiv: 1500, minTiles: 2.0, maxTiles: 5.5, minOp: 0.90, maxOp: 1.00);
        }

        private static void Scatter(WorldMap map, Random rnd, DecalSystem decals, BitmapSource img,
            int densityDiv, double minTiles, double maxTiles, double minOp, double maxOp)
        {
            double worldW = map.TilesX * (double)map.TileSize;
            double worldH = map.TilesY * (double)map.TileSize;

            int count = (map.TilesX * map.TilesY) / densityDiv;

            for (int i = 0; i < count; i++)
            {
                double x = rnd.NextDouble() * worldW;
                double y = rnd.NextDouble() * worldH;

                if (IsWater(map, x, y)) continue;

                double tiles = minTiles + rnd.NextDouble() * (maxTiles - minTiles);
                double size = map.TileSize * tiles;

                decals.Add(new DecalInstance
                {
                    Image = img,
                    WorldRect = new Rect(x - size * 0.5, y - size * 0.5, size, size),
                    Opacity = minOp + rnd.NextDouble() * (maxOp - minOp)
                });
            }
        }

        private static void ScatterOnHardGround(WorldMap map, Random rnd, DecalSystem decals, BitmapSource img,
            int densityDiv, double minTiles, double maxTiles, double minOp, double maxOp)
        {
            double worldW = map.TilesX * (double)map.TileSize;
            double worldH = map.TilesY * (double)map.TileSize;

            int count = (map.TilesX * map.TilesY) / densityDiv;

            for (int i = 0; i < count; i++)
            {
                double x = rnd.NextDouble() * worldW;
                double y = rnd.NextDouble() * worldH;

                byte t = GetTileAtWorld(map, x, y);
                if (t == 0 || t == 1) continue; // вода

                // Песок/трава — реже, dirt/mud/rock — чаще
                if (t == 2 && rnd.NextDouble() < 0.80) continue;
                if (t == 3 && rnd.NextDouble() < 0.65) continue;

                double tiles = minTiles + rnd.NextDouble() * (maxTiles - minTiles);
                double size = map.TileSize * tiles;

                decals.Add(new DecalInstance
                {
                    Image = img,
                    WorldRect = new Rect(x - size * 0.5, y - size * 0.5, size, size),
                    Opacity = minOp + rnd.NextDouble() * (maxOp - minOp)
                });
            }
        }

        private static bool IsWater(WorldMap map, double wx, double wy)
        {
            byte t = GetTileAtWorld(map, wx, wy);
            return t == 0 || t == 1;
        }

        private static byte GetTileAtWorld(WorldMap map, double wx, double wy)
        {
            int tx = (int)(wx / map.TileSize);
            int ty = (int)(wy / map.TileSize);
            return map.GetTile(tx, ty);
        }
    }
}
