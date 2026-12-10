using System.Reflection;
using CosmicOre.Numbers;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CosmicOre.Tests.EditMode
{
    public class MiningHUDAutoBuilderTests
    {
        private GameObject _host;
        private GameObject _controllerObject;
        private MiningLoopController _controller;
        private MiningHUDAutoBuilder _builder;

        [SetUp]
        public void SetUp()
        {
            _controllerObject = new GameObject("HUDTestController");
            _controller = _controllerObject.AddComponent<MiningLoopController>();
            _controller.InitializeSession();
            _host = new GameObject("HUDTestHost");
            _host.SetActive(false);
            _builder = _host.AddComponent<MiningHUDAutoBuilder>();
            typeof(MiningHUDAutoBuilder).GetField("controller", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_builder, _controller);
            _builder.Build();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            Object.DestroyImmediate(_controllerObject);
        }

        [Test]
        public void Build_IsIdempotent_AndBindsAllNineCurrencyValuesToTMP()
        {
            RectTransform root = _builder.GeneratedRoot;
            _builder.Build();
            Assert.That(_builder.GeneratedRoot, Is.SameAs(root));
            MiningHUDView view = _host.GetComponent<MiningHUDView>();
            _controller.Wallet.SetBalance(CurrencyType.AbyssKeys, 42);
            _controller.Wallet.SetBalance(CurrencyType.Diamonds, 17);
            view.RefreshAll();
            Text[] pills = (Text[])typeof(MiningHUDView).GetField("currencyTexts", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);
            Assert.That(pills.Length, Is.EqualTo(9));
            Assert.That(((MiningHUDText)pills[8]).Label.text, Is.EqualTo("Abyss Keys: 42"));
            Assert.That(((MiningHUDText)pills[4]).Label.text, Is.EqualTo("Diamonds: 17"));
            for (int i = 0; i < pills.Length; i++)
                Assert.That(((MiningHUDText)pills[i]).Label.raycastTarget, Is.False);
        }

        [Test]
        public void BulkButtons_SelectRealPurchaseMode_WithoutEquipControls()
        {
            Transform layout = _builder.GeneratedRoot.Find("ReferenceLayout");
            layout.Find("PickaxePanel/BuyMode_X25").GetComponent<Button>().onClick.Invoke();
            Assert.That(_controller.ActiveBulkBuyMode, Is.EqualTo(BulkBuyMode.X25));
            Assert.That(layout.Find("PickaxePanel/SelectedBulk").GetComponent<MiningHUDText>().Label.text, Is.EqualTo("Buy: x25"));
            Assert.That(layout.Find("PickaxePanel/HighestAvailable").GetComponent<Button>(), Is.Not.Null);
            Assert.That(layout.Find("PickaxePanel/HighestOwned").GetComponent<Button>(), Is.Not.Null);
            Assert.That(layout.GetComponentsInChildren<Button>(true), Has.None.Matches<Button>(button => button.name.Contains("Equip")));
        }

        [Test]
        public void GeneratedRowBuyButton_PurchasesSelectedQuantity_AndRefreshesTMP()
        {
            MiningHUDView view = _host.GetComponent<MiningHUDView>();
            typeof(MiningHUDView).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
            _controller.Wallet.SetBalance(CurrencyType.Gold, 1e10);
            view.SelectBulkBuyMode(BulkBuyMode.X25);
            Transform content = _builder.GeneratedRoot.Find("ReferenceLayout/PickaxePanel/PickaxeScroll/Viewport/Content");
            PickaxeRowView row = null;
            foreach (PickaxeRowView candidate in content.GetComponentsInChildren<PickaxeRowView>(true))
                if (candidate.gameObject.activeSelf) { row = candidate; break; }
            Assert.That(row, Is.Not.Null);
            long previousLevel = _controller.Pickaxes.Pickaxes[0].Level;
            HyperDouble previousGold = _controller.Wallet.GetBalance(CurrencyType.Gold);
            row.transform.Find("Buy").GetComponent<Button>().onClick.Invoke();
            Assert.That(_controller.Pickaxes.Pickaxes[0].Level, Is.EqualTo(previousLevel + 25));
            Assert.That(_controller.Wallet.GetBalance(CurrencyType.Gold) < previousGold, Is.True);
            Assert.That(row.transform.Find("Level/TMP").GetComponent<TextMeshProUGUI>().text, Is.EqualTo($"Lv. {previousLevel + 25}"));
        }

        [Test]
        public void VirtualRoster_ScrollsToLastPickaxeWithBoundedRows()
        {
            MiningHUDView view = _host.GetComponent<MiningHUDView>();
            typeof(MiningHUDView).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
            view.RefreshAll();
            RectTransform content = (RectTransform)_builder.GeneratedRoot.Find("ReferenceLayout/PickaxePanel/PickaxeScroll/Viewport/Content");
            Assert.That(content.GetComponentsInChildren<PickaxeRowView>(true).Length, Is.InRange(13, 16));
            typeof(MiningHUDView).GetMethod("JumpToRow", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, new object[] { 999 });
            bool foundLast = false;
            foreach (PickaxeRowView row in content.GetComponentsInChildren<PickaxeRowView>(true))
            {
                if (row.gameObject.activeSelf && row.transform.Find("Name/TMP").GetComponent<TextMeshProUGUI>().text.StartsWith("#1000 "))
                    foundLast = true;
            }
            Assert.That(foundLast, Is.True);
        }

        [Test]
        public void LegacyTextAssignments_ReachClonedTMPLabels()
        {
            Transform template = _builder.GeneratedRoot.Find("ReferenceLayout/PickaxePanel/PickaxeScroll/Viewport/Content/PickaxeRowTemplate");
            GameObject clone = Object.Instantiate(template.gameObject, template.parent);
            Text legacy = clone.transform.Find("Name").GetComponent<Text>();
            legacy.text = "Purchased tool";
            Assert.That(clone.transform.Find("Name/TMP").GetComponent<TextMeshProUGUI>().text, Is.EqualTo("Purchased tool"));
            Assert.That(template.Find("Name/TMP").GetComponent<TextMeshProUGUI>().text, Is.EqualTo("Pickaxe"));
            Assert.That(legacy.enabled, Is.False);
        }
    }
}
