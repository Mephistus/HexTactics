// ============================================================
//  DamageCalculator.cs
//  Attack and magic damage formulas.
//
//  Mirrors:
//   • combatMathExecution.ActAttack  → Damage Calculation
//   • combatMathExecution.ActMagic   → Damage Calculation
//   • Element Multipliers (both attack and magic)
//   • Directional Multipliers
// ============================================================

using HexTactics.Core;
using HexTactics.Units;
using UnityEngine;

namespace HexTactics.Combat
{
    public static class DamageCalculator
    {
        // ── Attack ────────────────────────────────────────────
        /// <summary>
        /// Computes physical attack damage.
        /// Formula: Ceil((attack * dirMult * elemMult) - (defense + 10) / 5)
        /// Minimum 0.
        /// </summary>
        public static int ComputeAttackDamage(
            Unit attacker,
            Unit defender,
            bool isBackAttack = false)
        {
            float dirMultiplier  = isBackAttack ? 1.5f : 1.0f;
            float elemMultiplier = ElementSystem.GetMultiplier(
                attacker.Element, defender.Element);

            float raw = Mathf.Ceil(
                (attacker.Attack * dirMultiplier * elemMultiplier)
                - (defender.Defense + 10f) / 5f);

            return Mathf.Max(0, (int)raw);
        }

        // ── Magic ─────────────────────────────────────────────
        /// <summary>
        /// Computes magic damage.
        /// Formula: Ceil((magicPower * dirMult * elemMult) - (magicDef + 10) / 5)
        /// Minimum 0.
        /// </summary>
        public static int ComputeMagicDamage(
            Unit attacker,
            Unit defender,
            float directionMultiplier = 1.0f)
        {
            float elemMultiplier = ElementSystem.GetMultiplier(
                attacker.Element, defender.Element);

            float raw = Mathf.Ceil(
                (attacker.MagicPower * directionMultiplier * elemMultiplier)
                - (defender.MagicDefense + 10f) / 5f);

            return Mathf.Max(0, (int)raw);
        }

        // ── Apply damage ──────────────────────────────────────
        public static void ApplyDamage(Unit target, int damage)
        {
            target.HP = Mathf.Max(0, target.HP - damage);
        }
    }

    // ============================================================
    //  ElementSystem.cs  (in same file for brevity)
    //  4×4 advantage table: Terra > Aqua, Aqua > Ignis,
    //  Ignis > Aer, Aer > Terra.  (2× strong, 0.7× resisted)
    // ============================================================
    public static class ElementSystem
    {
        /// <summary>Returns 2.0, 0.7, or 1.0 for attacker/defender pair.</summary>
        public static float GetMultiplier(Element attacker, Element defender)
        {
            // Strong matchups (2×)
            if (attacker == Element.Terra && defender == Element.Aqua)  return 2.0f;
            if (attacker == Element.Aqua  && defender == Element.Ignis) return 2.0f;
            if (attacker == Element.Ignis && defender == Element.Aer)   return 2.0f;
            if (attacker == Element.Aer   && defender == Element.Terra) return 2.0f;

            // Weak matchups (0.7×)
            if (attacker == Element.Aqua  && defender == Element.Terra) return 0.7f;
            if (attacker == Element.Ignis && defender == Element.Aqua)  return 0.7f;
            if (attacker == Element.Aer   && defender == Element.Ignis) return 0.7f;
            if (attacker == Element.Terra && defender == Element.Aer)   return 0.7f;

            return 1.0f;  // neutral
        }
    }
}
