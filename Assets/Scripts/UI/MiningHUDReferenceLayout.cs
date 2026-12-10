using UnityEngine;

namespace CosmicOre.Numbers
{
    [AddComponentMenu("")]
    public sealed class MiningHUDReferenceLayout : MonoBehaviour
    {
        private void OnEnable() => Fit();
        private void OnRectTransformDimensionsChange() => Fit();

        private void Fit()
        {
            RectTransform parent = transform.parent as RectTransform;
            if (parent == null) return;
            float scale = Mathf.Min(parent.rect.width / 1920f, parent.rect.height / 1080f);
            transform.localScale = Vector3.one * Mathf.Max(0.001f, scale);
        }
    }
}
