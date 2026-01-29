using System;
using System.Collections.Generic;
using System.Windows.Media.Imaging;

namespace SupremeCommander2D.Render
{
    public sealed class TileSet
    {
        private readonly SpriteStore _store;
        private readonly int _seed;

        private readonly Dictionary<byte, List<BitmapSource>> _variants = new Dictionary<byte, List<BitmapSource>>();

        public TileSet(SpriteStore store, int seed)
        {
            _store = store;
            _seed = seed;

            Add(0, "Assets/Tiles/deep_water.png");
            Add(1, "Assets/Tiles/water.png");

            Add(2, "Assets/Tiles/sand.png");
            Add(2, "Assets/Tiles/sand1.png");

            Add(3, "Assets/Tiles/grass.png");
            Add(3, "Assets/Tiles/grass1.png");
            Add(3, "Assets/Tiles/grass1.png");
            Add(3, "Assets/Tiles/grass1.png");
            Add(3, "Assets/Tiles/grass2.png");


            Add(4, "Assets/Tiles/dirt.png");

            Add(5, "Assets/Tiles/mud.png");
            Add(5, "Assets/Tiles/mud1.png");

            Add(6, "Assets/Tiles/rock.png");
            Add(6, "Assets/Tiles/rock1.png");
            Add(6, "Assets/Tiles/rock2.png");
        }

        private void Add(byte type, string path)
        {
            var img = _store.LoadFromContent(path);
            if (img == null) return;

            if (!_variants.TryGetValue(type, out var list))
            {
                list = new List<BitmapSource>();
                _variants[type] = list;
            }
            list.Add(img);
        }

        public BitmapSource Get(byte type, int tileX, int tileY)
        {
            if (!_variants.TryGetValue(type, out var list) || list.Count == 0)
                return null;

            int h = Hash(tileX, tileY, _seed);
            int idx = (h & 0x7fffffff) % list.Count;
            return list[idx];
        }

        public IReadOnlyList<BitmapSource> GetVariants(byte type)
        {
            if (_variants.TryGetValue(type, out var list))
                return list;
            return Array.Empty<BitmapSource>();
        }

        private static int Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = seed;
                h ^= x * 374761393;
                h ^= y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return h ^ (h >> 16);
            }
        }
    }
}
