// ============================================================
//  HexCoord.cs
//  Lightweight (row, col) value type for offset-coordinate
//  hex grids.  The original CF source used offset hex grids
//  where odd and even rows have staggered column offsets.
//
//  Neighbor logic is the direct C# equivalent of the
//  "FloodFillController.CheckFreePathingRange" loop that ran
//  7 iterations (0-5 = 6 neighbors, 6 = queue-advance step).
// ============================================================

using System;

namespace HexTactics.Grid
{
    [Serializable]
    public readonly struct HexCoord : IEquatable<HexCoord>
    {
        public readonly int Row;
        public readonly int Col;

        public HexCoord(int row, int col)
        {
            Row = row;
            Col = col;
        }

        // ── 6 hex neighbors in offset coordinates ──────────
        // Odd rows shift their "upper" and "lower" neighbors to the right.
        // Even rows shift them to the left.
        // This exactly mirrors LoopIndex 0-5 in the CF event sheet.

        public HexCoord[] GetNeighbors()
        {
            bool oddRow = (Row % 2) != 0;

            // Precomputed offsets for each of the 6 directions.
            // Index order matches CF LoopIndex 0-5:
            //   0 = East, 1 = NE, 2 = NW, 3 = West, 4 = SW, 5 = SE
            return oddRow
                ? new HexCoord[]
                {
                    new HexCoord(Row,     Col + 1),  // 0  East
                    new HexCoord(Row - 1, Col + 1),  // 1  NE (odd)
                    new HexCoord(Row - 1, Col    ),  // 2  NW (odd)
                    new HexCoord(Row,     Col - 1),  // 3  West
                    new HexCoord(Row + 1, Col    ),  // 4  SW (odd)
                    new HexCoord(Row + 1, Col + 1),  // 5  SE (odd)
                }
                : new HexCoord[]
                {
                    new HexCoord(Row,     Col + 1),  // 0  East
                    new HexCoord(Row - 1, Col    ),  // 1  NE (even)
                    new HexCoord(Row - 1, Col - 1),  // 2  NW (even)
                    new HexCoord(Row,     Col - 1),  // 3  West
                    new HexCoord(Row + 1, Col - 1),  // 4  SW (even)
                    new HexCoord(Row + 1, Col    ),  // 5  SE (even)
                };
        }

        // ── Elevation constraint ────────────────────────────
        /// <summary>
        /// Returns true if the elevation difference between this tile
        /// and a neighbor is within the traversable range (±1 plane).
        /// Mirrors the CF condition:
        ///   (currentPlane - targetPlane) * -1 <= 1
        ///   (currentPlane - targetPlane) * -1 >= -1
        /// </summary>
        public static bool ElevationTraversable(int fromPlane, int toPlane)
        {
            int diff = (fromPlane - toPlane) * -1;
            return diff >= -1 && diff <= 1;
        }

        // ── Equality ────────────────────────────────────────
        public bool Equals(HexCoord other) => Row == other.Row && Col == other.Col;
        public override bool Equals(object obj) => obj is HexCoord h && Equals(h);
        public override int GetHashCode() => HashCode.Combine(Row, Col);
        public static bool operator ==(HexCoord a, HexCoord b) => a.Equals(b);
        public static bool operator !=(HexCoord a, HexCoord b) => !a.Equals(b);
        public override string ToString() => $"({Row},{Col})";
    }
}
