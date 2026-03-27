// ============================================================
//  HexTile.cs
//  Per-tile runtime data.  Mirrors the alterable values of
//  Group.Background Scenery from the CF source.
// ============================================================

using HexTactics.Core;

namespace HexTactics.Grid
{
    public partial class HexTile
    {
        // ── Identity ─────────────────────────────────────────
        public HexCoord Coord   { get; set; }
        public int      Row     { get; set; }
        public int      Col     { get; set; }
        public int      Plane   { get; set; }   // elevation layer
        public int      TileId  { get; set; }

        // ── Terrain costs (written once at map init) ─────────
        public int GroundPenalty { get; set; } = 1;
        public int WaterPenalty  { get; set; } = 1;
        public int FirePenalty   { get; set; } = 1;

        // ── Ward tile ─────────────────────────────────────────
        // WardTile flag + TeamColor are declared in TurnManager.cs
        // via the partial class.  Repeat here for clarity:
        //   public bool IsWard    { get; set; }
        //   public int  TeamColor { get; set; }
        //   public int  WardTimeout { get; set; }

        // ── Runtime flags ────────────────────────────────────
        public bool Created    { get; set; }
        public bool TargetTile { get; set; }

        // ── Convenience properties ───────────────────────────
        public bool IsImpassable => GroundPenalty == TerrainConst.ImpassableObstacle;
        public bool IsPassableOnly => GroundPenalty == TerrainConst.PassableObstacle;
    }
}
