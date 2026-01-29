namespace SupremeCommander2D.Core
{
    public sealed class MapConfig
    {
        public string Name { get; set; }
        public int TilesX { get; set; }
        public int TilesY { get; set; }
        public int TileSize { get; set; }
        public bool HasWater { get; set; }
        public int Seed { get; set; }
        public string BlueprintPath { get; set; }

        public string CacheKey =>
            $"{Name}|{TilesX}x{TilesY}|TS{TileSize}|W{(HasWater ? 1 : 0)}|S{Seed}|BP:{BlueprintPath}";
    }
}
