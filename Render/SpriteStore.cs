using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media.Imaging;

namespace SupremeCommander2D.Render
{
    public sealed class SpriteStore
    {
        private readonly Dictionary<string, BitmapSource> _cache =
            new Dictionary<string, BitmapSource>(StringComparer.OrdinalIgnoreCase);

        public BitmapSource LoadFromContent(string relativePath)
        {
            if (_cache.TryGetValue(relativePath, out var bmp))
                return bmp;

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string fullPath = Path.Combine(baseDir, relativePath);

            if (!File.Exists(fullPath))
                return null;

            var bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.UriSource = new Uri(fullPath, UriKind.Absolute);
            bi.EndInit();
            bi.Freeze();

            _cache[relativePath] = bi;
            return bi;
        }
    }
}
