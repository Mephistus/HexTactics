// ============================================================
//  DamageDisplay.cs
//  Floating damage number that pops up over a unit and drifts
//  upward before fading out.
//  Mirrors "interfacesMenus.DamageOutputShow" from CF.
// ============================================================

using UnityEngine;
using UnityEngine.UI;

namespace HexTactics.UI
{
    [RequireComponent(typeof(Text))]
    public class DamageDisplay : MonoBehaviour
    {
        [SerializeField] private float riseSpeed  = 1.2f;
        [SerializeField] private float lifeTime   = 1.0f;
        [SerializeField] private Color damageColor = Color.white;
        [SerializeField] private Color healColor   = Color.green;

        private Text  _label;
        private float _elapsed;

        private void Awake() => _label = GetComponent<Text>();

        /// <summary>Spawn and configure from code (no Instantiate boilerplate needed).</summary>
        public static DamageDisplay Create(Transform parent, int amount, bool isHeal = false)
        {
            var go = new GameObject("DamageDisplay");
            go.transform.SetParent(parent, worldPositionStays: false);
            go.transform.localPosition = Vector3.zero;

            var label = go.AddComponent<Text>();
            label.fontSize  = 32;
            label.alignment = TextAnchor.MiddleCenter;
            label.text      = isHeal ? $"+{amount}" : amount.ToString();

            var display = go.AddComponent<DamageDisplay>();
            display.damageColor = isHeal ? Color.green : Color.white;
            label.color = display.damageColor;

            return display;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            transform.localPosition += Vector3.up * riseSpeed * Time.deltaTime;

            float alpha = Mathf.Clamp01(1f - (_elapsed / lifeTime));
            _label.color = new Color(_label.color.r, _label.color.g,
                                     _label.color.b, alpha);

            if (_elapsed >= lifeTime)
                Destroy(gameObject);
        }
    }
}
