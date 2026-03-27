// ============================================================
//  HexGrid.cs
//  Holds the tile array and converts between grid coords and
//  Unity world space.  Mirrors Map Generator initialisation.
// ============================================================

using System.Collections.Generic;
using HexTactics.Grid;
using UnityEngine;

namespace HexTactics.Grid
{
    public class HexGrid : MonoBehaviour
    {
        // ── Inspector ────────────────────────────────────────
        [SerializeField] private int   rows      = 20;
        [SerializeField] private int   cols      = 30;
        [SerializeField] private float tileWidth = 150f / 100f;   // 150px → Unity units
        [SerializeField] private float tileHeight = 83f  / 100f;

        // ── Runtime data ─────────────────────────────────────
        public  int Rows => rows;
        public  int Cols => cols;
        private HexTile[,] _tiles;

        private void Awake() => BuildGrid();

        private void BuildGrid()
        {
            _tiles = new HexTile[rows, cols];
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                _tiles[r, c] = new HexTile
                {
                    Coord  = new HexCoord(r, c),
                    Row    = r,
                    Col    = c,
                    Plane  = 0,
                    TileId = r * cols + c + 1,
                };
            }
        }

        // ── Accessors ────────────────────────────────────────
        public HexTile GetTile(int row, int col)
        {
            if (row < 0 || row >= rows || col < 0 || col >= cols) return null;
            return _tiles[row, col];
        }

        public HexTile GetTile(HexCoord coord) => GetTile(coord.Row, coord.Col);

        public IEnumerable<HexTile> AllTiles()
        {
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                yield return _tiles[r, c];
        }

        public List<HexTile> GetWardTiles(int teamColor)
        {
            var result = new List<HexTile>();
            foreach (var tile in AllTiles())
                if (tile.IsWard && tile.TeamColor == teamColor)
                    result.Add(tile);
            return result;
        }

        // ── Coord ↔ World ────────────────────────────────────
        /// <summary>
        /// Converts (row, col) to Unity world position.
        /// Odd rows are offset by half a tile width.
        /// Mirrors the hex geometry from the CF movement constants
        /// (X step = 150px, Y step = 83px).
        /// </summary>
        public Vector3 TileToWorld(HexCoord coord)
        {
            bool oddRow = (coord.Row % 2) != 0;
            float x = coord.Col * tileWidth + (oddRow ? tileWidth * 0.5f : 0f);
            float y = -coord.Row * tileHeight;
            return new Vector3(x, y, 0f);
        }

        public Vector3 TileToWorld(int row, int col) => TileToWorld(new HexCoord(row, col));

        /// <summary>Finds the closest tile to a world position.</summary>
        public HexCoord WorldToTile(Vector3 worldPos)
        {
            int row = Mathf.RoundToInt(-worldPos.y / tileHeight);
            bool oddRow = (row % 2) != 0;
            int col = Mathf.RoundToInt(
                (worldPos.x - (oddRow ? tileWidth * 0.5f : 0f)) / tileWidth);

            row = Mathf.Clamp(row, 0, rows - 1);
            col = Mathf.Clamp(col, 0, cols - 1);
            return new HexCoord(row, col);
        }
    }
}
