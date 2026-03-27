// ============================================================
//  GameManager.cs
//  Singleton that owns references to all major systems and
//  bootstraps the battle.
// ============================================================

using System.Collections.Generic;
using HexTactics.Combat;
using HexTactics.Data;
using HexTactics.Grid;
using HexTactics.Units;
using UnityEngine;

namespace HexTactics.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        // ── Inspector ────────────────────────────────────────
        [SerializeField] private HexGrid       hexGrid;
        [SerializeField] private CombatManager combatManager;
        [SerializeField] private TurnManager   turnManager;

        [Header("Starting Units")]
        [SerializeField] private UnitStats witchStats;
        [SerializeField] private UnitStats knightStats;

        // ── Runtime ──────────────────────────────────────────
        private TileSetPathing  _pathing;
        private PositioningMap  _positioning;
        private List<Unit>      _allUnits;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start() => InitialiseBattle();

        private void InitialiseBattle()
        {
            _pathing     = new TileSetPathing(hexGrid.Rows, hexGrid.Cols);
            _positioning = new PositioningMap(hexGrid.Rows, hexGrid.Cols);
            _allUnits    = new List<Unit>();

            // Seed tile terrain data from the hex grid.
            foreach (var tile in hexGrid.AllTiles())
            {
                _pathing.Write(tile.Row, tile.Col, PathingChannel.GroundPenalty, tile.GroundPenalty);
                _pathing.Write(tile.Row, tile.Col, PathingChannel.WaterPenalty,  tile.WaterPenalty);
                _pathing.Write(tile.Row, tile.Col, PathingChannel.FirePenalty,   tile.FirePenalty);
                _pathing.Write(tile.Row, tile.Col, PathingChannel.Elevation,     tile.Plane);
                _pathing.Write(tile.Row, tile.Col, PathingChannel.TileID,        tile.TileId);
            }

            // Spawn starting units (placeholder positions).
            SpawnUnit(witchStats,  row: 5,  col: 5,  teamColor: 1, id: 1, isAI: false);
            SpawnUnit(knightStats, row: 5,  col: 7,  teamColor: 1, id: 2, isAI: false);

            combatManager.Initialise(_allUnits, _pathing, _positioning);
            StartCoroutine(combatManager.EndTurn());   // triggers first turn
        }

        private void SpawnUnit(UnitStats stats, int row, int col,
                               int teamColor, int id, bool isAI)
        {
            var go   = new GameObject(stats.unitName);
            var unit = go.AddComponent<Unit>();
            unit.Initialise(stats, id, teamColor);
            unit.Row = row;
            unit.Col = col;
            unit.IsAI = isAI;

            _positioning.Set(row, col, PositioningPrefix.Friendly, id);
            _allUnits.Add(unit);

            go.transform.position = hexGrid.TileToWorld(row, col);
        }
    }
}
