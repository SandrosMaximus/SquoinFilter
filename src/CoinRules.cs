using System;
using System.Collections.Generic;
using System.Globalization;

namespace SquoinFilter
{
    internal static class CoinRules
    {
        internal const int AlwaysAllowedFrom = 100;
        internal static readonly IReadOnlyList<int> WristDenominations = Array.AsReadOnly(new[] { 1, 5, 10, 20, 50 });

        internal static HashSet<int> ParseDisabled(string values)
        {
            var disabled = new HashSet<int>();
            foreach (var value in values.Split(','))
            {
                var token = value.Trim();
                if (token.Length == 0) continue;
                if (!int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out int denomination)
                    || denomination <= 0)
                    throw new FormatException($"Invalid denomination '{token}'. Use comma-separated positive integers.");
                if (denomination < AlwaysAllowedFrom) disabled.Add(denomination);
            }

            return disabled;
        }

        internal static int NextDenomination(int removed, IEnumerable<int> ascending, HashSet<int> disabled)
        {
            foreach (int candidate in ascending)
                if (candidate > removed && !disabled.Contains(candidate))
                    return candidate;

            return 0;
        }

        internal static Random CreateCompensationRolls(int lootSeed)
        {
            // Mix the loot seed so native selection and compensation do not reuse the same draws.
            int compensationSeed = unchecked((lootSeed ^ 0x35A972D1) * 16777619);
            return new Random(compensationSeed);
        }

        internal static bool ReplaceOnRoll(int removed, int replacement, double roll) =>
            replacement > removed && roll < (double)removed / replacement;
    }
}
