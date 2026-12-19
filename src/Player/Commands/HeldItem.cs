// Validates commands that inspect or prepare the item in the player's hand.
using System;
using SailCLI.Util;

namespace SailCLI.Player
{
    internal static partial class PlayerCommand
    {
        internal static class HeldItem
        {
            public const string Weight = "player get weight";
            public const string Cook = "player cook food";
            public const string Smoke = "player smoke food";

            public static ConsoleLine Execute(string[] args, IGameWorld world)
            {
                bool weigh = args[1].Equals("get", StringComparison.OrdinalIgnoreCase);
                bool smoke = args[1].Equals("smoke", StringComparison.OrdinalIgnoreCase);
                if (
                    args.Length != 3
                    || !args[2]
                        .Equals(weigh ? "weight" : "food", StringComparison.OrdinalIgnoreCase)
                )
                    return ConsoleLine.Error(
                        "Usage: "
                            + (
                                weigh ? Weight
                                : smoke ? Smoke
                                : Cook
                            )
                            + "."
                    );
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before using held items.");
                return weigh ? world.GetHeldWeight() : world.PrepareFood(smoke);
            }

            public static ConsoleLine DescribeWeight(float loaded, float? empty)
            {
                if (empty.HasValue)
                    return FormattableString.Invariant(
                        $"Crate weight: {empty.Value:0.###} kg empty, {loaded:0.###} kg loaded."
                    );
                return FormattableString.Invariant($"Held weight: {loaded:0.###} kg.");
            }
        }
    }
}
