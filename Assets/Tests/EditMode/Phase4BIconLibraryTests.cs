using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using CosmicOre.Numbers;

namespace CosmicOre.Tests.EditMode
{
    public class Phase4BIconLibraryTests
    {
        private CosmicOreIconLibrary _library;
        private readonly List<Object> _createdObjects = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _library = ScriptableObject.CreateInstance<CosmicOreIconLibrary>();
            _createdObjects.Add(_library);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _createdObjects.Count; i++)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();
        }

        [Test]
        public void MissingIcons_ReturnNonNullProceduralFallbackSprite()
        {
            Sprite fallback = _library.GetFallbackSprite();
            Assert.IsNotNull(fallback);
            Assert.AreEqual(32f, fallback.rect.width, 0.01f);
            Assert.AreEqual(32f, fallback.rect.height, 0.01f);

            Assert.AreSame(fallback, _library.GetSkillIcon("unknown_skill"));
            Assert.AreSame(fallback, _library.GetPickaxeIcon("unknown_pickaxe", 99));
            Assert.AreSame(fallback, _library.GetCurrencyIcon(CurrencyType.Gold));
        }

        [Test]
        public void GetSkillIcon_MatchesConfiguredIdCaseInsensitively()
        {
            Sprite customSkillSprite = CreateTestSprite("PowerStrikeIcon");
            SetPrivateList(_library, "skillIcons", new List<CosmicOreIconLibrary.NamedSpriteEntry>
            {
                new CosmicOreIconLibrary.NamedSpriteEntry { id = "power_strike", icon = customSkillSprite }
            });

            Assert.AreSame(customSkillSprite, _library.GetSkillIcon("power_strike"));
            Assert.AreSame(customSkillSprite, _library.GetSkillIcon("POWER_STRIKE"));
            Assert.AreSame(customSkillSprite, _library.GetSkillIcon("PowerStrike"));
            Assert.AreSame(_library.GetFallbackSprite(), _library.GetSkillIcon("overdrive"));
        }

        [Test]
        public void GetOreIcon_WrapsPositiveAndNegativeIndicesByOreCount()
        {
            Sprite firstOre = CreateTestSprite("FirstOre");
            Sprite secondOre = CreateTestSprite("SecondOre");
            _library.Ores = new List<Sprite> { firstOre, secondOre };

            Assert.AreSame(firstOre, _library.GetOreIcon(0));
            Assert.AreSame(secondOre, _library.GetOreIcon(1));
            Assert.AreSame(firstOre, _library.GetOreIcon(2));
            Assert.AreSame(secondOre, _library.GetOreIcon(-1));
        }

        [Test]
        public void GetPickaxeIcon_ResolvesRoleFallbackByIndexWhenExplicitIdMissing()
        {
            Sprite clickSprite = CreateTestSprite("ClickPickIcon");
            Sprite dpsSprite = CreateTestSprite("DpsPickIcon");

            SetPrivateList(_library, "pickaxeIcons", new List<CosmicOreIconLibrary.NamedSpriteEntry>
            {
                new CosmicOreIconLibrary.NamedSpriteEntry { id = "click_pickaxe", icon = clickSprite },
                new CosmicOreIconLibrary.NamedSpriteEntry { id = "dps_pickaxe", icon = dpsSprite }
            });

            // Pickaxe #0 resolves to click_pickaxe, while #1+ resolve to dps_pickaxe
            Assert.AreSame(clickSprite, _library.GetPickaxeIcon("stardust_pick", pickaxeIndex: 0));
            Assert.AreSame(dpsSprite, _library.GetPickaxeIcon("iron_pick", pickaxeIndex: 1));
            Assert.AreSame(dpsSprite, _library.GetPickaxeIcon("cosmic_drill", pickaxeIndex: 25));
        }

        [Test]
        public void GetCurrencyIcon_ReturnsMatchingCurrencySprite()
        {
            Sprite shardSprite = CreateTestSprite("CosmicShardIcon");
            SetPrivateList(_library, "currencyIcons", new List<CosmicOreIconLibrary.CurrencySpriteEntry>
            {
                new CosmicOreIconLibrary.CurrencySpriteEntry { currencyType = CurrencyType.CosmicShards, icon = shardSprite }
            });

            Assert.AreSame(shardSprite, _library.GetCurrencyIcon(CurrencyType.CosmicShards));
            Assert.AreSame(_library.GetFallbackSprite(), _library.GetCurrencyIcon(CurrencyType.Taskium));
        }

        private Sprite CreateTestSprite(string spriteName)
        {
            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f));
            sprite.name = spriteName;
            _createdObjects.Add(tex);
            _createdObjects.Add(sprite);
            return sprite;
        }

        private static void SetPrivateList<T>(object target, string fieldName, List<T> value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }
    }
}
