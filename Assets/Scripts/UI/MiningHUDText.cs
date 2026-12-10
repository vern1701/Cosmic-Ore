using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CosmicOre.Numbers
{
    // Keeps legacy view bindings working while TMP owns all generated glyph rendering.
    [AddComponentMenu("")]
    public sealed class MiningHUDText : Text
    {
        [SerializeField] private TextMeshProUGUI label;

        public TextMeshProUGUI Label => label;

        public override string text
        {
            get => label != null ? label.text : base.text;
            set
            {
                if (label != null) label.text = value;
                else base.text = value;
            }
        }

        public void Configure(TextMeshProUGUI target)
        {
            label = target;
            raycastTarget = false;
            enabled = false;
        }

        protected override void OnPopulateMesh(VertexHelper mesh) => mesh.Clear();
    }
}
