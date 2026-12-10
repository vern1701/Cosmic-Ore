using System;
using System.Collections.Generic;
using UnityEngine;

namespace CosmicOre.Numbers
{
    [CreateAssetMenu(fileName = "CosmicOreIconLibrary", menuName = "Cosmic Ore/Icon Library")]
    public class CosmicOreIconLibrary : ScriptableObject
    {
        [Serializable]
        public struct NamedSpriteEntry
        {
            public string id;
            public Sprite icon;
        }

        [Serializable]
        public struct CurrencySpriteEntry
        {
            public CurrencyType currencyType;
            public Sprite icon;
        }

        [Header("Default Fallback")]
        [SerializeField] private Sprite defaultFallbackIcon;

        [Header("Active Skills (e.g., power_strike, critical_surge, overdrive, gold_rush)")]
        [SerializeField] private List<NamedSpriteEntry> skillIcons = new List<NamedSpriteEntry>();

        [Header("Pickaxe Roles & Tiers (e.g., click_pickaxe, dps_pickaxe, tier_1)")]
        [SerializeField] private List<NamedSpriteEntry> pickaxeIcons = new List<NamedSpriteEntry>();

        [Header("Currencies (Gold, CosmicShards, Taskium, SkillStones)")]
        [SerializeField] private List<CurrencySpriteEntry> currencyIcons = new List<CurrencySpriteEntry>();

            // --- Your existing 3 categories are already here ---
            // (Currency, Pickaxe, Skills lists)

            // --- Paste the new categories right below them ---
            [Header("Ores & Stage Visuals")]
            public List<Sprite> Ores = new List<Sprite>();
            public List<Sprite> SpaceBackdrops = new List<Sprite>();

            [Header("Meta & UI Icons")]
            public List<Sprite> UiMeta = new List<Sprite>();

            // --- Your existing helper methods stay below this ---

        private static Sprite _runtimeFallbackSprite;

        public Sprite GetOreIcon(int index)
        {
            if (Ores == null || Ores.Count == 0)
            {
                return GetFallbackSprite();
            }

            int oreIndex = index % Ores.Count;
            if (oreIndex < 0)
            {
                oreIndex += Ores.Count;
            }

            Sprite ore = Ores[oreIndex];
            return ore != null ? ore : GetFallbackSprite();
        }

        public Sprite GetSkillIcon(string skillId)
        {
            return FindById(skillIcons, skillId) ?? GetFallbackSprite();
        }

        public Sprite GetPickaxeIcon(string roleOrTierId, int pickaxeIndex = -1)
        {
            Sprite match = FindById(pickaxeIcons, roleOrTierId);
            if (match != null) return match;

            // Role-based automatic lookup: #0 is Click Pickaxe, #1+ are DPS Pickaxes
            if (pickaxeIndex == 0)
            {
                match = FindById(pickaxeIcons, "click_pickaxe");
                if (match != null) return match;
            }
            else if (pickaxeIndex > 0)
            {
                match = FindById(pickaxeIcons, "dps_pickaxe");
                if (match != null) return match;
            }

            return GetFallbackSprite();
        }

        public Sprite GetCurrencyIcon(CurrencyType currencyType)
        {
            if (currencyIcons != null)
            {
                for (int i = 0; i < currencyIcons.Count; i++)
                {
                    if (currencyIcons[i].currencyType == currencyType && currencyIcons[i].icon != null)
                    {
                        return currencyIcons[i].icon;
                    }
                }
            }

            return GetFallbackSprite();
        }
        public Sprite GetFallbackSprite()
        {
            if (defaultFallbackIcon != null)
            {
                return defaultFallbackIcon;
            }

            if (_runtimeFallbackSprite == null)
            {
                Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                Color32[] pixels = new Color32[32 * 32];
                Color32 border = new Color32(255, 215, 0, 255);
                Color32 fill = new Color32(45, 65, 95, 255);

                for (int y = 0; y < 32; y++)
                {
                    for (int x = 0; x < 32; x++)
                    {
                        bool isEdge = x < 2 || x >= 30 || y < 2 || y >= 30;
                        pixels[y * 32 + x] = isEdge ? border : fill;
                    }
                }

                tex.SetPixels32(pixels);
                tex.Apply();
                _runtimeFallbackSprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
                _runtimeFallbackSprite.name = "ProceduralFallbackIcon";
            }

            return _runtimeFallbackSprite;
        }

        private static Sprite FindById(List<NamedSpriteEntry> entries, string id)
        {
            if (entries == null || string.IsNullOrWhiteSpace(id)) return null;

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].icon != null && IdsMatch(entries[i].id, id))
                {
                    return entries[i].icon;
                }
            }

            return null;
        }

        private static bool IdsMatch(string left, string right)
        {
            if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right)) return false;

            int leftIndex = 0;
            int rightIndex = 0;
            while (true)
            {
                while (leftIndex < left.Length && !char.IsLetterOrDigit(left[leftIndex])) leftIndex++;
                while (rightIndex < right.Length && !char.IsLetterOrDigit(right[rightIndex])) rightIndex++;

                bool leftEnded = leftIndex >= left.Length;
                bool rightEnded = rightIndex >= right.Length;
                if (leftEnded || rightEnded) return leftEnded && rightEnded;
                if (char.ToLowerInvariant(left[leftIndex]) != char.ToLowerInvariant(right[rightIndex])) return false;

                leftIndex++;
                rightIndex++;
            }
        }
    }
}
