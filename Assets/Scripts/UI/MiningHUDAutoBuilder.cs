using System;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace CosmicOre.Numbers
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MiningHUDView))]
    public sealed class MiningHUDAutoBuilder : MonoBehaviour
    {
        [Header("Serialized references are included in player builds")]
        [SerializeField] private MiningLoopController controller;
        [SerializeField] private CosmicOreIconLibrary iconLibrary;
        [SerializeField] private TMP_FontAsset orbitron;
        [SerializeField] private TMP_FontAsset futura;
        [SerializeField] private TMP_FontAsset russoOne;
        [SerializeField] private TMP_FontAsset michroma;
        [SerializeField] private TMP_FontAsset cinzel;
        [SerializeField] private TMP_FontAsset inknutAntiqua;
        [SerializeField] private TMP_FontAsset garamond;
        [SerializeField] private TMP_FontAsset arialNarrow;
        [SerializeField] private TMP_FontAsset gothicA1;
        [SerializeField] private TMP_FontAsset jetBrainsMono;
        [SerializeField] private Texture2D[] spaceBackdrops = new Texture2D[3];
        [SerializeField, HideInInspector] private RectTransform generatedRoot;
        private CosmicOreIconLibrary _fallbackLibrary;
        private Sprite[] _generatedBackdrops;
        private static readonly Color Panel = new Color32(22, 27, 38, 230);
        private static readonly Color Accent = new Color32(45, 140, 255, 255);
        private static readonly Color Amber = new Color32(255, 176, 32, 255);

        public RectTransform GeneratedRoot => generatedRoot;

        private void Awake() => Build();

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Cosmic Ore/Create Phase 7 Mining HUD")]
        private static void CreateHUD()
        {
            GameObject host = new GameObject("Phase7MiningHUD");
            UnityEditor.Undo.RegisterCreatedObjectUndo(host, "Create Mining HUD");
            MiningHUDAutoBuilder builder = UnityEditor.Undo.AddComponent<MiningHUDAutoBuilder>(host);
            builder.controller = FindAnyObjectByType<MiningLoopController>();
            if (builder.controller == null)
            {
                GameObject gameplay = new GameObject("MiningLoopController");
                UnityEditor.Undo.RegisterCreatedObjectUndo(gameplay, "Create Mining Controller");
                builder.controller = UnityEditor.Undo.AddComponent<MiningLoopController>(gameplay);
            }
            builder.ResolveEditorAssets();
            UnityEditor.EditorUtility.SetDirty(builder);
            UnityEditor.Selection.activeGameObject = host;
        }

        private void Reset() => ResolveEditorAssets();
        private void OnValidate() => ResolveEditorAssets();

        [ContextMenu("Resolve Mining HUD Assets (save scene or prefab afterwards)")]
        private void ResolveEditorAssets()
        {
            LoadFont(ref orbitron, "Orbitron-Bold SDF");
            LoadFont(ref futura, "Futura XBlk BT SDF");
            LoadFont(ref russoOne, "RussoOne-Regular SDF");
            LoadFont(ref michroma, "Michroma-Regular SDF");
            LoadFont(ref cinzel, "Cinzel-Medium SDF");
            LoadFont(ref inknutAntiqua, "InknutAntiqua-Medium SDF");
            LoadFont(ref garamond, "GARA SDF");
            LoadFont(ref arialNarrow, "ARIALN SDF");
            LoadFont(ref gothicA1, "GothicA1-Medium SDF");
            LoadFont(ref jetBrainsMono, "JetBrainsMono-Bold SDF");
            if (spaceBackdrops == null || spaceBackdrops.Length != 3) spaceBackdrops = new Texture2D[3];
            if (spaceBackdrops[0] == null) spaceBackdrops[0] = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Free Skyboxes - Space/SBS Space 1/Medium/Textures/Front_Space 1 Medium.png");
            if (spaceBackdrops[1] == null) spaceBackdrops[1] = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Free Skyboxes - Space/SBS Space 2/Medium/Textures/Front_Skybox_Space 2 Medium.png");
            if (spaceBackdrops[2] == null) spaceBackdrops[2] = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Free Skyboxes - Space/SBS Space 3/Medium/Textures/Front_Medium.png");
            if (iconLibrary == null)
                iconLibrary = UnityEditor.AssetDatabase.LoadAssetAtPath<CosmicOreIconLibrary>("Assets/MainIconLibrary.asset");
        }

        private static void LoadFont(ref TMP_FontAsset font, string filename)
        {
            if (font == null)
                font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/" + filename + ".asset");
        }
#endif

        public void Build()
        {
            if (generatedRoot != null) return;
#if UNITY_EDITOR
            ResolveEditorAssets();
#endif
            if (controller == null) controller = FindAnyObjectByType<MiningLoopController>();
            if (controller == null)
                Debug.LogWarning("Mining HUD: no MiningLoopController found. Add the gameplay controller before using the HUD.", this);
            if (orbitron == null || futura == null || russoOne == null || michroma == null || cinzel == null ||
                inknutAntiqua == null || garamond == null || arialNarrow == null || gothicA1 == null || jetBrainsMono == null)
                Debug.LogWarning("Mining HUD: one or more converted font references are missing. Using Orbitron/TMP defaults where necessary; resolve assets and save the scene or prefab before building a player.", this);
            if (iconLibrary == null)
            {
                Debug.LogWarning("Mining HUD: icon library missing; using explicit procedural placeholders. Assign the library and save the scene or prefab before building a player.", this);
                _fallbackLibrary = ScriptableObject.CreateInstance<CosmicOreIconLibrary>();
                iconLibrary = _fallbackLibrary;
            }

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                GameObject canvasObject = new GameObject("MiningHUDCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvasObject.transform.SetParent(transform, false);
                canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }
            else if (canvas.rootCanvas.GetComponent<GraphicRaycaster>() == null)
                canvas.rootCanvas.gameObject.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();

            generatedRoot = Rect(canvas.transform, "ClickerOreHUD", Vector2.zero, Vector2.zero);
            Stretch(generatedRoot);
            generatedRoot.gameObject.SetActive(false);
            Image backdrop = generatedRoot.gameObject.AddComponent<Image>();
            backdrop.color = new Color(0.025f, 0.035f, 0.085f);
            backdrop.raycastTarget = false;
            if (spaceBackdrops != null && spaceBackdrops.Length > 0 && spaceBackdrops[0] != null)
            {
                _generatedBackdrops = new Sprite[spaceBackdrops.Length];
                for (int i = 0; i < spaceBackdrops.Length; i++)
                {
                    Texture2D texture = spaceBackdrops[i];
                    if (texture != null) _generatedBackdrops[i] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                }
                backdrop.sprite = _generatedBackdrops[0];
                backdrop.color = Color.white;
            }
            else if (iconLibrary.SpaceBackdrops != null && iconLibrary.SpaceBackdrops.Count > 0 && iconLibrary.SpaceBackdrops[0] != null)
            {
                backdrop.sprite = iconLibrary.SpaceBackdrops[0];
                backdrop.color = Color.white;
            }
            else
            {
                Debug.LogWarning("Mining HUD: no space backdrop assigned; using a procedural star field.", this);
                for (int i = 0; i < 80; i++)
                {
                    RectTransform star = Rect(generatedRoot, "Star", new Vector2((i * 331 % 1870) - 935, (i * 197 % 1030) - 515), new Vector2(2, 2));
                    star.gameObject.AddComponent<Image>().raycastTarget = false;
                }
            }

            // Fixed reference layout is scaled as a unit, including on an existing canvas.
            RectTransform layout = Rect(generatedRoot, "ReferenceLayout", Vector2.zero, new Vector2(1920, 1080));
            layout.gameObject.AddComponent<MiningHUDReferenceLayout>();
            Label(layout, "Title", "CLICKER ORE", inknutAntiqua, 40, new Vector2(-650, 492), new Vector2(550, 62));
            Label(layout, "Subtitle", "MINE • UPGRADE • DESCEND", michroma, 15, new Vector2(470, 492), new Vector2(840, 40));
            MiningHUDView view = GetComponent<MiningHUDView>();
            bool viewWasEnabled = view.enabled;
            view.enabled = false;
            view.PrepareGeneratedUI();
            Set(view, "controller", controller);
            Set(view, "iconLibrary", iconLibrary);
            Set(view, "backdropImage", backdrop);
            Set(view, "backdropSprites", _generatedBackdrops != null ? _generatedBackdrops : iconLibrary.SpaceBackdrops?.ToArray());
            Text[] currencies = new Text[9];
            CurrencyType[] currencyOrder = { CurrencyType.Gold, CurrencyType.CosmicShards, CurrencyType.Diamonds,
                CurrencyType.Essences, CurrencyType.Elementium, CurrencyType.Taskium, CurrencyType.SkillStones,
                CurrencyType.DungeonKeys, CurrencyType.AbyssKeys };
            for (int i = 0; i < currencyOrder.Length; i++)
            {
                CurrencyType type = currencyOrder[i];
                RectTransform pill = Box(layout, "Currency_" + type, new Vector2(-790 + (i % 5) * 389, 420 - (i / 5) * 65), new Vector2(368, 56), Panel);
                Icon(pill, "Icon", iconLibrary.GetCurrencyIcon(type), new Vector2(-151, 0), new Vector2(40, 40));
                currencies[(int)type] = Label(pill, "Balance", type + ": 0", orbitron, 18, new Vector2(23, 0), new Vector2(300, 48));
            }
            Set(view, "currencyTexts", currencies);
            Set(view, "goldText", currencies[0]);
            Set(view, "cosmicShardsText", currencies[1]);
            Set(view, "taskiumText", currencies[2]);
            Set(view, "skillStonesText", currencies[3]);

            RectTransform roster = Box(layout, "PickaxePanel", new Vector2(-575, -100), new Vector2(750, 810), Panel);
            Label(roster, "RosterTitle", "PICKAXES • ALL OWNED TOOLS ADD TOGETHER", russoOne, 20, new Vector2(0, 373), new Vector2(720, 42));
            Set(view, "clickDamageText", Label(roster, "ClickDamage", "Click DMG: 0", orbitron, 19, new Vector2(-175, 331), new Vector2(340, 40)));
            Set(view, "dpsText", Label(roster, "DPS", "DPS: 0", orbitron, 19, new Vector2(175, 331), new Vector2(340, 40)));
            BulkBuyMode[] modes = { BulkBuyMode.X1, BulkBuyMode.X10, BulkBuyMode.X25, BulkBuyMode.X100, BulkBuyMode.Max };
            for (int i = 0; i < modes.Length; i++)
            {
                BulkBuyMode mode = modes[i];
                Button bulk = Button(roster, "BuyMode_" + mode, mode.ToString(), futura, new Vector2(-210 + i * 105, 284), new Vector2(99, 40));
                bulk.onClick.AddListener(() => view.SelectBulkBuyMode(mode));
            }
            Set(view, "bulkBuyLabelText", Label(roster, "SelectedBulk", "Buy: x1", arialNarrow, 19, new Vector2(-266, 235), new Vector2(180, 36)));
            Button highest = Button(roster, "HighestAvailable", "Highest Unlocked", futura, new Vector2(-45, 235), new Vector2(237, 40));
            highest.image.color = Amber;
            Set(view, "jumpToHighestUnlockedButton", highest);
            Set(view, "jumpToHighestOwnedButton", Button(roster, "HighestOwned", "Highest Owned", futura, new Vector2(210, 235), new Vector2(237, 40)));
            BuildRoster(view, roster);

            RectTransform skills = Box(layout, "SkillsPanel", new Vector2(-76, -100), new Vector2(220, 810), Panel);
            Label(skills, "SkillsTitle", "SKILLS", cinzel, 24, new Vector2(0, 373), new Vector2(210, 42));
            RectTransform skillContent = Rect(skills, "Slots", new Vector2(0, -20), new Vector2(212, 730));
            ActiveSkillBarView skillBar = skillContent.gameObject.AddComponent<ActiveSkillBarView>();
            skillBar.Configure(controller, skillContent, gothicA1, iconLibrary);

            RectTransform stage = Box(layout, "MiningStage", new Vector2(495, -100), new Vector2(888, 810), Panel);
            Set(view, "floorText", Label(stage, "Floor", "Floor 1", orbitron, 38, new Vector2(0, 355), new Vector2(600, 65)));
            Set(view, "rockProgressText", Label(stage, "BiomeDepth", "10.000 m", orbitron, 21, new Vector2(0, 292), new Vector2(760, 50)));
            Set(view, "biomeText", Label(stage, "Biome", "Asteroid Crust", michroma, 18, new Vector2(0, 252), new Vector2(760, 35)));
            Set(view, "prevFloorButton", Button(stage, "PreviousFloor", "<", russoOne, new Vector2(-369, 350), new Vector2(68, 56)));
            Set(view, "nextFloorButton", Button(stage, "NextFloor", ">", russoOne, new Vector2(369, 350), new Vector2(68, 56)));
            Button ore = Button(stage, "Ore", string.Empty, orbitron, new Vector2(0, 36), new Vector2(350, 350));
            ore.image.sprite = iconLibrary.GetOreIcon(0);
            ore.image.preserveAspect = true;
            ore.image.color = Color.white;
            Set(view, "oreClickButton", ore);
            Label(stage, "OreCaption", "Click the ore to mine", garamond, 28, new Vector2(0, -162), new Vector2(680, 48));
            BindBar(view, stage, "OreHealth", "oreHpSlider", "oreHpText", null, -211, new Color(0.2f, 0.75f, 0.5f));
            BindBar(view, stage, "Shield", "shieldHpSlider", "shieldHpText", "shieldBarRoot", -255, new Color(0.3f, 0.65f, 1f));
            BindBar(view, stage, "BossTimer", "bossTimerSlider", "bossTimerText", "bossTimerRoot", -299, new Color(1f, 0.5f, 0.2f));
            Button auto = Button(stage, "AutoAdvance", "Auto-Advance: ON", gothicA1, new Vector2(-165, -361), new Vector2(310, 48));
            Set(view, "autoAdvanceButton", auto);
            Set(view, "autoAdvanceLabelText", auto.GetComponentInChildren<MiningHUDText>(true));
            Set(view, "retryBossButton", Button(stage, "ChallengeHighest", "Challenge Highest", gothicA1, new Vector2(165, -361), new Vector2(310, 48)));

            RectTransform combat = Rect(stage, "CombatPopups", new Vector2(0, 36), new Vector2(600, 400));
            FloatingDamagePopupSpawner damage = combat.gameObject.AddComponent<FloatingDamagePopupSpawner>();
            damage.SetFont(russoOne);
            Set(view, "damagePopupSpawner", damage);
            RectTransform drops = Rect(generatedRoot, "CurrencyDropOverlay", Vector2.zero, Vector2.zero);
            Stretch(drops);
            CurrencyDropSpawner currencyDrops = drops.gameObject.AddComponent<CurrencyDropSpawner>();
            currencyDrops.SetIconLibrary(iconLibrary);
            currencyDrops.SetFont(jetBrainsMono);
            currencyDrops.Configure(controller, (RectTransform)ore.transform, currencies[0].rectTransform, currencies[1].rectTransform);
            generatedRoot.gameObject.SetActive(true);
            view.RebindGeneratedUI();
            view.enabled = viewWasEnabled;
        }

        private void BuildRoster(MiningHUDView view, RectTransform parent)
        {
            RectTransform scrollRoot = Box(parent, "PickaxeScroll", new Vector2(0, -93), new Vector2(728, 600), new Color(0, 0, 0, 0.12f));
            ScrollRect scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            RectTransform viewport = Rect(scrollRoot, "Viewport", Vector2.zero, Vector2.zero);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Rect(viewport, "Content", Vector2.zero, new Vector2(0, 126));
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            scroll.viewport = viewport;
            scroll.content = content;
            RectTransform row = Box(content, "PickaxeRowTemplate", Vector2.zero, new Vector2(728, 126), Panel);
            row.gameObject.SetActive(false);
            Image icon = Icon(row, "PickaxeIcon", iconLibrary.GetPickaxeIcon("click_pickaxe", 0), new Vector2(-318, 12), new Vector2(64, 64));
            Text name = Label(row, "Name", "Pickaxe", russoOne, 19, new Vector2(-59, 40), new Vector2(440, 30));
            Text level = Label(row, "Level", "Lv. 0", arialNarrow, 18, new Vector2(249, 40), new Vector2(180, 30));
            Text damage = Label(row, "Damage", "DPS: 0", orbitron, 17, new Vector2(-58, 8), new Vector2(448, 32));
            Text mastery = Label(row, "Mastery", "Mastery Lv. 0", arialNarrow, 15, new Vector2(0, -42), new Vector2(700, 34));
            Button buy = Button(row, "Buy", "Buy", futura, new Vector2(249, -2), new Vector2(192, 44));
            Text cost = buy.GetComponentInChildren<MiningHUDText>(true);
            PickaxeRowView rowView = row.gameObject.AddComponent<PickaxeRowView>();
            rowView.Initialize(name, level, mastery, damage, buy, cost);
            rowView.ConfigureIcon(iconLibrary, icon);
            Set(view, "pickaxeListContent", content);
            Set(view, "pickaxeRowTemplate", rowView);
            Set(view, "pickaxeScrollRect", scroll);
        }

        private void BindBar(MiningHUDView view, Transform parent, string name, string sliderField, string textField, string rootField, float y, Color color)
        {
            RectTransform root = Box(parent, name, new Vector2(0, y), new Vector2(744, 35), new Color(0.06f, 0.08f, 0.12f));
            RectTransform fill = Box(root, "Fill", Vector2.zero, Vector2.zero, color);
            Stretch(fill);
            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fill;
            slider.minValue = 0;
            slider.maxValue = 1;
            root.GetComponent<Image>().raycastTarget = false;
            fill.GetComponent<Image>().raycastTarget = false;
            Set(view, sliderField, slider);
            Set(view, textField, Label(root, "Value", name, jetBrainsMono, 18, Vector2.zero, new Vector2(730, 35)));
            if (rootField != null) Set(view, rootField, root.gameObject);
        }

        private MiningHUDText Label(Transform parent, string name, string value, TMP_FontAsset font, int size, Vector2 position, Vector2 dimensions)
        {
            RectTransform root = Rect(parent, name, position, dimensions);
            MiningHUDText adapter = root.gameObject.AddComponent<MiningHUDText>();
            RectTransform glyphs = Rect(root, "TMP", Vector2.zero, Vector2.zero);
            Stretch(glyphs);
            TextMeshProUGUI label = glyphs.gameObject.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset resolved = font != null ? font : (orbitron != null ? orbitron : TMP_Settings.defaultFontAsset);
            if (resolved != null) label.font = resolved;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Min(12, size);
            label.fontSizeMax = size;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.raycastTarget = false;
            adapter.Configure(label);
            adapter.text = value;
            return adapter;
        }

        private Button Button(Transform parent, string name, string caption, TMP_FontAsset font, Vector2 position, Vector2 size)
        {
            RectTransform rect = Box(parent, name, position, size, Accent);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            ColorBlock colors = button.colors;
            colors.disabledColor = new Color32(58, 65, 80, 255);
            button.colors = colors;
            Label(rect, "Label", caption, font, 19, Vector2.zero, size - new Vector2(10, 4));
            return button;
        }

        private static Image Icon(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size)
        {
            Image image = Rect(parent, name, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform Box(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            RectTransform rect = Rect(parent, name, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return rect;
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            RectTransform rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Set(MiningHUDView view, string field, object value)
        {
            FieldInfo info = typeof(MiningHUDView).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance);
            if (info == null) throw new MissingFieldException(typeof(MiningHUDView).Name, field);
            info.SetValue(view, value);
        }

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            GameObject system = new GameObject("MiningHUDEventSystem", typeof(EventSystem));
            system.transform.SetParent(transform, false);
#if ENABLE_INPUT_SYSTEM
            system.AddComponent<InputSystemUIInputModule>();
#else
            system.AddComponent<StandaloneInputModule>();
#endif
        }

        private void OnDestroy()
        {
            if (_generatedBackdrops != null)
            {
                foreach (Sprite sprite in _generatedBackdrops)
                {
                    if (sprite == null) continue;
                    if (Application.isPlaying) Destroy(sprite);
                    else DestroyImmediate(sprite);
                }
            }
            if (Application.isPlaying)
            {
                if (generatedRoot != null) Destroy(generatedRoot.gameObject);
                if (_fallbackLibrary != null) Destroy(_fallbackLibrary);
            }
            else
            {
                if (generatedRoot != null) DestroyImmediate(generatedRoot.gameObject);
                if (_fallbackLibrary != null) DestroyImmediate(_fallbackLibrary);
            }
        }
    }
}
