// ============================================================
//  Unit.cs
//  Runtime MonoBehaviour for every unit on the board
//  (player characters AND summoned spirits AND AI units).
//
//  Mirrors the alterable values of "Group.Radar Enemies" and all
//  sub-groups from the CF source.
// ============================================================

using HexTactics.Core;
using UnityEngine;

namespace HexTactics.Units
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class Unit : MonoBehaviour
    {
        // ── Identity ─────────────────────────────────────────
        public int  UnitId        { get; set; }
        public string UnitName    { get; set; }
        public int  TeamColor     { get; set; }

        // ── Position on the hex grid ─────────────────────────
        public int Row            { get; set; }
        public int Col            { get; set; }
        public int Plane          { get; set; }  // elevation layer

        // ── Base stats (set from UnitStats ScriptableObject) ─
        public int MaxHP          { get; set; }
        public int HP             { get; set; }
        public int MaxMP          { get; set; }
        public int MP             { get; set; }
        public int Attack         { get; set; }
        public int Defense        { get; set; }
        public int MagicPower     { get; set; }
        public int MagicDefense   { get; set; }
        public int Movement       { get; set; }
        public int MovementSpeed  { get; set; }  // CTB speed
        public int AttackRange    { get; set; }
        public int MagicRange     { get; set; }
        public int MagicMPCost    { get; set; }
        public int MPNeed         { get; set; }  // summon cost
        public int MPMaintenance  { get; set; }

        // ── Type flags ───────────────────────────────────────
        public MovementType MovementType  { get; set; }
        public AttackKind   AttackKind    { get; set; }
        public AttackKind   MagicKind     { get; set; }
        public Element      Element       { get; set; }

        // ── Turn flags ───────────────────────────────────────
        public bool IsCurrentUnit   { get; set; }
        public bool IsAI            { get; set; }
        public bool IsSummoner      { get; set; }
        public bool IsHostile       { get; set; }
        public bool IsDead          { get; set; }
        public bool IsTarget        { get; set; }
        public bool IsTargetDest    { get; set; }   // TargetDestination

        // ── CTB turn tracker ─────────────────────────────────
        public int TurnWait         { get; set; }   // countdown to next turn

        // ── Damage calculation scratch ───────────────────────
        public int DamageMath       { get; set; }

        // ── Counters for maintenance ─────────────────────────
        public int CountDownMPMaintenance { get; set; }

        // ── Direction (0-31 CF directions mapped to angle) ───
        public int Direction        { get; set; }

        // ── Initialise from ScriptableObject ─────────────────
        public void Initialise(UnitStats stats, int id, int teamColor)
        {
            UnitId         = id;
            UnitName       = stats.unitName;
            TeamColor      = teamColor;

            MaxHP          = stats.maxHP;
            HP             = stats.maxHP;
            MaxMP          = stats.maxMP;
            MP             = stats.startingMP;
            Attack         = stats.attack;
            Defense        = stats.defense;
            MagicPower     = stats.magicPower;
            MagicDefense   = stats.magicDefense;
            Movement       = stats.movement;
            MovementSpeed  = stats.movementSpeed;
            AttackRange    = stats.attackRange;
            MagicRange     = stats.magicRange;
            MagicMPCost    = stats.magicMPCost;
            MPNeed         = stats.mpNeed;
            MPMaintenance  = stats.mpMaintenance;

            MovementType   = stats.movementType;
            AttackKind     = stats.attackKind;
            MagicKind      = stats.magicKind;
            Element        = stats.element;
            IsAI           = stats.isAI;
            IsSummoner     = stats.isSummoner;

            TurnWait       = 100;
        }
    }
}
