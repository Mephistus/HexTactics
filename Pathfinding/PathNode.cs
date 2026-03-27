// ============================================================
//  PathNode.cs
//  Represents a single cell entry in the BFS queue or
//  Dijkstra priority queue.
// ============================================================

using HexTactics.Grid;

namespace HexTactics.Pathfinding
{
    public sealed class PathNode : System.IComparable<PathNode>
    {
        /// <summary>Grid position of this node.</summary>
        public HexCoord Coord;

        /// <summary>
        /// For BFS: remaining movement budget when arriving here.
        /// For Dijkstra: total cost paid to reach this node
        /// (lower = higher priority).
        /// </summary>
        public int Cost;

        /// <summary>
        /// Queue index (maps to the QueueIndex channel in TileSetPathing).
        /// Used by the BFS so the path reconstruction can walk back
        /// through ancestor nodes.
        /// </summary>
        public int QueueIndex;

        /// <summary>Parent queue index — Dijkstra back-pointer.</summary>
        public int ParentQueueIndex;

        /// <summary>Elevation at this node.</summary>
        public int Elevation;

        public PathNode(HexCoord coord, int cost, int queueIndex,
                        int parentQueueIndex = 0, int elevation = 0)
        {
            Coord              = coord;
            Cost               = cost;
            QueueIndex         = queueIndex;
            ParentQueueIndex   = parentQueueIndex;
            Elevation          = elevation;
        }

        // Priority queue order: lower cost = higher priority
        public int CompareTo(PathNode other) => Cost.CompareTo(other.Cost);
    }
}
