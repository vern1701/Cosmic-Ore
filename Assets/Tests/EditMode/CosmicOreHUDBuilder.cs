using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CosmicOre.Numbers;

namespace CosmicOre.Tests.EditMode
{
    public static class CosmicOreHUDBuilder
    {
        [MenuItem("Cosmic Ore/Build 3-Zone Mining HUD")]
        public static void BuildThreeZoneMiningHUD()
        {
            MiningLoopController controller = UnityEngine.Object.FindAnyObjectByType<MiningLoopController>();
            if (controller == null)
            {
                GameObject controllerGo = new GameObject("GameController");
                controller = controllerGo.AddComponent<MiningLoopController>();
                Undo.RegisterCreatedObjectUndo(controllerGo, "Create GameController");
            }

            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystemGo = new GameObject("EventSystem");
                eventSystemGo.AddComponent<EventSystem>();
                eventSystemGo.AddComponent<StandaloneInputModule>();
                Undo.RegisterCreatedObjectUndo(eventSystemGo, "Create EventSystem");
            }

            GameObject existingCanvas = GameObject.Find("CosmicOreHUDCanvas");
            if (existingCanvas != null)
            {
                Undo.DestroyObjectImmediate(existingCanvas);
            }

            GameObject canvasGo = new GameObject("CosmicOreHUDCanvas");
            Undo.RegisterCreatedObjectUndo(canvasGo, "Create CosmicOreHUDCanvas");

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            MiningHUDView hudView = canvasGo.AddComponent<MiningHUDView>();

            Font builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (builtinFont == null)
            {
                builtinFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            // ZONE 1: Left Panel (Currencies, Stats & Scrollable Pickaxe Roster)
            RectTransform leftPanel = CreatePanel(canvasGo.transform, "LeftUpgradesPanel",
                new Vector2(0f, 0f), new Vector2(0.38f, 1f), new Color(0.11f, 0.13f, 0.18f, 0.96f));

            CreateText(leftPanel, "HeaderText", "COSMIC ORE", builtinFont, 32, FontStyle.Bold,
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.92f), new Vector2(0.95f, 0.98f), new Color(0.45f, 0.85f, 1f));

            Text goldText = CreateText(leftPanel, "GoldText", "Gold: 0", builtinFont, 24, FontStyle.Bold,
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.85f), new Vector2(0.50f, 0.91f), new Color(1f, 0.84f, 0.25f));

            Text cosmicShardsText = CreateText(leftPanel, "CosmicShardsText", "Shards: 0", builtinFont, 24, FontStyle.Bold,
                TextAnchor.MiddleLeft, new Vector2(0.52f, 0.85f), new Vector2(0.95f, 0.91f), new Color(0.65f, 0.45f, 1f));

            Text taskiumText = CreateText(leftPanel, "TaskiumText", "Taskium: 0", builtinFont, 22, FontStyle.Normal,
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.79f), new Vector2(0.50f, 0.85f), new Color(0.35f, 0.95f, 0.85f));

            Text skillStonesText = CreateText(leftPanel, "SkillStonesText", "Skill Stones: 0", builtinFont, 22, FontStyle.Normal,
                TextAnchor.MiddleLeft, new Vector2(0.52f, 0.79f), new Vector2(0.95f, 0.85f), new Color(0.95f, 0.55f, 0.35f));

            Text clickDamageText = CreateText(leftPanel, "ClickDamageText", "Click DMG: 1", builtinFont, 22, FontStyle.Bold,
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.72f), new Vector2(0.50f, 0.78f), Color.white);

            Text dpsText = CreateText(leftPanel, "DpsText", "DPS: 0", builtinFont, 22, FontStyle.Bold,
                TextAnchor.MiddleLeft, new Vector2(0.52f, 0.72f), new Vector2(0.95f, 0.78f), Color.white);

            var (bulkBuyCycleButton, bulkBuyLabelText) = CreateButton(leftPanel, "BulkBuyCycleButton", "Buy: x1",
                builtinFont, 22, new Vector2(0.05f, 0.63f), new Vector2(0.95f, 0.70f), new Color(0.22f, 0.28f, 0.38f));

            // ScrollView for Pickaxe Roster
            RectTransform scrollViewRt = CreatePanel(leftPanel, "PickaxeScrollView",
                new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.61f), new Color(0.08f, 0.10f, 0.14f, 1f));
            scrollViewRt.GetComponent<Image>().raycastTarget = false;

            ScrollRect scrollRect = scrollViewRt.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 35f;

            GameObject viewportGo = new GameObject("Viewport");
            viewportGo.transform.SetParent(scrollViewRt, false);
            RectTransform viewportRt = viewportGo.AddComponent<RectTransform>();
            viewportRt.anchorMin = Vector2.zero;
            viewportRt.anchorMax = Vector2.one;
            viewportRt.offsetMin = new Vector2(6f, 6f);
            viewportRt.offsetMax = new Vector2(-6f, -6f);
            viewportGo.AddComponent<RectMask2D>();
            scrollRect.viewport = viewportRt;

            GameObject contentGo = new GameObject("Content");
            contentGo.transform.SetParent(viewportRt, false);
            RectTransform contentRt = contentGo.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = contentGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contentGo.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = contentRt;

            // Pickaxe Row Template
            GameObject templateGo = new GameObject("PickaxeRowTemplate");
            templateGo.transform.SetParent(contentRt, false);
            RectTransform templateRt = templateGo.AddComponent<RectTransform>();
            templateRt.sizeDelta = new Vector2(0f, 128f);

            LayoutElement rowLayout = templateGo.AddComponent<LayoutElement>();
            rowLayout.minHeight = 128f;
            rowLayout.preferredHeight = 128f;

            Image rowBg = templateGo.AddComponent<Image>();
            rowBg.color = new Color(0.16f, 0.19f, 0.26f, 1f);
            rowBg.raycastTarget = false;

            Text rowNameText = CreateText(templateRt, "NameText", "#1 Stardust Pick", builtinFont, 22, FontStyle.Bold,
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.65f), new Vector2(0.70f, 0.95f), Color.white);

            Text rowLevelText = CreateText(templateRt, "LevelText", "Lv. 0", builtinFont, 20, FontStyle.Bold,
                TextAnchor.MiddleRight, new Vector2(0.71f, 0.65f), new Vector2(0.97f, 0.95f), new Color(0.55f, 0.95f, 0.55f));

            Text rowMasteryText = CreateText(templateRt, "MasteryText", "Mastery Lv. 0", builtinFont, 17, FontStyle.Italic,
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.40f), new Vector2(0.48f, 0.64f), new Color(0.75f, 0.85f, 1f));

            Text rowDamageText = CreateText(templateRt, "DamageText", "Base DMG: 1", builtinFont, 17, FontStyle.Normal,
                TextAnchor.MiddleRight, new Vector2(0.49f, 0.40f), new Vector2(0.97f, 0.64f), new Color(1f, 0.90f, 0.60f));

            var (rowBuyBtn, rowCostText) = CreateButton(templateRt, "BuyButton", "+1 (5 Gold)",
                builtinFont, 19, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.38f), new Color(0.20f, 0.55f, 0.30f));

            PickaxeRowView rowTemplateView = templateGo.AddComponent<PickaxeRowView>();
            rowTemplateView.Initialize(rowNameText, rowLevelText, rowMasteryText, rowDamageText, rowBuyBtn, rowCostText);
            templateGo.SetActive(false);

            // ZONE 2: Center Vertical Skills Bar (10 Slots)
            RectTransform skillsPanel = CreatePanel(canvasGo.transform, "CenterSkillsBar",
                new Vector2(0.38f, 0f), new Vector2(0.48f, 1f), new Color(0.08f, 0.09f, 0.13f, 0.98f));

            Button[] skillSlotButtons = new Button[10];
            Text[] skillSlotLabels = new Text[10];
            Image[] skillCooldownOverlays = new Image[10];

            for (int i = 0; i < 10; i++)
            {
                float top = 0.98f - (i * 0.096f);
                float bottom = top - 0.086f;
                int keyNum = (i + 1) % 10;

                var (slotBtn, slotLabel) = CreateButton(skillsPanel, $"SkillSlot_{i + 1}", $"Skill {i + 1} [{keyNum}]",
                    builtinFont, 16, new Vector2(0.08f, bottom), new Vector2(0.92f, top), new Color(0.20f, 0.24f, 0.34f));

                GameObject overlayGo = new GameObject("CooldownOverlay");
                overlayGo.transform.SetParent(slotBtn.transform, false);
                RectTransform overlayRect = overlayGo.AddComponent<RectTransform>();
                overlayRect.anchorMin = Vector2.zero;
                overlayRect.anchorMax = Vector2.one;
                overlayRect.offsetMin = Vector2.zero;
                overlayRect.offsetMax = Vector2.zero;

                Image overlayImg = overlayGo.AddComponent<Image>();
                overlayImg.color = new Color(0f, 0f, 0f, 0.65f);
                overlayImg.type = Image.Type.Filled;
                overlayImg.fillMethod = Image.FillMethod.Vertical;
                overlayImg.fillAmount = 0f;
                overlayImg.raycastTarget = false;

                skillSlotButtons[i] = slotBtn;
                skillSlotLabels[i] = slotLabel;
                skillCooldownOverlays[i] = overlayImg;
            }

            // ZONE 3: Right Stage (Active Cosmic Ore & Bars)
            RectTransform rightStage = CreatePanel(canvasGo.transform, "RightMiningStage",
                new Vector2(0.48f, 0f), new Vector2(1f, 1f), new Color(0.06f, 0.07f, 0.11f, 0.95f));

            Text floorText = CreateText(rightStage, "FloorText", "Floor 1", builtinFont, 34, FontStyle.Bold,
                TextAnchor.MiddleCenter, new Vector2(0.25f, 0.90f), new Vector2(0.75f, 0.97f), Color.white);

            Text rockProgressText = CreateText(rightStage, "RockProgressText", "Rocks: 0 / 10", builtinFont, 22, FontStyle.Normal,
                TextAnchor.MiddleCenter, new Vector2(0.25f, 0.84f), new Vector2(0.75f, 0.90f), new Color(0.80f, 0.85f, 0.95f));

            var (autoAdvanceButton, autoAdvanceLabelText) = CreateButton(rightStage, "AutoAdvanceButton", "Auto-Advance: ON",
                builtinFont, 18, new Vector2(0.04f, 0.90f), new Vector2(0.26f, 0.96f), new Color(0.22f, 0.35f, 0.50f));

            var (retryBossButton, _) = CreateButton(rightStage, "RetryBossButton", "Challenge Highest Floor",
                builtinFont, 18, new Vector2(0.72f, 0.90f), new Vector2(0.96f, 0.96f), new Color(0.65f, 0.30f, 0.20f));
            retryBossButton.gameObject.SetActive(false);

            var (bossTimerRoot, bossTimerSlider, bossTimerText) = CreateLabeledBar(rightStage, "BossTimerBar",
                builtinFont, new Vector2(0.20f, 0.77f), new Vector2(0.80f, 0.82f), new Color(0.90f, 0.45f, 0.15f), "30.0s");
            bossTimerRoot.SetActive(false);

            var (shieldBarRoot, shieldHpSlider, shieldHpText) = CreateLabeledBar(rightStage, "ShieldHpBar",
                builtinFont, new Vector2(0.20f, 0.70f), new Vector2(0.80f, 0.75f), new Color(0.25f, 0.70f, 1.0f), "Shield: 0 / 0");
            shieldBarRoot.SetActive(false);

            var (oreClickButton, _) = CreateButton(rightStage, "OreClickButton", "COSMIC ORE\n(CLICK TO MINE)",
                builtinFont, 30, new Vector2(0.28f, 0.28f), new Vector2(0.72f, 0.66f), new Color(0.32f, 0.26f, 0.52f));

            var (_, oreHpSlider, oreHpText) = CreateLabeledBar(rightStage, "OreHpBar",
                builtinFont, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.24f), new Color(0.85f, 0.22f, 0.25f), "10 / 10 HP");

            // Wire references onto MiningHUDView
            SerializedObject so = new SerializedObject(hudView);
            so.FindProperty("controller").objectReferenceValue = controller;

            so.FindProperty("goldText").objectReferenceValue = goldText;
            so.FindProperty("cosmicShardsText").objectReferenceValue = cosmicShardsText;
            so.FindProperty("taskiumText").objectReferenceValue = taskiumText;
            so.FindProperty("skillStonesText").objectReferenceValue = skillStonesText;
            so.FindProperty("clickDamageText").objectReferenceValue = clickDamageText;
            so.FindProperty("dpsText").objectReferenceValue = dpsText;

            so.FindProperty("bulkBuyCycleButton").objectReferenceValue = bulkBuyCycleButton;
            so.FindProperty("bulkBuyLabelText").objectReferenceValue = bulkBuyLabelText;
            so.FindProperty("pickaxeListContent").objectReferenceValue = contentRt;
            so.FindProperty("pickaxeRowTemplate").objectReferenceValue = rowTemplateView;

            SerializedProperty btnsProp = so.FindProperty("skillSlotButtons");
            SerializedProperty labelsProp = so.FindProperty("skillSlotLabels");
            SerializedProperty overlaysProp = so.FindProperty("skillCooldownOverlays");
            btnsProp.arraySize = 10;
            labelsProp.arraySize = 10;
            overlaysProp.arraySize = 10;

            for (int i = 0; i < 10; i++)
            {
                btnsProp.GetArrayElementAtIndex(i).objectReferenceValue = skillSlotButtons[i];
                labelsProp.GetArrayElementAtIndex(i).objectReferenceValue = skillSlotLabels[i];
                overlaysProp.GetArrayElementAtIndex(i).objectReferenceValue = skillCooldownOverlays[i];
            }

            so.FindProperty("oreClickButton").objectReferenceValue = oreClickButton;
            so.FindProperty("floorText").objectReferenceValue = floorText;
            so.FindProperty("rockProgressText").objectReferenceValue = rockProgressText;
            so.FindProperty("autoAdvanceButton").objectReferenceValue = autoAdvanceButton;
            so.FindProperty("autoAdvanceLabelText").objectReferenceValue = autoAdvanceLabelText;
            so.FindProperty("retryBossButton").objectReferenceValue = retryBossButton;

            so.FindProperty("oreHpSlider").objectReferenceValue = oreHpSlider;
            so.FindProperty("oreHpText").objectReferenceValue = oreHpText;
            so.FindProperty("shieldBarRoot").objectReferenceValue = shieldBarRoot;
            so.FindProperty("shieldHpSlider").objectReferenceValue = shieldHpSlider;
            so.FindProperty("shieldHpText").objectReferenceValue = shieldHpText;
            so.FindProperty("bossTimerRoot").objectReferenceValue = bossTimerRoot;
            so.FindProperty("bossTimerSlider").objectReferenceValue = bossTimerSlider;
            so.FindProperty("bossTimerText").objectReferenceValue = bossTimerText;

            so.ApplyModifiedPropertiesWithoutUndo();

            Selection.activeGameObject = canvasGo;
            Debug.Log("[Cosmic Ore] 3-Zone Mining HUD built and wired successfully! Press Play to test.");
        }

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.AddComponent<Image>();
            img.color = color;
            return rt;
        }

        private static Text CreateText(Transform parent, string name, string content, Font font, int fontSize,
            FontStyle style, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = alignment;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private static (Button button, Text label) CreateButton(Transform parent, string name, string labelText,
            Font font, int fontSize, Vector2 anchorMin, Vector2 anchorMax, Color bgColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.AddComponent<Image>();
            img.color = bgColor;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            Text txt = CreateText(rt, "Label", labelText, font, fontSize, FontStyle.Bold,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Color.white);

            return (btn, txt);
        }

        private static (GameObject root, Slider slider, Text label) CreateLabeledBar(Transform parent, string name,
            Font font, Vector2 anchorMin, Vector2 anchorMax, Color fillColor, string initialText)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            RectTransform rootRt = root.AddComponent<RectTransform>();
            rootRt.anchorMin = anchorMin;
            rootRt.anchorMax = anchorMax;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            Image bg = root.AddComponent<Image>();
            bg.color = new Color(0.15f, 0.16f, 0.20f, 1f);

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(root.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = Vector2.zero;
            fillAreaRt.anchorMax = Vector2.one;
            fillAreaRt.offsetMin = new Vector2(4f, 4f);
            fillAreaRt.offsetMax = new Vector2(-4f, -4f);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fillRt = fill.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = fillColor;

            Slider slider = root.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fillRt;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            Text txt = CreateText(root.transform, "BarText", initialText, font, 20, FontStyle.Bold,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Color.white);

            return (root, slider, txt);
        }
    }
}
