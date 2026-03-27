// ============================================================
//  PositioningMap.cs
//  Runtime occupancy map.  In CF this was a string array called
//  "Positioning" storing values like "F12" (friendly unit ID 12)
//  or "H7" (hostile unit ID 7) or "" (empty).
//
//  Used by BFS to determine which tiles are blocked.
// ============================================================

using HexTactics.Core;

namespace HexTactics.Units
{
    public class PositioningMap
    {
        private readonly string[,] _map;

        public int Rows { get; }
        public int Cols { get; }

        public PositioningMap(int rows, int cols)
        {
            Rows = rows;
            Cols = cols;
            _map = new string[rows, cols];
            Clear();
        }

        public void Clear()
        {
            for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
                _map[r, c] = PositioningPrefix.Empty;
        }

        // ── Write / read ─────────────────────────────────────
        public void Set(int row, int col, string prefix, int unitId)
        {
            if (!InBounds(row, col)) return;
            _map[row, col] = unitId == 0
                ? PositioningPrefix.Empty
                : prefix + unitId.ToString();
        }

        public void Clear(int row, int col)
        {
            if (!InBounds(row, col)) return;
            _map[row, col] = PositioningPrefix.Empty;
        }

        public string Get(int row, int col)
            => InBounds(row, col) ? (_map[row, col] ?? "") : "";

        /// <summary>Returns "F", "H", or "" for the given tile.</summary>
        public string GetPrefix(int row, int col)
        {
            string v = Get(row, col);
            if (v.Length == 0) return "";
            return v[0].ToString();
        }

        /// <summary>Returns the unit ID stored at this tile, or 0.</summary>
        public int GetUnitId(int row, int col)
        {
            string v = Get(row, col);
            if (v.Length <= 1) return 0;
            return int.TryParse(v.Substring(1), out int id) ? id : 0;
        }

        public bool InBounds(int row, int col)
            => row >= 0 && row < Rows && col >= 0 && col < Cols;
    }
}
