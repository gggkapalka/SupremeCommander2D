namespace SupremeCommander2D.Core
{
    public sealed class WorldMap
    {
        public int TilesX { get; }
        public int TilesY { get; }
        public int TileSize { get; }
        public byte[] Tiles { get; }

        public WorldMap(int tilesX, int tilesY, int tileSize, byte[] tiles)
        {
            TilesX = tilesX;
            TilesY = tilesY;
            TileSize = tileSize;
            Tiles = tiles;
        }

        public byte GetTile(int x, int y)
        {
            return Tiles[y * TilesX + x];
        }

        public void SetTile(int x, int y, byte t)
        {
            Tiles[y * TilesX + x] = t;
        }
    }
}
