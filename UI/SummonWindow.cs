// ============================================================
//  SummonWindow.cs
//  One of the four summon-selection panels that slide in when
//  the player presses the Summon button.
//  Mirrors "║ 📱 UI → Summoning Windows → Windows Create Engine".
// ============================================================

using HexTactics.Units;
using UnityEngine;
using UnityEngine.UI;

namespace HexTactics.UI
{
    public class SummonWindow : MonoBehaviour
    {
        [Header("Stats display")]
        [SerializeField] private Text nameLabel;
        [SerializeField] private Text attackLabel;
        [SerializeField] private Text defenseLabel;
        [SerializeField] private Text magicPowerLabel;
        [SerializeField] private Text magicDefenseLabel;
        [SerializeField] private Text movementLabel;
        [SerializeField] private Text speedLabel;
        [SerializeField] private Text mpNeedLabel;
        [SerializeField] private Text mpMaintenanceLabel;
        [SerializeField] private Text attackRangeLabel;

        [Header("Interaction")]
        [SerializeField] private Button selectButton;
        [SerializeField] private Color  notEnoughMPColor = Color.red;

        private UnitStats _stats;

        public event System.Action<UnitStats> OnSelected;

        private void Awake()
            => selectButton.onClick.AddListener(() => OnSelected?.Invoke(_stats));

        // ── Populate from a UnitStats asset ──────────────────
        public void Populate(UnitStats stats, int currentMP)
        {
            _stats = stats;

            nameLabel.text          = stats.unitName;
            attackLabel.text        = stats.attack.ToString();
            defenseLabel.text       = stats.defense.ToString();
            magicPowerLabel.text    = stats.magicPower.ToString();
            magicDefenseLabel.text  = stats.magicDefense.ToString();
            movementLabel.text      = stats.movement.ToString();
            speedLabel.text         = stats.movementSpeed.ToString();
            mpNeedLabel.text        = stats.mpNeed.ToString();
            mpMaintenanceLabel.text = stats.mpMaintenance.ToString();
            attackRangeLabel.text   = stats.attackRange.ToString();

            // Highlight MP cost red if player cannot afford it.
            bool canAfford       = currentMP >= stats.mpNeed;
            mpNeedLabel.color    = canAfford ? Color.white : notEnoughMPColor;
            selectButton.interactable = canAfford;
        }

        // ── Slide-in animation ────────────────────────────────
        public System.Collections.IEnumerator SlideIn(float targetX)
        {
            float startX = transform.position.x - 300f;
            float t      = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 4f;
                float x = Mathf.Lerp(startX, targetX, t);
                transform.position = new Vector3(x, transform.position.y,
                                                 transform.position.z);
                yield return null;
            }
        }
    }
}
