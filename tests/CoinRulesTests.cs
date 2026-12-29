using System;
using SquoinFilter;

public static class CoinRulesTests
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        int[] catalog = { 1, 5, 10, 20, 50, 100, 500, 1000 };
        var disabled = CoinRules.ParseDisabled("1, 5, 1, , 1000");
        Check(disabled.SetEquals(new[] { 1, 5 }), "Parse and exclude protected denominations");
        Check(CoinRules.ParseDisabled("100, 500, 1000").Count == 0, "Protected coins are always allowed");
        var allWristCoins = CoinRules.ParseDisabled("1, 5, 10, 20, 50, 100");
        Check(CoinRules.NextDenomination(50, catalog, allWristCoins) == 100, "Protected coins are valid replacements");
        Check(CoinRules.ParseDisabled(" ").Count == 0, "Blank disables filtering");
        bool rejected = false;
        try { CoinRules.ParseDisabled("1, -5"); }
        catch (FormatException) { rejected = true; }
        Check(rejected, "Reject invalid denominations");

        Check(CoinRules.NextDenomination(1, catalog, disabled) == 10, "Skip disabled denominations");
        Check(CoinRules.NextDenomination(5, catalog, disabled) == 10, "Replace with the next larger value");
        Check(CoinRules.NextDenomination(1000, catalog, disabled) == 0, "Highest denomination has no replacement");
        Check(CoinRules.NextDenomination(1, Array.Empty<int>(), disabled) == 0, "Empty catalog has no replacement");

        int paid = 0;
        for (int i = 0; i < 1000; i++)
            if (CoinRules.ReplaceOnRoll(1, 5, (i + 0.5) / 1000))
                paid += 5;
        Check(paid == 1000, "The 1-to-5 payout has the expected value");
        Check(!CoinRules.ReplaceOnRoll(1, 5, 0.2), "The chance is exactly 20 percent");
        Check(CoinRules.ReplaceOnRoll(5, 10, 0.49), "A 5-to-10 replacement has a 50 percent chance");
        Check(!CoinRules.ReplaceOnRoll(5, 0, 0), "No payout without a higher denomination");
        CheckCompensationRolls();
        Console.WriteLine("Coin rules passed");
    }

    private static void CheckCompensationRolls()
    {
        int selected = 0;
        int replaced = 0;
        for (int seed = -10000; seed < 10000; seed++)
        {
            // Model a disabled coin selected by the first native random draw.
            if (new Random(seed).NextDouble() >= 0.1) continue;
            selected++;
            if (CoinRules.ReplaceOnRoll(1, 5, CoinRules.CreateCompensationRolls(seed).NextDouble()))
                replaced++;
        }

        Check(Math.Abs((double)replaced / selected - 0.2) < 0.02,
              "Compensation odds hold for coins selected by native loot rolls");
        Check(CoinRules.CreateCompensationRolls(42).NextDouble() ==
              CoinRules.CreateCompensationRolls(42).NextDouble(), "Compensation is repeatable for the same seed");
    }
}
