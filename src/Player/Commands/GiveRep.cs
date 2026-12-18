// Adds reputation in one region while respecting Sailwind's reputation cap.
using System;
using SailCLI.Util;

namespace SailCLI.Player
{
    internal static partial class PlayerCommand
    {
        private static class GiveRep
        {
            public const string Syntax = "player give rep <alankh|emerald|aestrin> <amount>";
            private const string Usage = "Usage: " + Syntax + ". Enter a positive whole number.";
            private const int MaxReputation = 999999;

            // PortRegion order, with Aestrin named medi in the game.
            private static readonly string[] Regions = { "alankh", "emerald", "aestrin" };

            public static ConsoleLine Execute(string[] args, IGameWorld world)
            {
                if (args.Length != 5 || !TryAmount(args[4], out int amount))
                    return ConsoleLine.Error(Usage);

                string name = args[3].ToLowerInvariant();
                int region = Array.IndexOf(Regions, name);
                if (region < 0)
                    return ConsoleLine.Error(Usage);
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before giving reputation.");

                int? current = world.GetReputation(region);
                if (!current.HasValue)
                    return ConsoleLine.Error("Player reputation is unavailable.");
                if (current.Value >= MaxReputation)
                    return $"Reputation in {name} is already at the maximum of {MaxReputation}.";

                int added = Math.Min(amount, MaxReputation - current.Value);
                world.AddReputation(region: region, amount: added);
                return $"Added {added} reputation in {name}. Total: {current.Value + added}.";
            }
        }
    }
}
