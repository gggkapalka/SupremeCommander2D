using System.Collections.Generic;
using System.Windows.Media;

namespace SupremeCommander2D.Core
{
    public sealed class MapCache
    {
        readonly Dictionary<string, WorldMap> _maps = new Dictionary<string, WorldMap>();
        readonly Dictionary<string, ImageSource> _overviews = new Dictionary<string, ImageSource>();

        public bool TryGet(MapConfig cfg, out WorldMap map) => _maps.TryGetValue(cfg.CacheKey, out map);
        public bool TryGetOverview(MapConfig cfg, out ImageSource img) => _overviews.TryGetValue(cfg.CacheKey, out img);

        public void Put(MapConfig cfg, WorldMap map, ImageSource overview)
        {
            _maps[cfg.CacheKey] = map;
            _overviews[cfg.CacheKey] = overview;
        }

        public void Clear()
        {
            _maps.Clear();
            _overviews.Clear();
        }
    }
}