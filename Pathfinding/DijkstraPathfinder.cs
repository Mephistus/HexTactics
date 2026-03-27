// ============================================================
//  DijkstraPathfinder.cs
//  ★ DIJKSTRA — PATH RECONSTRUCTION
//
//  After BFS has written predecessor pointers into
//  TileSetPathing (channel 3 = ParentPointer, channel 1 = QueueIndex),
//  this class reconstructs the actual ordered list of tiles the unit
//  walks from origin → destination.
//
//  This mirrors the CF event "hexTraversalPhysics.nodeArrivalCheck
//  .StartPathReconstruction" / "TraceRoute" / "SpawnMarker" loop chain.
//
//  ALGORITHM
//  ─────────
//  Dijkstra is overkill for the reconstruction step alone, but it
//  is also the algorithm used during the AI heatmap phase to find
//  minimum-cost routes to high-value objectives.
//
//  For path reconstruction we use a simpler back-trace:
//    • destination.parentPointer → its parent → its parent → … → origin
//
//  For AI heatmap routing we run full Dijkstra from each objective tile.
//
// ============================================================

using System.Collections.Generic;
using HexTactics.Core;
using HexTactics.Data;
using HexTactics.Grid;

namespace HexTactics.Pathfinding
{
    public static class DijkstraPathfinder
    {
        // ══════════════════════════════════════════════════════
        //  PATH RECONSTRUCTION  (used by walk/fly animation)
        // ══════════════════════════════════════════════════════

        /// <summary>
        /// Walks the BFS predecessor chain stored in TileSetPathing
        /// from <paramref name="destination"/> back to the origin,
        /// then reverses the list so it runs origin → destination.
        ///
        /// The returned list is used by the walk/fly coroutines that
        /// move the unit sprite step by step (CenterPointTile chain).
        /// </summary>
        public static List<HexCoord> ReconstructPath(
            TileSetPathing      pathing,
            HexCoord            destination,
            IReadOnlyList<HexCoord> bfsQueue)
        {
            var path = new List<HexCoord>();
            int currentNode = pathing.Read(
                destination.Row, destination.Col, PathingChannel.ParentPointer);

            // Walk the back-pointer chain.
            // currentNode == 0 means we have reached the origin.
            const int maxSteps = 200;   // safety limit against cycles
            int steps = 0;
            while (currentNode > 0 && steps++ < maxSteps)
            {
                if (currentNode >= bfsQueue.Count) break;

                HexCoord coord = bfsQueue[currentNode];
                path.Add(coord);

                currentNode = pathing.Read(coord.Row, coord.Col, PathingChannel.ParentPointer);
            }

            // The chain is destination → origin; reverse to get origin → destination.
            path.Reverse();
            return path;
        }

        // ══════════════════════════════════════════════════════
        //  FULL DIJKSTRA  (used by AI heatmap generation)
        // ══════════════════════════════════════════════════════

        /// <summary>
        /// Runs Dijkstra from <paramref name="source"/> outward and
        /// writes minimum-cost distances into
        /// <paramref name="costMap"/>[row, col].
        ///
        /// The AI uses this to score each reachable tile: a tile that
        /// is cheap to reach from a ward objective gets a high AI score.
        /// </summary>
        /// <param name="pathing">Shared terrain data.</param>
        /// <param name="source">The high-value tile (ward, objective, etc.).</param>
        /// <param name="maxBudget">AI score / movement budget to spread.</param>
        /// <param name="movementType">Terrain cost channel selector.</param>
        /// <param name="costMap">Output: [row, col] → remaining budget.</param>
        public static void ComputeCostMap(
            TileSetPathing      pathing,
            HexCoord            source,
            int                 maxBudget,
            MovementType        movementType,
            int[,]              costMap)
        {
            int rows = pathing.Rows;
            int cols = pathing.Cols;

            // Initialize all costs to 0 (= not reached).
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                costMap[r, c] = 0;

            // Min-heap (priority queue): higher remaining budget = higher priority.
            // We use a sorted list as a simple substitute; a real project would
            // use System.Collections.Generic.PriorityQueue<T,int> (.NET 6+).
            var pq = new SortedList<int, Queue<HexCoord>>();

            void Enqueue(int budget, HexCoord coord)
            {
                // Negate budget so "higher remaining budget" = lower key = higher priority.
                int key = -budget;
                if (!pq.ContainsKey(key)) pq[key] = new Queue<HexCoord>();
                pq[key].Enqueue(coord);
            }

            HexCoord Dequeue()
            {
                var first = pq.Keys[0];
                var q = pq[first];
                var val = q.Dequeue();
                if (q.Count == 0) pq.Remove(first);
                return val;
            }

            // ── Seed ──────────────────────────────────────────
            costMap[source.Row, source.Col] = maxBudget;
            Enqueue(maxBudget, source);

            // ── Dijkstra main loop ────────────────────────────
            while (pq.Count > 0)
            {
                HexCoord current = Dequeue();
                int currentBudget = costMap[current.Row, current.Col];

                foreach (HexCoord neighbor in current.GetNeighbors())
                {
                    if (!pathing.InBounds(neighbor.Row, neighbor.Col)) continue;

                    int cost = GetTerrainCost(pathing, neighbor, movementType);
                    if (cost <= 0 || cost == TerrainConst.ImpassableObstacle) continue;

                    // Air movement: uniform cost 1.
                    int stepCost = movementType == MovementType.Air ? 1 : cost;
                    int newBudget = currentBudget - stepCost;
                    if (newBudget <= 0) continue;

                    // Elevation constraint (skip for air).
                    if (movementType != MovementType.Air)
                    {
                        int fromPlane = pathing.Elevation(current.Row,  current.Col);
                        int toPlane   = pathing.Elevation(neighbor.Row, neighbor.Col);
                        if (!HexCoord.ElevationTraversable(fromPlane, toPlane)) continue;
                    }

                    // Only update if this path is better.
                    if (newBudget > costMap[neighbor.Row, neighbor.Col])
                    {
                        costMap[neighbor.Row, neighbor.Col] = newBudget;
                        Enqueue(newBudget, neighbor);
                    }
                }
            }
        }

        // ── Terrain cost helper ──────────────────────────────
        private static int GetTerrainCost(
            TileSetPathing pathing,
            HexCoord       target,
            MovementType   movementType)
        {
            return movementType switch
            {
                MovementType.Ground     => pathing.GroundPenalty(target.Row, target.Col),
                MovementType.Air        => pathing.GroundPenalty(target.Row, target.Col),
                MovementType.Amphibious => pathing.WaterPenalty(target.Row,  target.Col),
                MovementType.Fire       => pathing.FirePenalty(target.Row,   target.Col),
                _                      => 0,
            };
        }
    }
}
