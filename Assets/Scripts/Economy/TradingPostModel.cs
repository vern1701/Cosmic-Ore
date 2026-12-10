using System;
using System.Collections.Generic;
using CosmicOre.Numbers;

namespace CosmicOre.Economy
{
    public sealed class TradeOffer
    {
        public string OfferId { get; }
        public CurrencyType InputCurrency { get; }
        public HyperDouble InputAmount { get; }
        public CurrencyType OutputCurrency { get; }
        public HyperDouble OutputAmount { get; }
        public int MaxPurchases { get; }
        public int PurchasesMade { get; internal set; }

        internal TradeOffer(
            string offerId,
            CurrencyType inputCurrency,
            HyperDouble inputAmount,
            CurrencyType outputCurrency,
            HyperDouble outputAmount,
            int maxPurchases)
        {
            if (maxPurchases < 1)
                throw new ArgumentOutOfRangeException(nameof(maxPurchases), "An offer must allow at least one purchase.");

            OfferId = offerId;
            InputCurrency = inputCurrency;
            InputAmount = inputAmount;
            OutputCurrency = outputCurrency;
            OutputAmount = outputAmount;
            MaxPurchases = maxPurchases;
        }
    }

    public sealed class TradingPostModel
    {
        public const int UnlockFloor = 150;
        public const double RotationDurationSeconds = 3600.0;
        private const int OffersPerRotation = 3;

        private readonly List<TradeOffer> _offers = new List<TradeOffer>();
        private readonly IReadOnlyList<TradeOffer> _readOnlyOffers;
        private static readonly TradeTemplate[] Templates =
        {
            new TradeTemplate("gold-shards", CurrencyType.Gold, 100.0, CurrencyType.CosmicShards, 1.0),
            new TradeTemplate("shards-elementium", CurrencyType.CosmicShards, 25.0, CurrencyType.Elementium, 1.0),
            new TradeTemplate("elementium-skillstones", CurrencyType.Elementium, 10.0, CurrencyType.SkillStones, 1.0),
            new TradeTemplate("diamonds-dungeonkeys", CurrencyType.Diamonds, 1.0, CurrencyType.DungeonKeys, 1.0)
        };

        public int HighestPassedFloor { get; private set; }
        public bool IsUnlocked => HighestPassedFloor >= UnlockFloor;
        public IReadOnlyList<TradeOffer> Offers => _readOnlyOffers;
        public double SecondsUntilRefresh { get; private set; } = RotationDurationSeconds;
        public int RotationSeed { get; private set; }
        public int RotationIndex { get; private set; }

        public TradingPostModel(int highestPassedFloor = 0)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
            _readOnlyOffers = _offers.AsReadOnly();
        }

        public void SetHighestPassedFloor(int floor)
        {
            HighestPassedFloor = Math.Max(HighestPassedFloor, Math.Max(0, floor));
        }

        public void RefreshOffers(int currentFloor, int prestigeLayer)
        {
            currentFloor = Math.Max(0, currentFloor);
            prestigeLayer = Math.Max(0, prestigeLayer);
            SetHighestPassedFloor(currentFloor);
            unchecked
            {
                RotationIndex++;
                RotationSeed = currentFloor * 397 ^ prestigeLayer * 31 ^ RotationIndex * 7919;
            }

            _offers.Clear();
            SecondsUntilRefresh = RotationDurationSeconds;
            if (currentFloor < UnlockFloor)
                return;

            int startIndex = (int)((uint)RotationSeed % (uint)Templates.Length);
            HyperDouble scale = (HyperDouble)(1.0 + currentFloor / 100.0 + prestigeLayer * 0.25);
            for (int i = 0; i < OffersPerRotation; i++)
            {
                TradeTemplate template = Templates[(startIndex + i) % Templates.Length];
                HyperDouble inputAmount = (HyperDouble)template.InputAmount * scale;
                HyperDouble outputAmount = (HyperDouble)template.OutputAmount * scale;
                string offerId = "trade-" + RotationIndex + "-" + template.Id;
                _offers.Add(new TradeOffer(
                    offerId,
                    template.InputCurrency,
                    inputAmount,
                    template.OutputCurrency,
                    outputAmount,
                    maxPurchases: 3));
            }
        }

        public void TickRotation(double deltaSeconds, int currentFloor, int prestigeLayer)
        {
            if (double.IsNaN(deltaSeconds) || double.IsInfinity(deltaSeconds) || deltaSeconds < 0.0)
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "Elapsed time must be finite and nonnegative.");

            SetHighestPassedFloor(currentFloor);
            if (deltaSeconds == 0.0)
                return;

            SecondsUntilRefresh -= deltaSeconds;
            if (SecondsUntilRefresh <= 0.0)
                RefreshOffers(currentFloor, prestigeLayer);
        }

        public bool ExecuteTrade(string offerId, CurrencyWallet wallet)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if (!IsUnlocked || string.IsNullOrWhiteSpace(offerId))
                return false;

            TradeOffer offer = _offers.Find(candidate => string.Equals(candidate.OfferId, offerId, StringComparison.Ordinal));
            if (offer == null || offer.PurchasesMade >= offer.MaxPurchases || !wallet.CanAfford(offer.InputCurrency, offer.InputAmount))
                return false;

            if (!wallet.TrySpend(offer.InputCurrency, offer.InputAmount))
                return false;

            wallet.Add(offer.OutputCurrency, offer.OutputAmount);
            offer.PurchasesMade++;
            return true;
        }

        public void RestoreState(int highestPassedFloor, double secondsUntilRefresh, int rotationSeed, int rotationIndex,
            IEnumerable<TradeOffer> offers)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
            SecondsUntilRefresh = double.IsNaN(secondsUntilRefresh) || double.IsInfinity(secondsUntilRefresh)
                ? RotationDurationSeconds
                : Math.Max(0.0, Math.Min(RotationDurationSeconds, secondsUntilRefresh));
            RotationSeed = rotationSeed;
            RotationIndex = Math.Max(0, rotationIndex);
            _offers.Clear();
            if (offers != null)
            {
                foreach (TradeOffer offer in offers)
                {
                    if (offer != null && offer.MaxPurchases > 0)
                    {
                        offer.PurchasesMade = Math.Max(0, Math.Min(offer.MaxPurchases, offer.PurchasesMade));
                        _offers.Add(offer);
                    }
                }
            }
        }

        public bool ForceRefreshWithDiamonds(
            CurrencyWallet wallet,
            HyperDouble diamondCost,
            int currentFloor,
            int prestigeLayer)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if (diamondCost < HyperDouble.Zero)
                throw new ArgumentOutOfRangeException(nameof(diamondCost), "Diamond cost cannot be negative.");
            if (currentFloor < UnlockFloor || !wallet.TrySpend(CurrencyType.Diamonds, diamondCost))
                return false;

            RefreshOffers(currentFloor, prestigeLayer);
            return true;
        }

        private sealed class TradeTemplate
        {
            public string Id { get; }
            public CurrencyType InputCurrency { get; }
            public double InputAmount { get; }
            public CurrencyType OutputCurrency { get; }
            public double OutputAmount { get; }

            public TradeTemplate(string id, CurrencyType inputCurrency, double inputAmount, CurrencyType outputCurrency, double outputAmount)
            {
                Id = id;
                InputCurrency = inputCurrency;
                InputAmount = inputAmount;
                OutputCurrency = outputCurrency;
                OutputAmount = outputAmount;
            }
        }
    }
}
