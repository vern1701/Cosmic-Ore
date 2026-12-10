using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace CosmicOre.Numbers
{
    public class ActiveSkillBarView : MonoBehaviour
    {
        [SerializeField] private MiningLoopController controller;
        [SerializeField] private RectTransform buttonContainer;
        [SerializeField] private TMP_FontAsset optionalFont;
        [SerializeField] private CosmicOreIconLibrary iconLibrary;
        private sealed class SkillButtonSlot
        {
            public ActiveSkillId Id;
            public Button Button;
            public Image Background;
            public TextMeshProUGUI TitleText;
            public TextMeshProUGUI StatusText;
        }
        private readonly List<SkillButtonSlot> _slots = new List<SkillButtonSlot>();
        private bool _built;
        private bool _reserveTenSlots;

        public void Configure(MiningLoopController miningController, RectTransform container,
            TMP_FontAsset font, CosmicOreIconLibrary library)
        {
            controller = miningController;
            buttonContainer = container;
            optionalFont = font;
            iconLibrary = library;
            _reserveTenSlots = true;
        }

        private static readonly Color ReadyColor = new Color(0.16f, 0.48f, 0.72f, 1f);
        private static readonly Color ActiveColor = new Color(0.85f, 0.58f, 0.12f, 1f);
        private static readonly Color CooldownColor = new Color(0.22f, 0.24f, 0.28f, 1f);
        private void Awake()
        {
            if (controller == null)
                controller = FindAnyObjectByType<MiningLoopController>();
            if (buttonContainer == null)
                buttonContainer = GetComponent<RectTransform>();
        }
        private void Start()
        {
            BuildButtonsIfNeeded();
        }
        private void Update()
        {
            if (controller == null)
                controller = FindAnyObjectByType<MiningLoopController>();
            if (controller == null || controller.Skills == null)
                return;
            if (!_built)
                BuildButtonsIfNeeded();
            for (int i = 0; i < _slots.Count; i++)
            {
                SkillButtonSlot slot = _slots[i];
                ActiveSkillState state = controller.Skills.GetSkill(slot.Id);
                slot.Button.interactable = state.IsReady;
                if (state.IsActive)
                {
                    slot.Background.color = ActiveColor;
                    slot.StatusText.text = $"ACTIVE {state.RemainingActiveTime:0.0}s";
                }
                else if (state.IsReady)
                {
                    slot.Background.color = ReadyColor;
                    slot.StatusText.text = "READY";
                }
                else
                {
                    slot.Background.color = CooldownColor;
                    slot.StatusText.text = $"{state.RemainingCooldown:0.0}s";
                }
            }
        }
        private void BuildButtonsIfNeeded()
        {
            if (_built || controller == null || controller.Skills == null || buttonContainer == null)
                return;
            VerticalLayoutGroup layout = buttonContainer.GetComponent<VerticalLayoutGroup>();
            if (layout == null)
            {
                layout = buttonContainer.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = _reserveTenSlots ? 6f : 10f;
                layout.padding = new RectOffset(6, 6, 12, 12);
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = false;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
            }
            IReadOnlyList<ActiveSkillState> skills = controller.Skills.Skills;
            for (int i = 0; i < skills.Count; i++)
            {
                ActiveSkillState skill = skills[i];
                GameObject btnObj = new GameObject($"SkillBtn_{skill.Id}", typeof(RectTransform), typeof(Image), typeof(Button));
                btnObj.transform.SetParent(buttonContainer, false);
                LayoutElement le = btnObj.AddComponent<LayoutElement>();
                le.preferredHeight = _reserveTenSlots ? 64f : 76f;
                le.minHeight = 64f;
                Image bg = btnObj.GetComponent<Image>();
                bg.color = ReadyColor;
                Button btn = btnObj.GetComponent<Button>();
                ActiveSkillId capturedId = skill.Id;
                btn.onClick.AddListener(() => controller.ActivateSkill(capturedId));
                if (iconLibrary != null)
                {
                    GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                    iconGo.transform.SetParent(btnObj.transform, false);
                    RectTransform iconRt = iconGo.GetComponent<RectTransform>();
                    iconRt.anchorMin = new Vector2(0.06f, 0.22f);
                    iconRt.anchorMax = new Vector2(0.28f, 0.78f);
                    iconRt.offsetMin = iconRt.offsetMax = Vector2.zero;
                    Image iconImg = iconGo.GetComponent<Image>();
                    iconImg.sprite = iconLibrary.GetSkillIcon(skill.Id.ToString());
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                }
                Vector2 titleMin = new Vector2(iconLibrary != null ? 0.3f : 0f, 0.45f);
                Vector2 statusMin = new Vector2(iconLibrary != null ? 0.3f : 0f, 0f);
                TextMeshProUGUI titleTmp = CreateLabel(btnObj.transform, "Title", skill.Name, 15f, FontStyles.Bold, titleMin, new Vector2(1f, 1f));
                TextMeshProUGUI statusTmp = CreateLabel(btnObj.transform, "Status", "READY", 13f, FontStyles.Normal, statusMin, new Vector2(1f, 0.48f));
                _slots.Add(new SkillButtonSlot
                {
                    Id = capturedId,
                    Button = btn,
                    Background = bg,
                    TitleText = titleTmp,
                    StatusText = statusTmp
                });
            }
            if (_reserveTenSlots)
            {
                for (int i = skills.Count; i < 10; i++)
                {
                    GameObject reserved = new GameObject($"ReservedSkillSlot_{i + 1}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                    reserved.transform.SetParent(buttonContainer, false);
                    reserved.GetComponent<Image>().color = CooldownColor;
                    reserved.GetComponent<Button>().interactable = false;
                    reserved.GetComponent<LayoutElement>().preferredHeight = 64f;
                    CreateLabel(reserved.transform, "Reserved", $"Slot {i + 1} • Unavailable", 14f, FontStyles.Normal, Vector2.zero, Vector2.one);
                }
            }
            _built = true;
        }
        private TextMeshProUGUI CreateLabel(Transform parent, string objName, string text, float fontSize, FontStyles style, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = new Vector2(4f, 2f);
            rt.offsetMax = new Vector2(-4f, -2f);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (optionalFont != null)
                tmp.font = optionalFont;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
