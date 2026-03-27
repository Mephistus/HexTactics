// ============================================================
//  AIController.cs
//  Drives the AI turn: score map → pick best tile → move → act.
//
//  Mirrors:
//   • ║ 🧠 AI: Brain & Logic → AI Boot & Goal Setting
//   • Heatmap Engine
//   • Movement Range Setup
//   • Decision Maker
//   • Execution
// ============================================================

using System.Collections;
using System.Collections.Generic;
using HexTactics.Combat;
using HexTactics.Core;
using HexTactics.Data;
using HexTactics.Grid;
using HexTactics.Pathfinding;
using HexTactics.Units;
using UnityEngine;

namespace HexTactics.AI
{
    public class AIController : MonoBehaviour
    {
        [SerializeField] private float thinkDelay = 1.0f;   // pause so player can see

        // ── AI turn entry ─────────────────────────────────────
        public IEnumerator TakeTurn(Unit unit, CombatManager combat)
        {
            yield return new WaitForSeconds(thinkDelay);

            // 1. Build heatmap from all ward / objective tiles.
            int[,] scoreMap = AIHeatmap.BuildScoreMap(
                combat.Pathing,
                unit.MovementType,
                unit,
                combat.Positioning);

            // 2. Compute AI movement range via BFS.
            BFSPathfinder.ComputeMovementRange(
                combat.Pathing,
                new HexCoord(unit.Row, unit.Col),
                unit.Movement,
                unit.MovementType,
                combat.Positioning,
                isAI: true);

            // 3. Find the reachable tile with the highest score.
            HexCoord bestTile     = new HexCoord(unit.Row, unit.Col);
            int      bestScore    = 0;

            for (int r = 0; r < combat.Pathing.Rows; r++)
            for (int c = 0; c < combat.Pathing.Cols; c++)
            {
                int budget = combat.Pathing.RemainingBudget(r, c);
                int ground = combat.Pathing.GroundPenalty(r, c);
                int score  = scoreMap[r, c];

                if (budget <= 0) continue;
                if (ground == TerrainConst.ImpassableObstacle) continue;
                if (ground == TerrainConst.PassableObstacle)   continue;
                if (score <= bestScore) continue;

                bestScore = score;
                bestTile  = new HexCoord(r, c);
            }

            yield return new WaitForSeconds(0.5f);

            // 4. Commit move.
            if (bestTile != new HexCoord(unit.Row, unit.Col))
            {
                List<HexCoord> path = DijkstraPathfinder.ReconstructPath(
                    combat.Pathing, bestTile, new List<HexCoord>());

                yield return StartCoroutine(MoveAlongPath(unit, path, combat.Pathing));
            }

            // 5. Act (attack if anyone is in range, otherwise wait).
            yield return StartCoroutine(AIAct(unit, combat));
        }

        private IEnumerator MoveAlongPath(
            Unit unit, List<HexCoord> path, TileSetPathing pathing)
        {
            HexGrid grid = FindObjectOfType<HexGrid>();
            foreach (var step in path)
            {
                if (grid == null) break;
                Vector3 dest   = grid.TileToWorld(step);
                float   elapsed = 0f;
                Vector3 start  = unit.transform.position;
                while (elapsed < 0.18f)
                {
                    elapsed += Time.deltaTime;
                    unit.transform.position = Vector3.Lerp(start, dest, elapsed / 0.18f);
                    yield return null;
                }
                unit.transform.position = dest;
            }
            if (path.Count > 0)
            {
                unit.Row = path[path.Count - 1].Row;
                unit.Col = path[path.Count - 1].Col;
            }
        }

        private IEnumerator AIAct(Unit unit, CombatManager combat)
        {
            yield return new WaitForSeconds(0.3f);
            // End the turn (attack logic can be extended here).
            yield return StartCoroutine(combat.EndTurn());
        }
    }

    // ============================================================
    //  AIHeatmap.cs  (same file for cohesion)
    //
    //  Builds a score map indicating how attractive each tile is.
    //  Ward tiles are seeded with a high score and Dijkstra spreads
    //  the value outward, discounted by movement cost.
    //  This mirrors "AI Boot & Goal Setting" and "Heatmap Engine".
    // ============================================================
    public static class AIHeatmap
    {
        private const int WardScore = 50;   // AI_Score_WardTile

        /// <summary>
        /// Returns a [rows, cols] array of AI attractiveness scores.
        /// Higher = more desirable tile to move to.
        /// </summary>
        public static int[,] BuildScoreMap(
            TileSetPathing  pathing,
            MovementType    movementType,
            Unit            unit,
            PositioningMap  positioning)
        {
            int[,] scoreMap = new int[pathing.Rows, pathing.Cols];

            // Collect all ward tiles that belong to the enemy team.
            var wardTiles = FindEnemyWardTiles(unit, pathing);

            // For each ward tile seed a Dijkstra spread.
            int[,] costMap = new int[pathing.Rows, pathing.Cols];
            foreach (var wardCoord in wardTiles)
            {
                DijkstraPathfinder.ComputeCostMap(
                    pathing, wardCoord, WardScore, movementType, costMap);

                // Merge: take the maximum score per tile.
                for (int r = 0; r < pathing.Rows; r++)
                for (int c = 0; c < pathing.Cols; c++)
                    scoreMap[r, c] = Mathf.Max(scoreMap[r, c], costMap[r, c]);
            }

            // Zero out tiles occupied by friendly units (can't land there).
            for (int r = 0; r < pathing.Rows; r++)
            for (int c = 0; c < pathing.Cols; c++)
            {
                string prefix = positioning.GetPrefix(r, c);
                if (prefix == PositioningPrefix.Hostile)
                    scoreMap[r, c] = 0;
            }

            return scoreMap;
        }

        // In a real project this would query the HexGrid for tiles
        // tagged as wards belonging to the opposing team.
        private static List<HexCoord> FindEnemyWardTiles(
            Unit unit, TileSetPathing pathing)
        {
            // Placeholder: return empty list.
            // Wire this up to HexGrid.GetWardTiles(enemyTeamColor).
            return new List<HexCoord>();
        }
    }
}
