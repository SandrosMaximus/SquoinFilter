using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Footlong.Content;

namespace SquoinFilter
{
    internal sealed class LootPlan
    {
        private readonly CoinFilter filter;
        private readonly Random rolls;
        private readonly ConditionalWeakTable<LootGenerationContext, IReadOnlyList<LootItem>> filtered = new();

        internal LootPlan(CoinFilter filter, int seed)
        {
            this.filter = filter;
            rolls = CoinRules.CreateCompensationRolls(seed);
        }

        // The game reads the same result once for its count and again to place it.
        // Share the plan between reads so a coin gets one roll.
        internal IReadOnlyList<LootItem> ForPlacement(LootGenerationContext context, IReadOnlyList<LootItem> original)
        {
            if (filtered.TryGetValue(context, out var saved)) return saved;

            List<LootItem> result = null;
            for (int i = 0; i < original.Count; i++)
            {
                var oldItem = original[i];
                var item = FilterCoin(oldItem);
                if (ReferenceEquals(oldItem, item))
                {
                    result?.Add(item);
                    continue;
                }

                if (result == null)
                {
                    result = new List<LootItem>(original.Count);
                    for (int previous = 0; previous < i; previous++)
                        result.Add(original[previous]);
                }

                if (item != null) result.Add(item);
            }

            saved = result ?? original;
            filtered.Add(context, saved);
            return saved;
        }

        private LootItem FilterCoin(LootItem item)
        {
            if (item == null) return null;
            var definition = filter.Apply(item.ItemDef, rolls);
            if (ReferenceEquals(definition, item.ItemDef)) return item;
            return definition ? new LootItem(definition) { MaterialCost = item.MaterialCost } : null;
        }
    }
}
