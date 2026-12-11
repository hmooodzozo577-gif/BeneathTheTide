using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BeneathTheTide.EditorTools
{
    /// <summary>
    /// Blob-47 autotiling for the terrain: turns the solid rectangles of a level into tile cells, picks the right tile from
    /// the art package's tileset for every cell from its eight neighbours (the rule given in the package's import guide:
    /// a diagonal counts only when both adjacent edges are solid) and writes Tile assets the Tilemap can reference.
    /// </summary>
    public static class TerrainTiles
    {
        public const string TileFolder = "Assets/Art/Tiles";

        const int N = 1, NE = 2, E = 4, SE = 8, S = 16, SW = 32, W = 64, NW = 128;

        /// <summary>The 8-neighbour bitmask of a cell, with the corner rule applied.</summary>
        public static int Mask(HashSet<Vector2Int> solid, Vector2Int c)
        {
            int m = 0;
            if (solid.Contains(c + new Vector2Int(0, 1))) m |= N;
            if (solid.Contains(c + new Vector2Int(1, 0))) m |= E;
            if (solid.Contains(c + new Vector2Int(0, -1))) m |= S;
            if (solid.Contains(c + new Vector2Int(-1, 0))) m |= W;
            if (solid.Contains(c + new Vector2Int(1, 1)) && (m & N) != 0 && (m & E) != 0) m |= NE;
            if (solid.Contains(c + new Vector2Int(1, -1)) && (m & E) != 0 && (m & S) != 0) m |= SE;
            if (solid.Contains(c + new Vector2Int(-1, -1)) && (m & S) != 0 && (m & W) != 0) m |= SW;
            if (solid.Contains(c + new Vector2Int(-1, 1)) && (m & W) != 0 && (m & N) != 0) m |= NW;
            return m;
        }

        /// <summary>The tile for a mask; if the sheet lacks that exact mask, the closest one with the same edges.</summary>
        public static TileBase Pick(Dictionary<int, Tile> tiles, int mask)
        {
            if (tiles.TryGetValue(mask, out var exact)) return exact;

            Tile best = null;
            int bestScore = int.MaxValue;
            foreach (var kv in tiles)
            {
                if ((kv.Key & 0x55) != (mask & 0x55)) continue;
                int score = PopCount(kv.Key ^ mask);
                if (score < bestScore) { bestScore = score; best = kv.Value; }
            }
            if (best != null) return best;
            return tiles.TryGetValue(255, out var full) ? full : null;
        }

        static int PopCount(int v)
        {
            int c = 0;
            while (v != 0) { c += v & 1; v >>= 1; }
            return c;
        }

        /// <summary>Tile assets (one per mask) for a tileset file of the package; created once, reused afterwards.</summary>
        public static Dictionary<int, Tile> LoadOrCreate(string sheetFile, string assetPrefix)
        {
            var result = new Dictionary<int, Tile>();
            var sprites = ArtDb.BlobTiles(sheetFile);
            if (sprites.Count == 0) return result;

            Directory.CreateDirectory(Path.GetFullPath(TileFolder));
            foreach (var kv in sprites)
            {
                string path = TileFolder + "/" + assetPrefix + "_" + kv.Key + ".asset";
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, path);
                }
                tile.sprite = kv.Value;
                tile.colliderType = Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
                result[kv.Key] = tile;
            }
            return result;
        }

        /// <summary>Snaps a coordinate to the 16-pixel grid so the collider and the tiles always agree.</summary>
        public static int Snap(float v) => Mathf.FloorToInt(v + 0.5f);
    }
}
