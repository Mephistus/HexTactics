// ============================================================
//  HexMarkerManager.cs
//  Spawns and destroys PathMarker overlay sprites to show
//  movement range, attack range, etc.
//  Mirrors "✨ FX → Hex Visualization & Markers" from CF.
// ============================================================

using HexTactics.Data;
using HexTactics.Grid;
using HexTactics.Core;
using System.Collections.Generic;
using UnityEngine;

namespace HexTactics.UI
{
    public class HexMarkerManager : MonoBehaviour
    {
        [SerializeField] private GameObject moveMarkerPrefab;
        [SerializeField] private GameObject attackMarkerPrefab;

        private readonly List<GameObject> _activeMarkers = new List<GameObject>();

        // ── Move range markers (blue tiles) ──────────────────
        /// <summary>
        /// Highlights every tile with RemainingBudget > 0
        /// that is passable and not blocked by a friendly unit.
        /// Mirrors "visualsPolish.hexVisualizationMarkers.PlaceMarkersVisual".
        /// </summary>
        public void ShowMoveMarkers(TileSetPathing pathing, HexGrid grid)
        {
            ClearAll();
            for (int r = 0; r < pathing.Rows; r++)
            for (int c = 0; c < pathing.Cols; c++)
            {
                int budget  = pathing.RemainingBudget(r, c);
                int ground  = pathing.GroundPenalty(r, c);
                if (budget <= 0) continue;
                if (ground == TerrainConst.PassableObstacle)   continue;
                if (ground == TerrainConst.ImpassableObstacle) continue;

                SpawnMarker(moveMarkerPrefab, grid.TileToWorld(r, c));
            }
        }

        // ── Attack / magic / summon markers (red tiles) ──────
        /// <summary>
        /// Highlights every tile with RemainingBudget > 0 that
        /// is within ability range.
        /// Mirrors "PlaceAttackMarkersVisual".
        /// </summary>
        public void ShowAttackMarkers(TileSetPathing pathing, HexGrid grid)
        {
            ClearAll();
            for (int r = 0; r < pathing.Rows; r++)
            for (int c = 0; c < pathing.Cols; c++)
            {
                int budget = pathing.RemainingBudget(r, c);
                int ground = pathing.GroundPenalty(r, c);
                if (budget <= 0) continue;
                if (ground == TerrainConst.ImpassableObstacle) continue;
                if (ground == TerrainConst.PassableObstacle)   continue;

                SpawnMarker(attackMarkerPrefab, grid.TileToWorld(r, c));
            }
        }

        // ── Cleanup ───────────────────────────────────────────
        /// <summary>Destroys all active markers. Mirrors CleanMarkersVisual.</summary>
        public void ClearAll()
        {
            foreach (var m in _activeMarkers)
                if (m != null) Destroy(m);
            _activeMarkers.Clear();
        }

        // ── Internal ─────────────────────────────────────────
        private void SpawnMarker(GameObject prefab, Vector3 worldPos)
        {
            if (prefab == null) return;
            var go = Instantiate(prefab, worldPos + Vector3.back * 0.1f,
                                 Quaternion.identity, transform);
            _activeMarkers.Add(go);
        }
    }
}
