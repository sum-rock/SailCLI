// Adds a positive whole amount to one currency balance.
using System;
using SailCLI.Util;

namespace SailCLI.Player
{
    internal static partial class PlayerCommand
    {
        private static class GiveMoney
        {
            public const string Syntax = "player give money <lions|dragons|crowns|gold> <amount>";
            private const string Usage = "Usage: " + Syntax + ". Enter a positive whole number.";

            // PlayerGold.currency stores the three regional currencies before Gold Lions.
            private static readonly string[] Currencies = { "lions", "dragons", "crowns", "gold" };

            public static ConsoleLine Execute(string[] args, IGameWorld world)
            {
                if (args.Length != 5 || !TryAmount(args[4], out int amount))
                    return ConsoleLine.Error(Usage);

                string currency = args[3].ToLowerInvariant();
                int index = Array.IndexOf(Currencies, currency);
                if (index < 0)
                    return ConsoleLine.Error(Usage);
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before giving money.");

                var balances = world.PlayerBalances;
                if (balances == null || index >= balances.Length)
                    return ConsoleLine.Error("Player balance is unavailable.");
                if (balances[index] > int.MaxValue - amount)
                    return ConsoleLine.Error("That amount would exceed the balance limit.");

                balances[index] += amount;
                return $"Added {amount} {currency}. Balance: {balances[index]}.";
            }
        }
    }
}
