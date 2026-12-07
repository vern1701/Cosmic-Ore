using System;
using System.Collections.Generic;

namespace CosmicOre.Numbers
{
    public enum CurrencyType
    {
        Gold = 0,
        CosmicShards = 1,
        Taskium = 2,
        SkillStones = 3,
        Diamonds = 4,
        Essences = 5,
        Elementium = 6,
        DungeonKeys = 7,
        AbyssKeys = 8
    }

    public class CurrencyWallet
    {
        private readonly Dictionary<CurrencyType, HyperDouble> _balances = new Dictionary<CurrencyType, HyperDouble>();

        public event Action<CurrencyType, HyperDouble> OnBalanceChanged;

        public CurrencyWallet()
        {
            foreach (CurrencyType type in Enum.GetValues(typeof(CurrencyType)))
            {
                _balances[type] = HyperDouble.Zero;
            }
        }

        public HyperDouble GetBalance(CurrencyType type)
        {
            return _balances.TryGetValue(type, out HyperDouble value) ? value : HyperDouble.Zero;
        }

        public void SetBalance(CurrencyType type, HyperDouble amount)
        {
            if (amount < HyperDouble.Zero)
            {
                amount = HyperDouble.Zero;
            }

            _balances[type] = amount;
            OnBalanceChanged?.Invoke(type, amount);
        }

        public void Add(CurrencyType type, HyperDouble amount)
        {
            if (amount <= HyperDouble.Zero)
            {
                return;
            }

            HyperDouble updated = GetBalance(type) + amount;
            _balances[type] = updated;
            OnBalanceChanged?.Invoke(type, updated);
        }

        public bool CanAfford(CurrencyType type, HyperDouble cost)
        {
            if (cost <= HyperDouble.Zero)
            {
                return true;
            }

            return GetBalance(type) >= cost;
        }

        public bool TrySpend(CurrencyType type, HyperDouble cost)
        {
            if (cost < HyperDouble.Zero)
            {
                return false;
            }

            if (cost == HyperDouble.Zero)
            {
                return true;
            }

            HyperDouble current = GetBalance(type);
            if (current < cost)
            {
                return false;
            }

            HyperDouble updated = current - cost;
            _balances[type] = updated;
            OnBalanceChanged?.Invoke(type, updated);
            return true;
        }
    }
}
