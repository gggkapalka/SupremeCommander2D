using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media.Imaging;

namespace SupremeCommander2D.Core
{
    public static class MapGenerator
    {
        public static WorldMap Generate(MapConfig cfg)
        {
            int w = cfg.TilesX;
            int h = cfg.TilesY;
            int ts = cfg.TileSize;

            var tiles = new byte[w * h];

            double sandHeight = 0.34;
            double rockThreshold = 0.64;
            double grassBias = 0.44;
            double mudWetThreshold = 0.93;

            double heightF1 = 0.00018;
            double heightF2 = 0.00055;

            double rockF = 0.00022;
            double fertF = 0.00020;
            double wetF = 0.00035;

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double wx = (x + 0.5) * ts;
                    double wy = (y + 0.5) * ts;

                    double h1 = FractalNoise(wx * heightF1, wy * heightF1, cfg.Seed + 10, 5);
                    double h2 = FractalNoise(wx * heightF2, wy * heightF2, cfg.Seed + 20, 3);
                    double height = Clamp01(0.78 * h1 + 0.22 * h2);

                    if (height < sandHeight)
                    {
                        tiles[y * w + x] = 2;
                        continue;
                    }

                    double rockN = FractalNoise(wx * rockF, wy * rockF, cfg.Seed + 777, 5);
                    double fert = FractalNoise(wx * fertF, wy * fertF, cfg.Seed + 5000, 4);
                    double wet = FractalNoise(wx * wetF, wy * wetF, cfg.Seed + 9000, 2);

                    double rockyScore = Clamp01(0.62 * rockN + 0.38 * height);

                    if (rockyScore > rockThreshold)
                    {
                        tiles[y * w + x] = 6;
                        continue;
                    }

                    double grassScore =
                        fert
                        - 0.32 * Clamp01((height - 0.60) / 0.40)
                        - 0.22 * rockN
                        + 0.06;

                    byte t = (grassScore > grassBias) ? (byte)3 : (byte)4;

                    if (t == 4 && wet > mudWetThreshold && height < 0.62)
                    {
                        double p = (wet - mudWetThreshold) / (1.0 - mudWetThreshold);
                        p *= 0.22;
                        double rr = Hash01(x, y, cfg.Seed + 123456);
                        if (rr < p) t = 5;
                    }

                    tiles[y * w + x] = t;
                }

            SmoothMajority(tiles, w, h, 2);
            return new WorldMap(w, h, ts, tiles);

        }

        public static WorldMap GenerateFromBlueprint(MapConfig cfg, string blueprintRelativePath)
        {
            int w = cfg.TilesX;
            int h = cfg.TilesY;
            int ts = cfg.TileSize;

            string full = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, blueprintRelativePath);
            var (bw, bh, bpix) = LoadBgra32(full);

            int[] xMap = new int[w];
            int[] yMap = new int[h];

            for (int x = 0; x < w; x++)
                xMap[x] = (int)((long)x * (bw - 1) / Math.Max(1, w - 1));

            for (int y = 0; y < h; y++)
                yMap[y] = (int)((long)y * (bh - 1) / Math.Max(1, h - 1));

            var blueScore = new byte[w * h];

            int maxBS = 0;
            for (int y = 0; y < h; y++)
            {
                int py = yMap[y];
                int row = py * bw * 4;
                int outRow = y * w;

                for (int x = 0; x < w; x++)
                {
                    int px = xMap[x];
                    int i = row + px * 4;

                    int B = bpix[i + 0];
                    int G = bpix[i + 1];
                    int R = bpix[i + 2];

                    int bs = B * 2 - (R + G);
                    if (bs < 0) bs = 0;
                    if (bs > 255) bs = 255;

                    blueScore[outRow + x] = (byte)bs;
                    if (bs > maxBS) maxBS = bs;
                }
            }

            int thr = Math.Max(6, (int)(maxBS * 0.45));
            int deepThr = Math.Max(thr + 1, (int)(maxBS * 0.78));

            var candWater = new bool[w * h];
            for (int i = 0; i < candWater.Length; i++)
                candWater[i] = blueScore[i] >= thr;

            var water = FloodFromBorders(candWater, w, h);
            AddLakes(candWater, water, w, h, lakeMin: 220);

            var shoreDistWater = WaterDistanceToLand(water, w, h);
            var landDist = LandDistanceToWater(water, w, h);

            var tiles = new byte[w * h];

            double rockThreshold = 0.72;
            double grassBias = 0.34;
            double mudWetThreshold = 0.975;

            double rockF = 0.00022;
            double fertF = 0.00016;
            double wetF = 0.00030;

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;

                    if (water[idx])
                    {
                        tiles[idx] = 1;
                        continue;
                    }

                    double wx = (x + 0.5) * ts;
                    double wy = (y + 0.5) * ts;

                    double rockN = FractalNoise(wx * rockF, wy * rockF, cfg.Seed + 777, 5);
                    double fert = FractalNoise(wx * fertF, wy * fertF, cfg.Seed + 5000, 4);
                    double wetN = FractalNoise(wx * wetF, wy * wetF, cfg.Seed + 9000, 2);

                    if (rockN > rockThreshold)
                    {
                        tiles[idx] = 6;
                        continue;
                    }

                    double grassScore = fert - 0.18 * rockN + 0.12;
                    byte t = (grassScore > grassBias) ? (byte)3 : (byte)4;

                    if (t == 4 && wetN > mudWetThreshold)
                    {
                        double p = (wetN - mudWetThreshold) / (1.0 - mudWetThreshold);
                        p *= 0.10;
                        double rr = Hash01(x, y, cfg.Seed + 123456);
                        if (rr < p) t = 5;
                    }

                    tiles[idx] = t;
                }

            SmoothMajoritySeparated(tiles, water, w, h, 1);

            int beachWidth = 3;
            for (int i = 0; i < tiles.Length; i++)
            {
                if (water[i]) continue;
                if (landDist[i] >= 0 && landDist[i] <= beachWidth) tiles[i] = 2;
            }

            for (int i = 0; i < tiles.Length; i++)
            {
                if (!water[i]) continue;

                int d = shoreDistWater[i];
                if (d >= 3 || blueScore[i] >= deepThr) tiles[i] = 0;
                else tiles[i] = 1;
            }

            SmoothCoast(tiles, w, h, 1);

            for (int i = 0; i < tiles.Length; i++)
            {
                if (water[i]) continue;
                if (landDist[i] >= 0 && landDist[i] <= beachWidth) tiles[i] = 2;
            }

            return new WorldMap(w, h, ts, tiles);
        }

        private static int[] LandDistanceToWater(bool[] water, int w, int h)
        {
            var dist = new int[w * h];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;

            var q = new Queue<int>();

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    if (water[idx]) continue;

                    if (HasWaterNeighbor(water, w, h, x, y))
                    {
                        dist[idx] = 0;
                        q.Enqueue(idx);
                    }
                }

            while (q.Count > 0)
            {
                int idx = q.Dequeue();
                int x = idx % w;
                int y = idx / w;
                int nd = dist[idx] + 1;

                void Try(int xx, int yy)
                {
                    int j = yy * w + xx;
                    if (water[j] || dist[j] != -1) return;
                    dist[j] = nd;
                    q.Enqueue(j);
                }

                if (x > 0) Try(x - 1, y);
                if (x + 1 < w) Try(x + 1, y);
                if (y > 0) Try(x, y - 1);
                if (y + 1 < h) Try(x, y + 1);
            }

            return dist;
        }

        private static void SmoothMajoritySeparated(byte[] tiles, bool[] water, int w, int h, int iterations)
        {
            var tmp = new byte[tiles.Length];

            for (int it = 0; it < iterations; it++)
            {
                Array.Copy(tiles, tmp, tiles.Length);

                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int idx = y * w + x;

                        if (water[idx])
                        {
                            int deep = 0, shallow = 0;

                            for (int oy = -1; oy <= 1; oy++)
                                for (int ox = -1; ox <= 1; ox++)
                                {
                                    int xx = x + ox;
                                    int yy = y + oy;
                                    if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                                    byte t = tmp[yy * w + xx];
                                    if (t == 0) deep++;
                                    else if (t == 1) shallow++;
                                }

                            tiles[idx] = (deep > shallow) ? (byte)0 : (byte)1;
                        }
                        else
                        {
                            int sand = 0, grass = 0, dirt = 0, rock = 0, mud = 0;

                            for (int oy = -1; oy <= 1; oy++)
                                for (int ox = -1; ox <= 1; ox++)
                                {
                                    int xx = x + ox;
                                    int yy = y + oy;
                                    if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                                    byte t = tmp[yy * w + xx];
                                    if (t == 2) sand++;
                                    else if (t == 3) grass++;
                                    else if (t == 4) dirt++;
                                    else if (t == 5) mud++;
                                    else if (t == 6) rock++;
                                }

                            dirt += mud;

                            byte best = tmp[idx];
                            int bestCount = -1;

                            if (sand > bestCount) { bestCount = sand; best = 2; }
                            if (grass > bestCount) { bestCount = grass; best = 3; }
                            if (dirt > bestCount) { bestCount = dirt; best = 4; }
                            if (rock > bestCount) { bestCount = rock; best = 6; }

                            if (tmp[idx] == 5 && dirt >= 5) best = 5;

                            tiles[idx] = best;
                        }
                    }
            }
        }



        private static bool[] FloodFromBorders(bool[] cand, int w, int h)
        {
            var water = new bool[cand.Length];
            var q = new Queue<int>(w + h);

            void Enq(int x, int y)
            {
                int idx = y * w + x;
                if (!cand[idx] || water[idx]) return;
                water[idx] = true;
                q.Enqueue(idx);
            }

            for (int x = 0; x < w; x++)
            {
                Enq(x, 0);
                Enq(x, h - 1);
            }

            for (int y = 0; y < h; y++)
            {
                Enq(0, y);
                Enq(w - 1, y);
            }

            while (q.Count > 0)
            {
                int idx = q.Dequeue();
                int x = idx % w;
                int y = idx / w;

                if (x > 0) Enq(x - 1, y);
                if (x + 1 < w) Enq(x + 1, y);
                if (y > 0) Enq(x, y - 1);
                if (y + 1 < h) Enq(x, y + 1);
            }

            return water;
        }

        private static void AddLakes(bool[] cand, bool[] water, int w, int h, int lakeMin)
        {
            var vis = new bool[cand.Length];
            var q = new Queue<int>();

            for (int i = 0; i < cand.Length; i++)
            {
                if (!cand[i] || water[i] || vis[i]) continue;

                q.Clear();
                var comp = new List<int>(256);

                vis[i] = true;
                q.Enqueue(i);
                comp.Add(i);

                while (q.Count > 0)
                {
                    int idx = q.Dequeue();
                    int x = idx % w;
                    int y = idx / w;

                    void Try(int xx, int yy)
                    {
                        int j = yy * w + xx;
                        if (!cand[j] || water[j] || vis[j]) return;
                        vis[j] = true;
                        q.Enqueue(j);
                        comp.Add(j);
                    }

                    if (x > 0) Try(x - 1, y);
                    if (x + 1 < w) Try(x + 1, y);
                    if (y > 0) Try(x, y - 1);
                    if (y + 1 < h) Try(x, y + 1);
                }

                if (comp.Count >= lakeMin)
                {
                    for (int k = 0; k < comp.Count; k++)
                        water[comp[k]] = true;
                }
            }
        }

        private static int[] WaterDistanceToLand(bool[] water, int w, int h)
        {
            var dist = new int[w * h];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;

            var q = new Queue<int>();

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    if (!water[idx]) continue;

                    if (HasLandNeighbor(water, w, h, x, y))
                    {
                        dist[idx] = 0;
                        q.Enqueue(idx);
                    }
                }

            while (q.Count > 0)
            {
                int idx = q.Dequeue();
                int x = idx % w;
                int y = idx / w;

                int nd = dist[idx] + 1;

                void Try(int xx, int yy)
                {
                    int j = yy * w + xx;
                    if (!water[j] || dist[j] != -1) return;
                    dist[j] = nd;
                    q.Enqueue(j);
                }

                if (x > 0) Try(x - 1, y);
                if (x + 1 < w) Try(x + 1, y);
                if (y > 0) Try(x, y - 1);
                if (y + 1 < h) Try(x, y + 1);
            }

            for (int i = 0; i < dist.Length; i++)
                if (water[i] && dist[i] < 0) dist[i] = 999;

            return dist;
        }

        private static bool HasWaterNeighbor(bool[] water, int w, int h, int x, int y)
        {
            if (x > 0 && water[y * w + (x - 1)]) return true;
            if (x + 1 < w && water[y * w + (x + 1)]) return true;
            if (y > 0 && water[(y - 1) * w + x]) return true;
            if (y + 1 < h && water[(y + 1) * w + x]) return true;
            return false;
        }

        private static bool HasLandNeighbor(bool[] water, int w, int h, int x, int y)
        {
            if (x > 0 && !water[y * w + (x - 1)]) return true;
            if (x + 1 < w && !water[y * w + (x + 1)]) return true;
            if (y > 0 && !water[(y - 1) * w + x]) return true;
            if (y + 1 < h && !water[(y + 1) * w + x]) return true;
            return false;
        }

        private static void SmoothCoast(byte[] tiles, int w, int h, int iterations)
        {
            var tmp = new byte[tiles.Length];

            for (int it = 0; it < iterations; it++)
            {
                Array.Copy(tiles, tmp, tiles.Length);

                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        byte cur = tmp[y * w + x];

                        int land = 0;
                        int deep = 0;
                        int waterN = 0;

                        for (int oy = -1; oy <= 1; oy++)
                            for (int ox = -1; ox <= 1; ox++)
                            {
                                if (ox == 0 && oy == 0) continue;
                                int xx = x + ox;
                                int yy = y + oy;
                                if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;

                                byte t = tmp[yy * w + xx];
                                if (t == 0) { deep++; waterN++; }
                                else if (t == 1) waterN++;
                                else land++;
                            }

                        if (cur == 0 && land >= 2) tiles[y * w + x] = 1;
                        else if (cur == 1 && land >= 3) tiles[y * w + x] = 1;
                        else if (cur >= 2 && waterN >= 4) tiles[y * w + x] = 2;
                        if (cur == 1 && deep >= 6) tiles[y * w + x] = 0;
                    }
            }
        }

        private static void SmoothMajority(byte[] tiles, int w, int h, int iterations)
        {
            var tmp = new byte[tiles.Length];

            for (int it = 0; it < iterations; it++)
            {
                Array.Copy(tiles, tmp, tiles.Length);

                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        byte cur = tmp[y * w + x];

                        int deep = 0, shallow = 0, sand = 0, grass = 0, dirt = 0, rock = 0, mud = 0;

                        for (int oy = -1; oy <= 1; oy++)
                            for (int ox = -1; ox <= 1; ox++)
                            {
                                int xx = x + ox;
                                int yy = y + oy;
                                if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;

                                byte t = tmp[yy * w + xx];
                                if (t == 0) deep++;
                                else if (t == 1) shallow++;
                                else if (t == 2) sand++;
                                else if (t == 3) grass++;
                                else if (t == 4) dirt++;
                                else if (t == 5) mud++;
                                else if (t == 6) rock++;
                            }

                        dirt += mud;

                        byte best = cur;
                        int bestCount = -1;

                        if (deep > bestCount) { bestCount = deep; best = 0; }
                        if (shallow > bestCount) { bestCount = shallow; best = 1; }
                        if (sand > bestCount) { bestCount = sand; best = 2; }
                        if (grass > bestCount) { bestCount = grass; best = 3; }
                        if (dirt > bestCount) { bestCount = dirt; best = 4; }
                        if (rock > bestCount) { bestCount = rock; best = 6; }

                        if (cur == 5 && dirt >= 5) best = 5;

                        tiles[y * w + x] = best;
                    }
            }
        }

        private static (int w, int h, byte[] pix) LoadBgra32(string path)
        {
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.UriSource = new Uri(path, UriKind.Absolute);
            bi.EndInit();
            bi.Freeze();

            BitmapSource src = bi;
            if (src.Format != System.Windows.Media.PixelFormats.Bgra32 && src.Format != System.Windows.Media.PixelFormats.Pbgra32)
                src = new FormatConvertedBitmap(src, System.Windows.Media.PixelFormats.Bgra32, null, 0);

            int w = src.PixelWidth;
            int h = src.PixelHeight;
            int stride = w * 4;
            byte[] p = new byte[h * stride];
            src.CopyPixels(p, stride, 0);
            return (w, h, p);
        }

        private static double FractalNoise(double x, double y, int seed, int octaves)
        {
            double sum = 0.0;
            double amp = 0.5;
            double freq = 1.0;

            for (int i = 0; i < octaves; i++)
            {
                sum += amp * ValueNoise(x * freq, y * freq, seed + i * 1013);
                amp *= 0.5;
                freq *= 2.0;
            }
            return Clamp01(sum * 1.15);
        }

        private static double ValueNoise(double x, double y, int seed)
        {
            int x0 = (int)Math.Floor(x);
            int y0 = (int)Math.Floor(y);
            int x1 = x0 + 1;
            int y1 = y0 + 1;

            double sx = Smoothstep(x - x0);
            double sy = Smoothstep(y - y0);

            double n00 = Hash01(x0, y0, seed);
            double n10 = Hash01(x1, y0, seed);
            double n01 = Hash01(x0, y1, seed);
            double n11 = Hash01(x1, y1, seed);

            double ix0 = Lerp(n00, n10, sx);
            double ix1 = Lerp(n01, n11, sx);
            return Lerp(ix0, ix1, sy);
        }

        private static double Hash01(int x, int y, int seed)
        {
            unchecked
            {
                int h = seed;
                h ^= x * 374761393;
                h ^= y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= (h >> 16);
                return (h & 0x7fffffff) / (double)0x7fffffff;
            }
        }

        private static double Smoothstep(double t) => t * t * (3 - 2 * t);
        private static double Lerp(double a, double b, double t) => a + (b - a) * t;
        private static double Clamp01(double v) => v < 0 ? 0 : (v > 1 ? 1 : v);
    }
}
