using SupremeCommander2D.Core;
using System;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SupremeCommander2D.Render
{
    public static class OverviewMapBuilder
    {
        public static BitmapSource Build(WorldMap map, TileSet tiles, int pixelsPerTile = 2, int blurRadius = 4)
        {
            int w = map.TilesX * pixelsPerTile;
            int h = map.TilesY * pixelsPerTile;

            var typeColor = BuildTypeColors(tiles);

            byte[] raw = new byte[w * h * 4];

            int stride = w * 4;

            for (int ty = 0; ty < map.TilesY; ty++)
            {
                int py0 = ty * pixelsPerTile;
                for (int tx = 0; tx < map.TilesX; tx++)
                {
                    byte t = map.GetTile(tx, ty);
                    Color c = typeColor[t];

                    int px0 = tx * pixelsPerTile;

                    for (int oy = 0; oy < pixelsPerTile; oy++)
                    {
                        int row = (py0 + oy) * stride;
                        for (int ox = 0; ox < pixelsPerTile; ox++)
                        {
                            int i = row + (px0 + ox) * 4;
                            raw[i + 0] = c.B;
                            raw[i + 1] = c.G;
                            raw[i + 2] = c.R;
                            raw[i + 3] = 255;
                        }
                    }
                }
            }

            if (blurRadius > 0)
                raw = BoxBlur(raw, w, h, blurRadius);

            var wb = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
            wb.WritePixels(new System.Windows.Int32Rect(0, 0, w, h), raw, w * 4, 0);
            wb.Freeze();
            return wb;
        }

        private static Color[] BuildTypeColors(TileSet tiles)
        {
            var colors = new Color[256];

            for (int i = 0; i < colors.Length; i++)
                colors[i] = Color.FromRgb(60, 60, 60);

            for (byte t = 0; t <= 6; t++)
            {
                var vars = tiles.GetVariants(t);
                if (vars.Count == 0) continue;

                long r = 0, g = 0, b = 0;
                int n = 0;

                for (int i = 0; i < vars.Count; i++)
                {
                    var c = AverageColor(vars[i]);
                    r += c.R;
                    g += c.G;
                    b += c.B;
                    n++;
                }

                if (n > 0)
                    colors[t] = Color.FromRgb((byte)(r / n), (byte)(g / n), (byte)(b / n));
            }

            return colors;
        }

        private static Color AverageColor(BitmapSource src)
        {
            BitmapSource s = src;
            if (s.Format != PixelFormats.Bgra32 && s.Format != PixelFormats.Pbgra32)
                s = new FormatConvertedBitmap(s, PixelFormats.Bgra32, null, 0);

            int w = s.PixelWidth;
            int h = s.PixelHeight;
            int stride = w * 4;
            byte[] p = new byte[h * stride];
            s.CopyPixels(p, stride, 0);

            int step = Math.Max(1, Math.Min(w, h) / 32);

            long rr = 0, gg = 0, bb = 0;
            int cnt = 0;

            for (int y = 0; y < h; y += step)
            {
                int row = y * stride;
                for (int x = 0; x < w; x += step)
                {
                    int i = row + x * 4;
                    bb += p[i + 0];
                    gg += p[i + 1];
                    rr += p[i + 2];
                    cnt++;
                }
            }

            if (cnt == 0) return Color.FromRgb(80, 80, 80);

            return Color.FromRgb((byte)(rr / cnt), (byte)(gg / cnt), (byte)(bb / cnt));
        }

        private static byte[] BoxBlur(byte[] src, int w, int h, int radius)
        {
            int stride = w * 4;
            byte[] tmp = new byte[src.Length];
            byte[] dst = new byte[src.Length];

            int win = radius * 2 + 1;

            for (int y = 0; y < h; y++)
            {
                int row = y * stride;

                int sumB = 0, sumG = 0, sumR = 0, sumA = 0;

                for (int k = -radius; k <= radius; k++)
                {
                    int xk = Clamp(k, 0, w - 1);
                    int i = row + xk * 4;
                    sumB += src[i + 0];
                    sumG += src[i + 1];
                    sumR += src[i + 2];
                    sumA += src[i + 3];
                }

                for (int x = 0; x < w; x++)
                {
                    int o = row + x * 4;
                    tmp[o + 0] = (byte)(sumB / win);
                    tmp[o + 1] = (byte)(sumG / win);
                    tmp[o + 2] = (byte)(sumR / win);
                    tmp[o + 3] = (byte)(sumA / win);

                    int xRemove = Clamp(x - radius, 0, w - 1);
                    int xAdd = Clamp(x + radius + 1, 0, w - 1);

                    int ir = row + xRemove * 4;
                    int ia = row + xAdd * 4;

                    sumB += src[ia + 0] - src[ir + 0];
                    sumG += src[ia + 1] - src[ir + 1];
                    sumR += src[ia + 2] - src[ir + 2];
                    sumA += src[ia + 3] - src[ir + 3];
                }
            }

            for (int x = 0; x < w; x++)
            {
                int sumB = 0, sumG = 0, sumR = 0, sumA = 0;

                for (int k = -radius; k <= radius; k++)
                {
                    int yk = Clamp(k, 0, h - 1);
                    int i = yk * stride + x * 4;
                    sumB += tmp[i + 0];
                    sumG += tmp[i + 1];
                    sumR += tmp[i + 2];
                    sumA += tmp[i + 3];
                }

                for (int y = 0; y < h; y++)
                {
                    int o = y * stride + x * 4;
                    dst[o + 0] = (byte)(sumB / win);
                    dst[o + 1] = (byte)(sumG / win);
                    dst[o + 2] = (byte)(sumR / win);
                    dst[o + 3] = (byte)(sumA / win);

                    int yRemove = Clamp(y - radius, 0, h - 1);
                    int yAdd = Clamp(y + radius + 1, 0, h - 1);

                    int ir = yRemove * stride + x * 4;
                    int ia = yAdd * stride + x * 4;

                    sumB += tmp[ia + 0] - tmp[ir + 0];
                    sumG += tmp[ia + 1] - tmp[ir + 1];
                    sumR += tmp[ia + 2] - tmp[ir + 2];
                    sumA += tmp[ia + 3] - tmp[ir + 3];
                }
            }

            return dst;
        }

        private static int Clamp(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
