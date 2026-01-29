using SupremeCommander2D.Render;
using System.Windows.Media;

namespace SupremeCommander2D.Core
{
    public sealed class MapState
    {
        public MapConfig Config;
        public WorldMap Map;
        public TileSet Tiles;
        public DecalSystem Decals;
        public ImageSource Overview;
    }
}
