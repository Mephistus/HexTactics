// ============================================================
//  MovementType.cs
//  Re-export of the MovementType enum into the Units namespace
//  so UnitStats and Unit can reference it without a Core using.
// ============================================================

namespace HexTactics.Units
{
    // Alias — the canonical definition is in Core/GameConstants.cs.
    using MovementType = HexTactics.Core.MovementType;
    using AttackKind   = HexTactics.Core.AttackKind;
    using Element      = HexTactics.Core.Element;
}
