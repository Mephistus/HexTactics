// ============================================================
//  GameConstants.cs
//  Core enums, constants, and phase definitions.
//  Translates every magic number / flag from the original
//  Clickteam Fusion event sheet into named C# types.
// ============================================================

namespace HexTactics.Core
{
    // ─── Combat phases ──────────────────────────────────────
    /// <summary>
    /// All possible states the game can be in at any moment.
    /// Mirrors the COMBAT_PHASE alterable value from the
    /// Clickteam Fusion source.
    /// </summary>
    public enum CombatPhase
    {
        Idle,
        MoveRange,
        Move,
        Act,
        Attack,
        Magic,
        Summon,
        SummonRange,
        SummonSelect,
        DirectionSelect,
        CameraMove,
        AiMathPhase,
        AiMoveRange,
    }

    // ─── Movement types ─────────────────────────────────────
    /// <summary>
    /// Determines which terrain penalty channel a unit uses
    /// and whether elevation constraints apply.
    /// </summary>
    public enum MovementType
    {
        Ground,      // uses ground_penalty  (channel 2)
        Air,         // ignores penalties, flat cost = 1
        Amphibious,  // uses water_penalty   (channel 4)
        Fire,        // uses fire_penalty    (channel 5)
    }

    // ─── Attack types ───────────────────────────────────────
    public enum AttackKind
    {
        Melee,
        Projectile,
        Spear,
        All,         // hits every tile in range (magic AoE)
    }

    // ─── Elements ───────────────────────────────────────────
    public enum Element
    {
        None  = 0,
        Terra = 1,
        Aqua  = 2,
        Ignis = 3,
        Aer   = 4,
    }

    // ─── Mouse state ────────────────────────────────────────
    public enum MouseState
    {
        Released   = 0,
        Pressed    = 1,
        Held       = 2,
        Clicked    = 3,   // short press = confirmed action
    }

    // ─── Terrain constants ──────────────────────────────────
    public static class TerrainConst
    {
        /// <summary>
        /// A tile with this penalty cannot be entered by any unit
        /// (walls, cliffs, deep water for ground units, etc.).
        /// </summary>
        public const int ImpassableObstacle = 99;

        /// <summary>
        /// The unit CAN walk through this tile (e.g. a forest edge)
        /// but cannot stop on it (occupied by a non-unit obstruction).
        /// </summary>
        public const int PassableObstacle   = 98;
    }

    // ─── TileSetPathing channels ────────────────────────────
    /// <summary>
    /// The original code stored all pathfinding state in a 3-D
    /// array indexed [row, col, channel].
    /// This enum documents what lives in each channel.
    /// </summary>
    public static class PathingChannel
    {
        public const int RemainingBudget  = 0; // remaining movement pts
        public const int QueueIndex       = 1; // BFS queue pointer
        public const int GroundPenalty    = 2; // terrain cost (ground)
        public const int ParentPointer    = 3; // Dijkstra back-pointer
        public const int WaterPenalty     = 4;
        public const int FirePenalty      = 5;
        public const int Elevation        = 6; // plane / height
        public const int TileID           = 7;
    }

    // ─── Monster / summon IDs ───────────────────────────────
    public static class MonsterId
    {
        public const int Gaiadon  = 2;
        public const int Sylphira = 3;
        public const int Vythriss = 4;
        public const int Pyreus   = 5;
    }

    // ─── Positioning string prefixes ────────────────────────
    /// <summary>
    /// The Clickteam source stored a string like "F12" or "H7"
    /// in the Positioning array to mark friendly / hostile units.
    /// </summary>
    public static class PositioningPrefix
    {
        public const string Friendly = "F";
        public const string Hostile  = "H";
        public const string Empty    = "";
    }
}
