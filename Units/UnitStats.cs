// ============================================================
//  UnitStats.cs
//  ScriptableObject asset that holds base stats for one unit type.
//  Create instances via Assets → Create → HexTactics → UnitStats.
// ============================================================

using HexTactics.Core;
using UnityEngine;

namespace HexTactics.Units
{
    [CreateAssetMenu(menuName = "HexTactics/UnitStats", fileName = "NewUnitStats")]
    public class UnitStats : ScriptableObject
    {
        [Header("Identity")]
        public string     unitName;
        public int        monsterId;    // matches MonsterId constants

        [Header("HP / MP")]
        public int maxHP         = 100;
        public int maxMP         = 50;
        public int startingMP    = 0;

        [Header("Combat")]
        public int attack        = 10;
        public int defense       = 5;
        public int magicPower    = 10;
        public int magicDefense  = 5;
        public int attackRange   = 1;
        public int magicRange    = 2;
        public int magicMPCost   = 10;

        [Header("Movement")]
        public MovementType movementType = MovementType.Ground;
        public int movement      = 3;
        public int movementSpeed = 10;  // CTB speed

        [Header("Summon")]
        public int  mpNeed        = 30;
        public int  mpMaintenance = 5;

        [Header("Flags")]
        public bool isSummoner   = false;
        public bool isAI         = false;

        [Header("Types")]
        public AttackKind attackKind = AttackKind.Melee;
        public AttackKind magicKind  = AttackKind.All;
        public Element    element    = Element.Terra;
    }
}
