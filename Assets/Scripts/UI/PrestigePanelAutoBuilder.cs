using UnityEngine;
using UnityEngine.UI;

namespace CosmicOre.Numbers
{
    [RequireComponent(typeof(PrestigePanelView))]
    public class PrestigePanelAutoBuilder : MonoBehaviour
    {
        [SerializeField] private Font optionalFont;

        private void Awake()
        {
            PrestigePanelView view = GetComponent<PrestigePanelView>();
            if (view == null) return;

            Canvas canvas = GetComponentInParent<Canvas>();
            Transform parent = canvas != null ? canvas.rootCanvas.transform : transform;
            Font font = optionalFont != null ? optionalFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 1. Modal Overlay Root (starts hidden until OpenPrestigeButton is clicked)
            GameObject rootObj = new GameObject("PrestigeModalOverlay", typeof(RectTransform), typeof(Image));
            rootObj.transform.SetParent(parent, false);
            RectTransform rootRt = rootObj.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;
            rootObj.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.10f, 0.88f);

            // 2. Centered Card Container (1100 x 760)
            GameObject cardObj = new GameObject("PrestigeCard", typeof(RectTransform), typeof(Image));
            cardObj.transform.SetParent(rootObj.transform, false);
            RectTransform cardRt = cardObj.GetComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(1100f, 760f);
            cardObj.GetComponent<Image>().color = new Color(0.11f, 0.15f, 0.22f, 1f);

            // 3. Top Header & Close Button
            Button closeBtn = CreateButton(cardObj.transform, "ClosePanelButton", "X", font, new Vector2(510f, 340f), new Vector2(48f, 44f), new Color(0.65f, 0.18f, 0.18f, 1f));
            Button prevBtn = CreateButton(cardObj.transform, "PrevLayerButton", "<", font, new Vector2(-320f, 330f), new Vector2(54f, 46f), new Color(0.20f, 0.30f, 0.45f, 1f));
            Button nextBtn = CreateButton(cardObj.transform, "NextLayerButton", ">", font, new Vector2(320f, 330f), new Vector2(54f, 46f), new Color(0.20f, 0.30f, 0.45f, 1f));

            Text titleTxt = CreateText(cardObj.transform, "LayerTitleText", "Layer 1/25: Awakening", font, 28, FontStyle.Bold, new Vector2(0f, 330f), new Vector2(560f, 48f));
            Text reqTxt = CreateText(cardObj.transform, "UnlockReqText", "Requires Floor 100", font, 18, FontStyle.Normal, new Vector2(0f, 285f), new Vector2(700f, 34f));
            Text balTxt = CreateText(cardObj.transform, "CurrencyBalanceText", "Essence: 0", font, 22, FontStyle.Bold, new Vector2(-240f, 235f), new Vector2(440f, 40f));
            Text pendTxt = CreateText(cardObj.transform, "PendingGainText", "+0 Essence on Reset", font, 20, FontStyle.Normal, new Vector2(240f, 235f), new Vector2(440f, 40f));

            Button prestigeBtn = CreateButton(cardObj.transform, "PrestigeActionButton", "Awakening Now", font, new Vector2(0f, 175f), new Vector2(360f, 54f), new Color(0.16f, 0.52f, 0.32f, 1f));
            Text prestigeBtnLabel = prestigeBtn.GetComponentInChildren<Text>();

            // 4. 6 Upgrade Rows
            Button[] buyBtns = new Button[6];
            Text[] nameTxts = new Text[6];
            Text[] lvlTxts = new Text[6];
            Text[] costTxts = new Text[6];

            for (int i = 0; i < 6; i++)
            {
                float rowY = 95f - (i * 76f);
                GameObject rowObj = new GameObject($"PrestigeUpgradeRow_{i + 1}", typeof(RectTransform), typeof(Image));
                rowObj.transform.SetParent(cardObj.transform, false);
                RectTransform rowRt = rowObj.GetComponent<RectTransform>();
                rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 0.5f);
                rowRt.anchoredPosition = new Vector2(0f, rowY);
                rowRt.sizeDelta = new Vector2(1000f, 64f);
                rowObj.GetComponent<Image>().color = new Color(0.16f, 0.21f, 0.30f, 1f);

                nameTxts[i] = CreateText(rowObj.transform, "NameText", $"Upgrade {i + 1}", font, 19, FontStyle.Bold, new Vector2(-250f, 0f), new Vector2(460f, 44f), TextAnchor.MiddleLeft);
                lvlTxts[i] = CreateText(rowObj.transform, "LevelText", "Lv. 0", font, 18, FontStyle.Normal, new Vector2(70f, 0f), new Vector2(140f, 44f));
                buyBtns[i] = CreateButton(rowObj.transform, "BuyButton", "1 Essence", font, new Vector2(330f, 0f), new Vector2(280f, 48f), new Color(0.18f, 0.44f, 0.68f, 1f));
                costTxts[i] = buyBtns[i].GetComponentInChildren<Text>();
            }

            // 5. Inject references into PrestigePanelView via reflection so private [SerializeField] slots populate cleanly
            SetField(view, "panelRoot", rootObj);
            SetField(view, "closePanelButton", closeBtn);
            SetField(view, "prevLayerButton", prevBtn);
            SetField(view, "nextLayerButton", nextBtn);
            SetField(view, "layerTitleText", titleTxt);
            SetField(view, "unlockRequirementText", reqTxt);
            SetField(view, "currencyBalanceText", balTxt);
            SetField(view, "pendingGainText", pendTxt);
            SetField(view, "prestigeActionButton", prestigeBtn);
            SetField(view, "prestigeActionLabel", prestigeBtnLabel);
            SetField(view, "upgradeBuyButtons", buyBtns);
            SetField(view, "upgradeNameTexts", nameTxts);
            SetField(view, "upgradeLevelTexts", lvlTxts);
            SetField(view, "upgradeCostTexts", costTxts);

            rootObj.SetActive(false);
            view.enabled = false;
            view.enabled = true; // Re-run OnEnable to bind all newly generated button listeners
        }

        private static Text CreateText(Transform parent, string name, string content, Font font, int size, FontStyle style, Vector2 pos, Vector2 sizeDelta, TextAnchor align = TextAnchor.MiddleCenter)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            Text txt = go.GetComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.color = Color.white;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Font font, Vector2 pos, Vector2 sizeDelta, Color bgColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            go.GetComponent<Image>().color = bgColor;
            Button btn = go.GetComponent<Button>();
            CreateText(go.transform, "Text", label, font, 18, FontStyle.Bold, Vector2.zero, sizeDelta);
            return btn;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null) field.SetValue(target, value);
        }
    }
}
