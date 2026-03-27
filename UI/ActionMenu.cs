// ============================================================
//  ActionMenu.cs
//  The Wait / Attack / Magic / Summon / Cancel button panel.
//  Mirrors "║ 📱 UI: Interfaces and Menus → Action Menu" from CF.
// ============================================================

using HexTactics.Units;
using UnityEngine;
using UnityEngine.UI;

namespace HexTactics.UI
{
    public class ActionMenu : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button waitBtn;
        [SerializeField] private Button attackBtn;
        [SerializeField] private Button magicBtn;
        [SerializeField] private Button summonBtn;
        [SerializeField] private Button cancelBtn;

        [Header("Canvas Group (for fade)")]
        [SerializeField] private CanvasGroup canvasGroup;

        // ── Events ────────────────────────────────────────────
        public event System.Action OnWait;
        public event System.Action OnAttack;
        public event System.Action OnMagic;
        public event System.Action OnSummon;
        public event System.Action OnCancel;

        private void Awake()
        {
            waitBtn.onClick.AddListener(()   => OnWait?.Invoke());
            attackBtn.onClick.AddListener(() => OnAttack?.Invoke());
            magicBtn.onClick.AddListener(()  => OnMagic?.Invoke());
            summonBtn.onClick.AddListener(() => OnSummon?.Invoke());
            cancelBtn.onClick.AddListener(() => OnCancel?.Invoke());
            gameObject.SetActive(false);
        }

        /// <summary>Shows the menu positioned near the unit.</summary>
        public void Show(Unit unit)
        {
            gameObject.SetActive(true);
            canvasGroup.alpha = 0f;

            // Grey out unavailable actions.
            attackBtn.interactable = unit.AttackRange > 0;
            magicBtn.interactable  = unit.MagicRange > 0;
            summonBtn.interactable = unit.IsSummoner;

            // Animate in (simple fade + slide handled by Animator if present).
            StartCoroutine(FadeIn());
        }

        public void Hide()
        {
            StopAllCoroutines();
            gameObject.SetActive(false);
        }

        private System.Collections.IEnumerator FadeIn()
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 5f;
                canvasGroup.alpha = Mathf.Clamp01(t);
                yield return null;
            }
        }
    }
}
