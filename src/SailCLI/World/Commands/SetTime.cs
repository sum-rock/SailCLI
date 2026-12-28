// Sets the global clock to a whole hour on the current day.
using System;
using System.Globalization;
using SailCLI.Util;

namespace SailCLI.World
{
    internal static partial class WorldCommand
    {
        internal static class SetTime
        {
            public const string Syntax = "world set time <0-23>";

            public static ConsoleLine Execute(string[] args, IGameWorld world)
            {
                if (
                    args.Length != 4
                    || !args[2].Equals("time", StringComparison.OrdinalIgnoreCase)
                    || !int.TryParse(
                        args[3],
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out int hour
                    )
                    || hour > 23
                )
                    return ConsoleLine.Error("Usage: " + Syntax);
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before setting the time.");
                if (!world.TrySetGlobalHour(hour))
                    return ConsoleLine.Error("The world clock is unavailable.");

                return $"Set global time to {hour:00}:00.";
            }
        }
    }
}
