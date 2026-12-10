using System;
using CosmicOre.Economy;
using CosmicOre.Numbers;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    [TestFixture]
    public class TradingAndWheelTests
    {
        private static void AssertHyperDoubleApproximately(HyperDouble expected, HyperDouble actual)
        {
            Assert.AreEqual(expected.Exponent, actual.Exponent, "HyperDouble exponents should match.");
            Assert.That(actual.Mantissa, Is.EqualTo(expected.Mantissa).Within(1e-9), "HyperDouble mantissas should match within tolerance.");
        }

        [Test]
        public void TradingPost_UnlocksAtFloor150AndCreatesResourceOffers()
        {
            var locked = new TradingPostModel(TradingPostModel.UnlockFloor - 1);
            locked.RefreshOffers(TradingPostModel.UnlockFloor - 1, 0);

            Assert.IsFalse(locked.IsUnlocked);
            Assert.AreEqual(0, locked.Offers.Count);

            var unlocked = new TradingPostModel(TradingPostModel.UnlockFloor);
            unlocked.RefreshOffers(TradingPostModel.UnlockFloor, 0);

            Assert.IsTrue(unlocked.IsUnlocked);
            Assert.AreEqual(3, unlocked.Offers.Count);
            foreach (TradeOffer offer in unlocked.Offers)
            {
                Assert.AreEqual(0, offer.PurchasesMade);
                Assert.GreaterOrEqual(offer.MaxPurchases, 1);
                Assert.AreNotEqual(CurrencyType.Taskium, offer.InputCurrency);
                Assert.AreNotEqual(CurrencyType.Taskium, offer.OutputCurrency);
            }
        }

        [Test]
        public void ExecuteTrade_DeductsInputAddsOutputAndEnforcesPurchaseLimit()
        {
            var model = new TradingPostModel(TradingPostModel.UnlockFloor);
            var wallet = new CurrencyWallet();
            model.RefreshOffers(TradingPostModel.UnlockFloor, 0);
            TradeOffer offer = model.Offers[0];
            wallet.Add(offer.InputCurrency, offer.InputAmount * offer.MaxPurchases);
            HyperDouble initialOutput = wallet.GetBalance(offer.OutputCurrency);

            for (int i = 0; i < offer.MaxPurchases; i++)
                Assert.IsTrue(model.ExecuteTrade(offer.OfferId, wallet));

            Assert.AreEqual(offer.MaxPurchases, offer.PurchasesMade);
            AssertHyperDoubleApproximately(HyperDouble.Zero, wallet.GetBalance(offer.InputCurrency));
            AssertHyperDoubleApproximately(initialOutput + offer.OutputAmount * offer.MaxPurchases, wallet.GetBalance(offer.OutputCurrency));
            Assert.IsFalse(model.ExecuteTrade(offer.OfferId, wallet));
        }

        [Test]
        public void ExecuteTrade_RejectsInsufficientCurrencyWithoutChangingWalletOrOffer()
        {
            var model = new TradingPostModel(TradingPostModel.UnlockFloor);
            var wallet = new CurrencyWallet();
            model.RefreshOffers(TradingPostModel.UnlockFloor, 0);
            TradeOffer offer = model.Offers[0];
            wallet.Add(offer.InputCurrency, offer.InputAmount - (HyperDouble)1.0);

            Assert.IsFalse(model.ExecuteTrade(offer.OfferId, wallet));
            AssertHyperDoubleApproximately(offer.InputAmount - (HyperDouble)1.0, wallet.GetBalance(offer.InputCurrency));
            AssertHyperDoubleApproximately(HyperDouble.Zero, wallet.GetBalance(offer.OutputCurrency));
            Assert.AreEqual(0, offer.PurchasesMade);
        }

        [Test]
        public void TickRotation_RefreshesAutomaticallyWhenTimerExpires()
        {
            var model = new TradingPostModel(TradingPostModel.UnlockFloor);
            model.RefreshOffers(TradingPostModel.UnlockFloor, 1);
            int startingIndex = model.RotationIndex;
            string firstOfferId = model.Offers[0].OfferId;

            model.TickRotation(TradingPostModel.RotationDurationSeconds - 1.0, TradingPostModel.UnlockFloor, 1);
            Assert.AreEqual(1.0, model.SecondsUntilRefresh);
            Assert.AreEqual(startingIndex, model.RotationIndex);

            model.TickRotation(1.0, TradingPostModel.UnlockFloor, 1);
            Assert.AreEqual(startingIndex + 1, model.RotationIndex);
            Assert.AreEqual(TradingPostModel.RotationDurationSeconds, model.SecondsUntilRefresh);
            Assert.AreNotEqual(firstOfferId, model.Offers[0].OfferId);
        }

        [Test]
        public void ForceRefreshWithDiamonds_SpendsCostAndRejectsUnaffordableRefresh()
        {
            var model = new TradingPostModel(TradingPostModel.UnlockFloor);
            var wallet = new CurrencyWallet();
            model.RefreshOffers(TradingPostModel.UnlockFloor, 0);
            string originalOfferId = model.Offers[0].OfferId;
            wallet.Add(CurrencyType.Diamonds, (HyperDouble)5.0);

            Assert.IsTrue(model.ForceRefreshWithDiamonds(wallet, (HyperDouble)2.0, TradingPostModel.UnlockFloor, 0));
            AssertHyperDoubleApproximately((HyperDouble)3.0, wallet.GetBalance(CurrencyType.Diamonds));
            Assert.AreEqual(2, model.RotationIndex);
            Assert.AreNotEqual(originalOfferId, model.Offers[0].OfferId);

            string refreshedOfferId = model.Offers[0].OfferId;
            Assert.IsFalse(model.ForceRefreshWithDiamonds(wallet, (HyperDouble)4.0, TradingPostModel.UnlockFloor, 0));
            AssertHyperDoubleApproximately((HyperDouble)3.0, wallet.GetBalance(CurrencyType.Diamonds));
            Assert.AreEqual(refreshedOfferId, model.Offers[0].OfferId);
        }

        [Test]
        public void DailyRewards_UnlockAtFloor25AndBlockSameUtcDayClaims()
        {
            var model = new DailyWheelModel(DailyWheelModel.DailyRewardsUnlockFloor - 1);
            var wallet = new CurrencyWallet();
            DateTime day = new DateTime(2026, 12, 10, 22, 30, 0, DateTimeKind.Utc);

            Assert.IsFalse(model.IsDailyRewardsUnlocked);
            Assert.IsFalse(model.CanClaimDaily(day));
            Assert.IsFalse(model.ClaimDailyReward(day, wallet));
            AssertHyperDoubleApproximately(HyperDouble.Zero, wallet.GetBalance(CurrencyType.Diamonds));

            model.SetHighestPassedFloor(DailyWheelModel.DailyRewardsUnlockFloor);
            Assert.IsTrue(model.IsDailyRewardsUnlocked);
            Assert.IsTrue(model.CanClaimDaily(day));
            Assert.IsTrue(model.ClaimDailyReward(day, wallet));
            Assert.AreEqual(1, model.CurrentStreakDays);
            Assert.AreEqual(day.Date.Ticks / TimeSpan.TicksPerDay, model.LastClaimUtcDayNumber);
            AssertHyperDoubleApproximately((HyperDouble)1.0, wallet.GetBalance(CurrencyType.Diamonds));
            AssertHyperDoubleApproximately((HyperDouble)10.0, wallet.GetBalance(CurrencyType.CosmicShards));

            Assert.IsFalse(model.CanClaimDaily(day.AddHours(1)));
            Assert.IsFalse(model.ClaimDailyReward(day.AddHours(1), wallet));
            Assert.AreEqual(1, model.CurrentStreakDays);
            AssertHyperDoubleApproximately((HyperDouble)1.0, wallet.GetBalance(CurrencyType.Diamonds));
        }

        [Test]
        public void DailyRewards_DateTimeMinValueCanBeClaimedOnlyOnce()
        {
            var model = new DailyWheelModel(DailyWheelModel.DailyRewardsUnlockFloor);
            var wallet = new CurrencyWallet();
            DateTime firstUtcDay = DateTime.MinValue;

            Assert.IsTrue(model.CanClaimDaily(firstUtcDay));
            Assert.IsTrue(model.ClaimDailyReward(firstUtcDay, wallet));
            Assert.AreEqual(0, model.LastClaimUtcDayNumber);
            Assert.IsFalse(model.CanClaimDaily(firstUtcDay.AddHours(1)));
            Assert.IsFalse(model.ClaimDailyReward(firstUtcDay.AddHours(1), wallet));
            Assert.AreEqual(1, model.CurrentStreakDays);
            AssertHyperDoubleApproximately((HyperDouble)1.0, wallet.GetBalance(CurrencyType.Diamonds));
        }

        [Test]
        public void DailyRewards_ConsecutiveClaimsEscalateAndAwardWeeklyBonusToken()
        {
            var model = new DailyWheelModel(DailyWheelModel.DailyRewardsUnlockFloor);
            var wallet = new CurrencyWallet();
            DateTime firstDay = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

            for (int day = 0; day < 7; day++)
            {
                Assert.IsTrue(model.ClaimDailyReward(firstDay.AddDays(day), wallet));
                Assert.AreEqual(day + 1, model.CurrentStreakDays);
            }

            AssertHyperDoubleApproximately((HyperDouble)28.0, wallet.GetBalance(CurrencyType.Diamonds));
            AssertHyperDoubleApproximately((HyperDouble)280.0, wallet.GetBalance(CurrencyType.CosmicShards));
            Assert.AreEqual(1, model.BonusSpinTokens);
        }

        [Test]
        public void DailyRewards_MissedUtcDayResetsStreakToOne()
        {
            var model = new DailyWheelModel(DailyWheelModel.DailyRewardsUnlockFloor);
            var wallet = new CurrencyWallet();
            DateTime firstDay = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc);

            Assert.IsTrue(model.ClaimDailyReward(firstDay, wallet));
            Assert.IsTrue(model.ClaimDailyReward(firstDay.AddDays(1), wallet));
            Assert.IsTrue(model.ClaimDailyReward(firstDay.AddDays(3), wallet));

            Assert.AreEqual(1, model.CurrentStreakDays);
            AssertHyperDoubleApproximately((HyperDouble)4.0, wallet.GetBalance(CurrencyType.Diamonds));
            AssertHyperDoubleApproximately((HyperDouble)40.0, wallet.GetBalance(CurrencyType.CosmicShards));
        }

        [Test]
        public void LuckyWheel_UnlocksAtFloor75AndUsesFreeSpinBeforeBonusToken()
        {
            var model = new DailyWheelModel(DailyWheelModel.LuckyWheelUnlockFloor - 1);
            var wallet = new CurrencyWallet();
            DateTime day = new DateTime(2026, 7, 1, 8, 0, 0, DateTimeKind.Utc);

            Assert.IsFalse(model.IsLuckyWheelUnlocked);
            Assert.IsNull(model.SpinWheel(day, wallet, 17));
            model.SetHighestPassedFloor(DailyWheelModel.LuckyWheelUnlockFloor);
            Assert.IsTrue(model.IsLuckyWheelUnlocked);
            Assert.AreEqual(0, model.FreeSpinsAvailable);

            WheelRewardSegment freeReward = model.SpinWheel(day, wallet, 17);
            Assert.IsNotNull(freeReward);
            Assert.AreEqual(0, model.FreeSpinsAvailable);
            Assert.IsNull(model.SpinWheel(day, wallet, 17));

            model.AddBonusSpinTokens(1);
            WheelRewardSegment bonusReward = model.SpinWheel(day.AddHours(2), wallet, 17);
            Assert.IsNotNull(bonusReward);
            Assert.AreEqual(0, model.BonusSpinTokens);
            Assert.AreEqual(0, model.FreeSpinsAvailable);

            WheelRewardSegment nextDayFreeReward = model.SpinWheel(day.AddDays(1), wallet, 17);
            Assert.IsNotNull(nextDayFreeReward);
            Assert.AreEqual(0, model.FreeSpinsAvailable);
        }

        [Test]
        public void LuckyWheel_UsesDeterministicWeightedSelectionAndDepositsReward()
        {
            WheelRewardSegment[] segments =
            {
                new WheelRewardSegment("low", "Low", CurrencyType.Diamonds, (HyperDouble)2.0, 1.0),
                new WheelRewardSegment("high", "High", CurrencyType.CosmicShards, (HyperDouble)7.0, 3.0)
            };
            var first = new DailyWheelModel(DailyWheelModel.LuckyWheelUnlockFloor, segments);
            var second = new DailyWheelModel(DailyWheelModel.LuckyWheelUnlockFloor, segments);
            var firstWallet = new CurrencyWallet();
            var secondWallet = new CurrencyWallet();
            DateTime day = new DateTime(2026, 8, 3, 0, 0, 0, DateTimeKind.Utc);

            WheelRewardSegment firstResult = first.SpinWheel(day, firstWallet, 12345);
            WheelRewardSegment secondResult = second.SpinWheel(day, secondWallet, 12345);

            Assert.AreEqual(firstResult.SegmentId, secondResult.SegmentId);
            if (firstResult.RewardCurrency == CurrencyType.Diamonds)
                AssertHyperDoubleApproximately((HyperDouble)2.0, firstWallet.GetBalance(CurrencyType.Diamonds));
            else
                AssertHyperDoubleApproximately((HyperDouble)7.0, firstWallet.GetBalance(CurrencyType.CosmicShards));
        }
    }
}
