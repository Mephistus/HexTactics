// ============================================================
//  TurnManager.cs
//  Conditional Turn Battle (CTB) system.
//
//  Mirrors the CF events under "⏳ CLOCK: CTB Turn Management"
//  → "CTB Speed Calculator".
//
//  ALGORITHM
//  ─────────
//  Every unit has a TurnWait counter starting at 100.
//  Each simulated "tick" subtracts the unit's MovementSpeed.
//  The first unit whose TurnWait drops to ≤ 0 takes the next turn.
//  If the simulation runs more than 5000 ticks without finding a
//  unit, something is wrong (all units are dead).
// ============================================================

using System.Collections.Generic;
using System.Linq;
using HexTactics.Units;
using UnityEngine;

namespace HexTactics.Combat
{
    public class TurnManager : MonoBehaviour
    {
        [SerializeField] private int maxSimulationTicks = 5000;

        // ── Events ────────────────────────────────────────────
        public event System.Action<Unit> OnTurnStart;

        // ── Find the next unit whose turn it is ──────────────
        /// <summary>
        /// Simulates CTB ticks until a unit's TurnWait reaches ≤ 0
        /// and returns that unit.  Mirrors the CF "this.TimeTick" loop.
        /// </summary>
        public Unit FindNextUnit(IReadOnlyList<Unit> allUnits)
        {
            // Working copies so we don't mutate the real values yet.
            var waits = allUnits
                .Where(u => !u.IsDead && u.HP > 0)
                .ToDictionary(u => u, u => u.TurnWait);

            for (int tick = 0; tick < maxSimulationTicks; tick++)
            {
                foreach (var unit in waits.Keys.ToList())
                {
                    if (waits[unit] <= 0) continue;
                    waits[unit] -= unit.MovementSpeed;

                    if (waits[unit] <= 0)
                    {
                        // Found the next unit — commit the wait values.
                        foreach (var kv in waits)
                            kv.Key.TurnWait = kv.Value;

                        return unit;
                    }
                }
            }

            Debug.LogWarning("TurnManager: could not find next unit in simulation.");
            return null;
        }

        // ── End-of-turn reset ─────────────────────────────────
        /// <summary>
        /// Resets the current unit's TurnWait to 100 and clears its
        /// CurrentUnit flag.  Call this when a turn ends.
        /// </summary>
        public void EndTurn(Unit unit)
        {
            unit.TurnWait     = 100;
            unit.IsCurrentUnit = false;
            unit.IsTarget      = false;
            unit.IsTargetDest  = false;
        }

        // ── Ward mana tick ────────────────────────────────────
        /// <summary>
        /// At the start of each new turn, ward tiles controlled by the
        /// current team restore 10 MP to summoner units on that team.
        /// Mirrors "ctbTurnManagement.turnTransition.WardManaAdd".
        /// </summary>
        public void ProcessWardMana(
            IReadOnlyList<Unit>    allUnits,
            IReadOnlyList<HexTile> wardTiles)
        {
            foreach (var tile in wardTiles)
            {
                if (tile.TeamColor == 0) continue;
                if (tile.WardTimeout > 0) { tile.WardTimeout--; continue; }

                // Find a summoner on that team and give 10 MP.
                foreach (var unit in allUnits)
                {
                    if (unit.IsSummoner && unit.TeamColor == tile.TeamColor)
                    {
                        unit.MP = Mathf.Min(unit.MP + 10, unit.MaxMP);
                        tile.WardTimeout = 3;
                    }
                }
            }
        }
    }

    // ── HexTile stub used by TurnManager ─────────────────────
    // The full HexTile class lives in Grid/HexTile.cs
    public partial class HexTile
    {
        public bool IsWard    { get; set; }
        public int  TeamColor { get; set; }
        public int  WardTimeout { get; set; }
    }
}
