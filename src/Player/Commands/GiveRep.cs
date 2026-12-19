// Adds regional points or sets them to the threshold for a specific level.
using System;
using SailCLI.Util;

namespace SailCLI.Player
{
    internal static partial class PlayerCommand
    {
        private static class GiveRep
        {
            public const string Syntax = "player give rep <alankh|emerald|aestrin> <amount>";
            public const string LevelSyntax = "player set level <alankh|emerald|aestrin> <0-10>";
            private const string Usage = "Usage: " + Syntax + ". Enter a positive whole number.";
            private const int MaxReputation = 999999;

            // PortRegion order, with Aestrin named medi in the game.
            private static readonly string[] Regions = { "alankh", "emerald", "aestrin" };

            public static ConsoleLine Execute(
                string[] args,
                IGameWorld world,
                bool setLevel = false
            )
            {
                string usage = setLevel ? "Usage: " + LevelSyntax + "." : Usage;
                if (
                    args.Length != 5
                    || !TryAmount(args[4], out int amount, allowZero: setLevel)
                    || (setLevel && amount > 10)
                )
                    return ConsoleLine.Error(usage);

                string name = args[3].ToLowerInvariant();
                int region = Array.IndexOf(Regions, name);
                if (region < 0)
                    return ConsoleLine.Error(usage);
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before changing reputation.");

                int? current = world.GetReputation(region);
                if (!current.HasValue)
                    return ConsoleLine.Error("Player reputation is unavailable.");
                if (setLevel)
                {
                    int threshold = world.RequiredReputation(amount);
                    world.AddReputation(region: region, amount: threshold - current.Value);
                    return $"Set {name} to level {amount} ({threshold} reputation).";
                }
                if (current.Value >= MaxReputation)
                    return $"Reputation in {name} is already at the maximum of {MaxReputation}.";

                int added = Math.Min(amount, MaxReputation - current.Value);
                world.AddReputation(region: region, amount: added);
                return $"Added {added} reputation in {name}. Total: {current.Value + added}.";
            }
        }
    }
}
