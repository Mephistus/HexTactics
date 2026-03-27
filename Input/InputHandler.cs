// ============================================================
//  InputHandler.cs
//  Translates raw mouse input into game actions.
//
//  Mirrors "║ 🎮 INPUT: Global Controls"
//   → Drag & Click Interpreter  (MOUSEDRAG / MOUSESTATE logic)
//   → Mouse Position & Cursors
// ============================================================

using HexTactics.Combat;
using HexTactics.Core;
using HexTactics.Grid;
using HexTactics.Units;
using UnityEngine;

namespace HexTactics.Input
{
    public class InputHandler : MonoBehaviour
    {
        // ── Inspector ────────────────────────────────────────
        [SerializeField] private CombatManager combat;
        [SerializeField] private HexGrid       hexGrid;
        [SerializeField] private Camera        mainCamera;

        // ── Mouse state (mirrors MOUSEDRAG / MOUSESTATE in CF) ─
        private MouseState _mouseState  = MouseState.Released;
        private int        _mouseDrag   = 0;
        private const int  DragThreshold = 10;

        // ── Cursor tracking ──────────────────────────────────
        private HexCoord   _hoveredTile;

        private void Update()
        {
            UpdateHover();
            UpdateDragState();
            HandleClick();
            HandleRightClick();
        }

        // ── Hover ────────────────────────────────────────────
        private void UpdateHover()
        {
            Vector3 worldPos = mainCamera.ScreenToWorldPoint(
                new Vector3(UnityEngine.Input.mousePosition.x,
                            UnityEngine.Input.mousePosition.y, 0f));
            _hoveredTile = hexGrid.WorldToTile(worldPos);
        }

        // ── Drag / click discriminator ────────────────────────
        // Mirrors the CF MOUSEDRAG counter:
        //   Hold left button over a path marker → drag (scroll map).
        //   Short press (drag ≤ 10) → treat as a click.
        private void UpdateDragState()
        {
            if (UnityEngine.Input.GetMouseButton(0))
            {
                _mouseDrag++;
                _mouseState = _mouseDrag > DragThreshold
                    ? MouseState.Held
                    : MouseState.Pressed;
            }
            else
            {
                if (_mouseDrag > 0 && _mouseDrag <= DragThreshold)
                    _mouseState = MouseState.Clicked;   // short release = click
                else if (_mouseDrag > DragThreshold)
                    _mouseState = MouseState.Released;

                _mouseDrag = 0;
            }
        }

        // ── Left click dispatch ──────────────────────────────
        private void HandleClick()
        {
            if (_mouseState != MouseState.Clicked) return;
            _mouseState = MouseState.Released;

            CombatPhase phase = combat.Phase;

            switch (phase)
            {
                case CombatPhase.Idle:
                    // Did the player click their own unit?
                    if (combat.CurrentUnit != null
                     && combat.CurrentUnit.Row == _hoveredTile.Row
                     && combat.CurrentUnit.Col == _hoveredTile.Col
                     && !combat.CurrentUnit.IsAI)
                    {
                        combat.OnPlayerClickUnit();
                    }
                    break;

                case CombatPhase.MoveRange:
                    // Clicked a reachable tile → move there.
                    int budget = combat.Pathing.RemainingBudget(
                        _hoveredTile.Row, _hoveredTile.Col);
                    if (budget > 0)
                        combat.OnPlayerClickMoveTile(_hoveredTile);
                    break;

                case CombatPhase.Attack:
                case CombatPhase.Magic:
                    // Clicked a tile that has a valid target on it.
                    int abilityBudget = combat.Pathing.RemainingBudget(
                        _hoveredTile.Row, _hoveredTile.Col);
                    if (abilityBudget > 0)
                    {
                        Unit target = FindUnitAt(_hoveredTile);
                        if (target != null && target != combat.CurrentUnit)
                            combat.OnPlayerClickTarget(_hoveredTile, target);
                    }
                    break;
            }
        }

        // ── Right click = cancel ─────────────────────────────
        private void HandleRightClick()
        {
            if (!UnityEngine.Input.GetMouseButtonDown(1)) return;

            switch (combat.Phase)
            {
                case CombatPhase.MoveRange:
                case CombatPhase.Act:
                case CombatPhase.Attack:
                case CombatPhase.Magic:
                case CombatPhase.Summon:
                case CombatPhase.SummonSelect:
                    combat.OnActionCancel();
                    break;
            }
        }

        // ── Utility ──────────────────────────────────────────
        private Unit FindUnitAt(HexCoord coord)
        {
            foreach (var unit in FindObjectsOfType<Unit>())
                if (unit.Row == coord.Row && unit.Col == coord.Col)
                    return unit;
            return null;
        }
    }
}
