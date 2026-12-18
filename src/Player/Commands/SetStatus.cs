// Sets one or all of the player's needs to a percentage.
using System;
using System.Globalization;
using SailCLI.Util;

namespace SailCLI.Player
{
    internal static partial class PlayerCommand
    {
        private static class SetStatus
        {
            public const string Syntax = "player set status <hunger|sleep|thirst|all> <0-100>";
            private const string Usage = "Usage: " + Syntax + ".";

            public static ConsoleLine Execute(string[] args, IGameWorld world)
            {
                if (
                    args.Length != 5
                    || !args[2].Equals("status", StringComparison.OrdinalIgnoreCase)
                    || !int.TryParse(
                        args[4],
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out int value
                    )
                    || value > 100
                )
                    return ConsoleLine.Error(Usage);

                string target = args[3].ToLowerInvariant();
                bool all = target == "all";
                bool hunger = all || target == "hunger";
                bool sleep = all || target == "sleep";
                bool thirst = all || target == "thirst";
                if (!hunger && !sleep && !thirst)
                    return ConsoleLine.Error(Usage);
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before setting player status.");

                world.SetPlayerStatus(
                    hunger: hunger ? value : (int?)null,
                    sleep: sleep ? value : (int?)null,
                    thirst: thirst ? value : (int?)null
                );
                return $"Set {(all ? "all needs" : target)} to {value}%.";
            }
        }
    }
}
