using System;
using System.Collections.Generic;
using Footlong.Content;

namespace SquoinFilter
{
    internal sealed class CoinFilter
    {
        private readonly HashSet<int> disabled;
        private readonly bool compensate;
        private SortedDictionary<int, ItemDef> coinCatalog;

        internal CoinFilter(HashSet<int> disabled, bool compensate)
        {
            this.disabled = disabled;
            this.compensate = compensate;
        }

        internal bool Active => disabled.Count != 0;

        internal ItemDef Apply(ItemDef item, Random rolls)
        {
            var money = GetMoney(item);
            if (!money || money.Denomination >= CoinRules.AlwaysAllowedFrom || !disabled.Contains(money.Denomination))
                return item;

            if (!compensate) return null;
            if (!ContentLoadManager.IsInitialized) return item;
            coinCatalog ??= GetCoinCatalog();
            int replacement = CoinRules.NextDenomination(money.Denomination, coinCatalog.Keys, disabled);
            return replacement != 0 && CoinRules.ReplaceOnRoll(money.Denomination, replacement, rolls.NextDouble())
                ? coinCatalog[replacement]
                : null;
        }

        internal List<ItemDef> ForEquipment(List<ItemDef> items, int seed)
        {
            if (!Active || items == null || items.Count == 0) return items;

            var filtered = new List<ItemDef>(items.Count);
            var rolls = CoinRules.CreateCompensationRolls(seed);
            bool changed = false;
            foreach (var original in items)
            {
                var item = Apply(original, rolls);
                changed |= !ReferenceEquals(item, original);
                if (item) filtered.Add(item);
            }

            return changed ? filtered : items;
        }

        private static ItemMoneyDef GetMoney(ItemDef item) =>
            item && item.TryGetProperty(typeof(ItemMoneyDef), out var property) ? property as ItemMoneyDef : null;

        private static SortedDictionary<int, ItemDef> GetCoinCatalog()
        {
            var coins = new SortedDictionary<int, ItemDef>();
            foreach (var item in ContentLoadManager.GetAssetsOfType<ItemDef>())
            {
                var money = GetMoney(item);
                if (money && money.Denomination > 0 && !coins.ContainsKey(money.Denomination))
                    coins.Add(money.Denomination, item);
            }

            return coins;
        }
    }
}
