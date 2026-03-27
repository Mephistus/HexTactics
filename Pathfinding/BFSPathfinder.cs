// ============================================================
//  BFSPathfinder.cs
//  ★ BFS FLOOD FILL — MOVEMENT & ABILITY RANGE
//
//  This is a direct C# port of the "Global Pathfinding (BFS Engine)"
//  section of the Clickteam Fusion event sheet, specifically:
//
//   • globalPathfinding.FloodFillController.CheckFreePathingRange
//   • globalPathfinding.evaluationRules.EvaluateTile   (all variants)
//
//  ALGORITHM OVERVIEW
//  ──────────────────
//  1. Start: place the origin tile in a queue with budget = movement+1.
//  2. Dequeue the front node (call it `current`).
//  3. For each of the 6 hex neighbors:
//       a. Look up the terrain penalty for the unit's movement type.
//       b. Compute the "new budget" = current.budget - penalty.
//       c. If new budget > tile's existing stored budget AND the tile
//          is passable AND elevation difference ≤ 1: update the tile
//          and enqueue it.
//  4. Repeat until the queue is empty.
//
//  The result is written back into TileSetPathing channel 0
//  (RemainingBudget).  Any tile with budget > 0 is reachable.
//  Channel 1 (QueueIndex) and channel 3 (ParentPointer) store the
//  BFS tree so Dijkstra can reconstruct the actual path later.
//
//  WHY BFS AND NOT DIJKSTRA HERE?
//  ──────────────────────────────
//  The movement range query needs ALL reachable tiles, not just a
//  single shortest path.  BFS (with a budget instead of distance)
//  naturally produces the reachable set in O(V+E) without a heap.
//  Dijkstra is called separately to reconstruct the specific path
//  the unit actually walks.
// ============================================================

using System.Collections.Generic;
using HexTactics.Core;
using HexTactics.Data;
using HexTactics.Grid;
using HexTactics.Units;

namespace HexTactics.Pathfinding
{
    public static class BFSPathfinder
    {
        // ── Public entry points ─────────────────────────────

        /// <summary>
        /// Flood-fill reachable tiles for a unit's <b>movement range</b>.
        /// Populates TileSetPathing channels 0, 1, and 3.
        /// </summary>
        /// <param name="pathing">The shared pathing data grid.</param>
        /// <param name="origin">Starting tile coordinate.</param>
        /// <param name="movementBudget">Unit's Movement stat.</param>
        /// <param name="movementType">Determines terrain cost channel.</param>
        /// <param name="positioning">Friendly/hostile occupancy map.</param>
        /// <param name="isAI">AI units block tiles occupied by friendlies
        ///   instead of hostiles.</param>
        public static void ComputeMovementRange(
            TileSetPathing  pathing,
            HexCoord        origin,
            int             movementBudget,
            MovementType    movementType,
            PositioningMap  positioning,
            bool            isAI = false)
        {
            pathing.ClearPathingChannels();

            // budget = movement + 1  (so the origin itself == full budget,
            // a tile 1 step away == budget - cost)
            int startBudget = movementBudget + 1;

            // ── Seed the origin ────────────────────────────────
            int queueId = 1;
            pathing.Write(origin.Row, origin.Col, PathingChannel.RemainingBudget, startBudget);
            pathing.Write(origin.Row, origin.Col, PathingChannel.QueueIndex,      0);
            pathing.Write(origin.Row, origin.Col, PathingChannel.ParentPointer,   0);

            // The pathing queue mirrors PathingQueue in CF.
            // We store (row, col) pairs indexed by queueId.
            var queue = new List<HexCoord> { origin };
            int head  = 0;

            // ── BFS loop ───────────────────────────────────────
            while (head < queue.Count)
            {
                HexCoord current = queue[head++];
                int currentBudget    = pathing.RemainingBudget(current.Row, current.Col);
                int currentQueueIdx  = pathing.Read(current.Row, current.Col, PathingChannel.QueueIndex);
                int currentElevation = pathing.Elevation(current.Row, current.Col);

                foreach (HexCoord neighbor in current.GetNeighbors())
                {
                    if (!pathing.InBounds(neighbor.Row, neighbor.Col)) continue;

                    EvaluateTile(
                        pathing, current, neighbor,
                        currentBudget, currentQueueIdx, currentElevation,
                        movementType, positioning, isAI,
                        CombatPhase.MoveRange,
                        attackRange: 0,
                        ref queueId, queue);
                }
            }
        }

        /// <summary>
        /// Flood-fill reachable tiles for an <b>attack, magic, or summon range</b>.
        /// Mostly the same as movement but ignores unit occupancy.
        /// </summary>
        public static void ComputeAbilityRange(
            TileSetPathing pathing,
            HexCoord       origin,
            int            range,
            CombatPhase    phase,
            AttackKind     attackKind,
            PositioningMap positioning)
        {
            pathing.ClearPathingChannels();

            int startBudget = range + 1;
            int queueId     = 1;
            pathing.Write(origin.Row, origin.Col, PathingChannel.RemainingBudget, startBudget);
            pathing.Write(origin.Row, origin.Col, PathingChannel.QueueIndex,      0);
            pathing.Write(origin.Row, origin.Col, PathingChannel.ParentPointer,   0);

            var queue = new List<HexCoord> { origin };
            int head  = 0;

            while (head < queue.Count)
            {
                HexCoord current = queue[head++];
                int currentBudget   = pathing.RemainingBudget(current.Row, current.Col);
                int currentQueueIdx = pathing.Read(current.Row, current.Col, PathingChannel.QueueIndex);
                int currentEle      = pathing.Elevation(current.Row, current.Col);

                foreach (HexCoord neighbor in current.GetNeighbors())
                {
                    if (!pathing.InBounds(neighbor.Row, neighbor.Col)) continue;

                    EvaluateAbilityTile(
                        pathing, current, neighbor,
                        currentBudget, currentQueueIdx, currentEle,
                        phase, attackKind, positioning,
                        ref queueId, queue);
                }
            }
        }

        // ── Core evaluation (movement) ──────────────────────
        // Direct port of globalPathfinding.evaluationRules.EvaluateTile.
        // Each MovementType corresponds to one of the four CF rule blocks.
        private static void EvaluateTile(
            TileSetPathing  pathing,
            HexCoord        current,
            HexCoord        target,
            int             currentBudget,
            int             currentQueueIdx,
            int             currentElevation,
            MovementType    movementType,
            PositioningMap  positioning,
            bool            isAI,
            CombatPhase     phase,
            int             attackRange,
            ref int         queueId,
            List<HexCoord>  queue)
        {
            int targetRow = target.Row;
            int targetCol = target.Col;
            int targetEle = pathing.Elevation(targetRow, targetCol);

            // ── Shared guard: tile must exist in the grid ──
            int terrainCost = GetTerrainCost(pathing, target, movementType);
            if (terrainCost <= 0) return;                         // impassable

            // ── Air movement: flat cost, no elevation check ─
            if (movementType == MovementType.Air)
            {
                if (terrainCost == TerrainConst.ImpassableObstacle) return;
                int newBudget = currentBudget - 1;
                if (newBudget <= pathing.RemainingBudget(targetRow, targetCol)) return;

                CommitNode(pathing, target, newBudget, queueId, currentQueueIdx, queue);
                queueId++;
                return;
            }

            // ── Ground / Amphibious / Fire: check elevation ─
            if (!HexCoord.ElevationTraversable(currentElevation, targetEle)) return;

            int cost       = terrainCost;
            int newBgt     = currentBudget - cost;
            int existingBgt = pathing.RemainingBudget(targetRow, targetCol);

            if (newBgt <= existingBgt) return;    // not an improvement

            // ── Occupancy check (only for movement range) ───
            // Friendly units (prefix "F") block the AI.
            // Hostile units (prefix "H") block the player.
            string prefix = positioning.GetPrefix(targetRow, targetCol);
            bool blocked  = isAI
                ? prefix == PositioningPrefix.Friendly
                : prefix == PositioningPrefix.Hostile;

            if (blocked) return;

            CommitNode(pathing, target, newBgt, queueId, currentQueueIdx, queue);
            queueId++;
        }

        // ── Core evaluation (ability range) ─────────────────
        private static void EvaluateAbilityTile(
            TileSetPathing  pathing,
            HexCoord        current,
            HexCoord        target,
            int             currentBudget,
            int             currentQueueIdx,
            int             currentEle,
            CombatPhase     phase,
            AttackKind      attackKind,
            PositioningMap  positioning,
            ref int         queueId,
            List<HexCoord>  queue)
        {
            int targetRow = target.Row;
            int targetCol = target.Col;
            int targetEle = pathing.Elevation(targetRow, targetCol);

            int groundPenalty = pathing.GroundPenalty(targetRow, targetCol);
            if (groundPenalty <= 0) return;
            if (groundPenalty == TerrainConst.ImpassableObstacle) return;

            // AoE (ATTACK_KIND_ALL) ignores elevation
            bool elevationOk = attackKind == AttackKind.All
                || HexCoord.ElevationTraversable(currentEle, targetEle);
            if (!elevationOk) return;

            int newBudget = currentBudget - 1;
            if (newBudget <= pathing.RemainingBudget(targetRow, targetCol)) return;

            CommitNode(pathing, target, newBudget, queueId, currentQueueIdx, queue);
            queueId++;
        }

        // ── Write a node into the pathing grid + queue ──────
        private static void CommitNode(
            TileSetPathing pathing,
            HexCoord       target,
            int            newBudget,
            int            queueId,
            int            parentQueueIdx,
            List<HexCoord> queue)
        {
            pathing.Write(target.Row, target.Col, PathingChannel.RemainingBudget, newBudget);
            pathing.Write(target.Row, target.Col, PathingChannel.QueueIndex,      queueId);
            pathing.Write(target.Row, target.Col, PathingChannel.ParentPointer,   parentQueueIdx);
            queue.Add(target);
        }

        // ── Terrain cost by movement type ───────────────────
        private static int GetTerrainCost(
            TileSetPathing pathing,
            HexCoord       target,
            MovementType   movementType)
        {
            return movementType switch
            {
                MovementType.Ground     => pathing.GroundPenalty(target.Row, target.Col),
                MovementType.Air        => pathing.GroundPenalty(target.Row, target.Col),
                MovementType.Amphibious => pathing.WaterPenalty(target.Row, target.Col),
                MovementType.Fire       => pathing.FirePenalty(target.Row, target.Col),
                _                      => 0,
            };
        }
    }
}
