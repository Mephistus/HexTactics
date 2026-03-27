// ============================================================
//  CombatManager.cs
//  Phase-based state machine that drives the entire battle.
//
//  Mirrors the top-level event groups from the CF source:
//    • ⚔️ STATE: Combat Phases
//    • ⏳ CLOCK: CTB Turn Management → Phase Controller
//
//  Each public method corresponds to a timer event or player
//  input that fires a state transition.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using HexTactics.Core;
using HexTactics.Data;
using HexTactics.Grid;
using HexTactics.Input;
using HexTactics.Pathfinding;
using HexTactics.Units;
using HexTactics.AI;
using HexTactics.UI;
using UnityEngine;

namespace HexTactics.Combat
{
    public class CombatManager : MonoBehaviour
    {
        // ── Inspector references ─────────────────────────────
        [SerializeField] private HexGrid        hexGrid;
        [SerializeField] private TurnManager    turnManager;
        [SerializeField] private ActionMenu     actionMenu;
        [SerializeField] private HexMarkerManager markerManager;
        [SerializeField] private AIController   aiController;
        [SerializeField] private InputHandler   inputHandler;

        // ── Runtime state ────────────────────────────────────
        public CombatPhase Phase           { get; private set; } = CombatPhase.Idle;
        public Unit        CurrentUnit     { get; private set; }
        public TileSetPathing Pathing      { get; private set; }
        public PositioningMap Positioning  { get; private set; }

        // Pathing query parameters (mirrors GeneralValues).
        public int  MovementStrength           { get; private set; }
        public int  CurrentPathingRow          { get; private set; }
        public int  CurrentPathingCol          { get; private set; }
        public int  OriginalPathingRow         { get; private set; }
        public int  OriginalPathingCol         { get; private set; }
        public int  DestinationRow             { get; private set; }
        public int  DestinationCol             { get; private set; }
        public int  CurrentPathNode            { get; private set; }

        private List<Unit>      _allUnits;
        private List<HexCoord>  _bfsQueue;

        // ── Initialisation ───────────────────────────────────
        public void Initialise(List<Unit> allUnits, TileSetPathing pathing,
                               PositioningMap positioning)
        {
            _allUnits   = allUnits;
            Pathing     = pathing;
            Positioning = positioning;
            _bfsQueue   = new List<HexCoord>();
        }

        // ════════════════════════════════════════════════════
        //  TURN LIFECYCLE
        // ════════════════════════════════════════════════════

        /// <summary>End the current turn and find the next unit.</summary>
        public IEnumerator EndTurn()
        {
            turnManager.EndTurn(CurrentUnit);
            markerManager.ClearAll();
            ResetPathingGrid();

            // CTB: simulate ticks until next unit is ready.
            Unit next = turnManager.FindNextUnit(_allUnits);
            if (next == null) yield break;

            next.IsCurrentUnit = true;
            CurrentUnit        = next;

            yield return StartCoroutine(StartTurn(next));
        }

        private IEnumerator StartTurn(Unit unit)
        {
            // Camera pan to unit.
            SetPhase(CombatPhase.CameraMove);
            yield return new WaitForSeconds(0.5f);    // camera settle

            SetPhase(CombatPhase.Idle);

            if (unit.IsAI)
                StartCoroutine(aiController.TakeTurn(unit, this));
        }

        // ════════════════════════════════════════════════════
        //  PHASE: MOVEMENT (Human)
        // ════════════════════════════════════════════════════

        /// <summary>
        /// Player clicked on the current unit's tile → show move range.
        /// Mirrors: "User clicks with left button on Red Player Spot".
        /// </summary>
        public void OnPlayerClickUnit()
        {
            if (Phase != CombatPhase.Idle) return;
            if (CurrentUnit == null || CurrentUnit.IsAI) return;

            ResetPathingGrid();
            MovementStrength    = CurrentUnit.Movement + 1;
            CurrentPathingRow   = CurrentUnit.Row;
            CurrentPathingCol   = CurrentUnit.Col;
            OriginalPathingRow  = CurrentUnit.Row;
            OriginalPathingCol  = CurrentUnit.Col;
            _bfsQueue.Clear();

            // Seed origin.
            Pathing.Write(CurrentPathingRow, CurrentPathingCol,
                          PathingChannel.RemainingBudget, MovementStrength);

            // ★ BFS flood fill.
            BFSPathfinder.ComputeMovementRange(
                Pathing,
                new HexCoord(CurrentUnit.Row, CurrentUnit.Col),
                CurrentUnit.Movement,
                CurrentUnit.MovementType,
                Positioning,
                isAI: false);

            SetPhase(CombatPhase.MoveRange);
            markerManager.ShowMoveMarkers(Pathing, hexGrid);
        }

        /// <summary>
        /// Player clicked a reachable tile → move there.
        /// Mirrors: MOVE RANGE PHASE + MOUSESTATE=3 + budget > 0.
        /// </summary>
        public void OnPlayerClickMoveTile(HexCoord destination)
        {
            if (Phase != CombatPhase.MoveRange) return;
            int budget = Pathing.RemainingBudget(destination.Row, destination.Col);
            if (budget <= 0) return;

            DestinationRow = destination.Row;
            DestinationCol = destination.Col;

            // Update positioning strings.
            Positioning.Clear(OriginalPathingRow, OriginalPathingCol);
            Positioning.Set(destination.Row, destination.Col,
                            PositioningPrefix.Friendly, CurrentUnit.UnitId);

            CurrentUnit.Row = destination.Row;
            CurrentUnit.Col = destination.Col;

            // ★ Dijkstra path reconstruction.
            CurrentPathNode = Pathing.Read(
                destination.Row, destination.Col, PathingChannel.ParentPointer);
            List<HexCoord> path = DijkstraPathfinder.ReconstructPath(
                Pathing, destination, _bfsQueue);

            markerManager.ClearAll();
            SetPhase(CombatPhase.Move);

            StartCoroutine(WalkAlongPath(path));
        }

        private IEnumerator WalkAlongPath(List<HexCoord> path)
        {
            foreach (var step in path)
            {
                Vector3 worldPos = hexGrid.TileToWorld(step);
                float elapsed = 0f;
                Vector3 start = CurrentUnit.transform.position;
                while (elapsed < 0.18f)
                {
                    elapsed += Time.deltaTime;
                    CurrentUnit.transform.position =
                        Vector3.Lerp(start, worldPos, elapsed / 0.18f);
                    yield return null;
                }
                CurrentUnit.transform.position = worldPos;
            }

            SetPhase(CombatPhase.Act);
            OnEnterActPhase();
        }

        // ════════════════════════════════════════════════════
        //  PHASE: ACT  (action menu)
        // ════════════════════════════════════════════════════

        private void OnEnterActPhase()
        {
            if (CurrentUnit.IsAI)
            {
                // AI skips menu — handled by AIController.
                return;
            }
            actionMenu.Show(CurrentUnit);
        }

        public void OnActionAttack()
        {
            actionMenu.Hide();
            ComputeAttackRange();
        }

        public void OnActionMagic()
        {
            actionMenu.Hide();
            ComputeMagicRange();
        }

        public void OnActionWait()
        {
            actionMenu.Hide();
            StartCoroutine(EndTurn());
        }

        public void OnActionCancel()
        {
            actionMenu.Hide();
            // Return unit to original tile.
            Positioning.Clear(DestinationRow, DestinationCol);
            Positioning.Set(OriginalPathingRow, OriginalPathingCol,
                            PositioningPrefix.Friendly, CurrentUnit.UnitId);
            CurrentUnit.Row = OriginalPathingRow;
            CurrentUnit.Col = OriginalPathingCol;
            SetPhase(CombatPhase.Idle);
        }

        // ════════════════════════════════════════════════════
        //  PHASE: ATTACK / MAGIC
        // ════════════════════════════════════════════════════

        private void ComputeAttackRange()
        {
            ResetPathingGrid();
            BFSPathfinder.ComputeAbilityRange(
                Pathing,
                new HexCoord(CurrentUnit.Row, CurrentUnit.Col),
                CurrentUnit.AttackRange,
                CombatPhase.Attack,
                CurrentUnit.AttackKind,
                Positioning);

            SetPhase(CombatPhase.Attack);
            markerManager.ShowAttackMarkers(Pathing, hexGrid);
        }

        private void ComputeMagicRange()
        {
            ResetPathingGrid();
            BFSPathfinder.ComputeAbilityRange(
                Pathing,
                new HexCoord(CurrentUnit.Row, CurrentUnit.Col),
                CurrentUnit.MagicRange,
                CombatPhase.Magic,
                CurrentUnit.MagicKind,
                Positioning);

            SetPhase(CombatPhase.Magic);
            markerManager.ShowAttackMarkers(Pathing, hexGrid);
        }

        /// <summary>Player clicked a target tile during attack/magic.</summary>
        public void OnPlayerClickTarget(HexCoord targetCoord, Unit targetUnit)
        {
            if (Phase != CombatPhase.Attack && Phase != CombatPhase.Magic) return;

            targetUnit.IsTarget = true;

            int damage;
            if (Phase == CombatPhase.Attack)
            {
                bool isBack = IsBackAttack(CurrentUnit, targetUnit);
                damage = DamageCalculator.ComputeAttackDamage(CurrentUnit, targetUnit, isBack);
            }
            else
            {
                damage = DamageCalculator.ComputeMagicDamage(CurrentUnit, targetUnit);
                CurrentUnit.MP -= CurrentUnit.MagicMPCost;
            }

            DamageCalculator.ApplyDamage(targetUnit, damage);
            targetUnit.IsTarget = false;
            markerManager.ClearAll();

            StartCoroutine(EndTurn());
        }

        // ════════════════════════════════════════════════════
        //  HELPERS
        // ════════════════════════════════════════════════════

        private bool IsBackAttack(Unit attacker, Unit defender)
            => attacker.Direction == defender.Direction;

        private void SetPhase(CombatPhase phase)
        {
            Phase = phase;
            Debug.Log($"[Combat] Phase → {phase}");
        }

        private void ResetPathingGrid()
        {
            Pathing.ClearPathingChannels();
            _bfsQueue.Clear();
        }
    }
}
