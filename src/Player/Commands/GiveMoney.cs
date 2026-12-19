// Adds to or replaces one currency balance.
using System;
using SailCLI.Util;

namespace SailCLI.Player
{
    internal static partial class PlayerCommand
    {
        private static class GiveMoney
        {
            public const string Syntax = "player give money <lions|dragons|crowns|gold> <amount>";
            public const string SetSyntax = "player set money <lions|dragons|crowns|gold> <amount>";
            private const string Usage = "Usage: " + Syntax + ". Enter a positive whole number.";

            // PlayerGold.currency stores the three regional currencies before Gold Lions.
            private static readonly string[] Currencies = { "lions", "dragons", "crowns", "gold" };

            public static ConsoleLine Execute(string[] args, IGameWorld world, bool replace = false)
            {
                string usage = replace
                    ? "Usage: " + SetSyntax + ". Enter a nonnegative whole number."
                    : Usage;
                if (args.Length != 5 || !TryAmount(args[4], out int amount, allowZero: replace))
                    return ConsoleLine.Error(usage);

                string currency = args[3].ToLowerInvariant();
                int index = Array.IndexOf(Currencies, currency);
                if (index < 0)
                    return ConsoleLine.Error(usage);
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before changing money.");

                var balances = world.PlayerBalances;
                if (balances == null || index >= balances.Length)
                    return ConsoleLine.Error("Player balance is unavailable.");
                if (replace)
                {
                    balances[index] = amount;
                    return $"Set {currency} balance to {amount}.";
                }
                if (balances[index] > int.MaxValue - amount)
                    return ConsoleLine.Error("That amount would exceed the balance limit.");

                balances[index] += amount;
                return $"Added {amount} {currency}. Balance: {balances[index]}.";
            }
        }
    }
}
