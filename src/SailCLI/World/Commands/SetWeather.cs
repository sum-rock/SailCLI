// Validates the regional weather preset or restores automatic weather.
using System;
using SailCLI.Util;

namespace SailCLI.World
{
    internal enum WeatherMode
    {
        Auto,
        Clear,
        Cloudy,
        Rain,
        Storm,
    }

    internal static partial class WorldCommand
    {
        internal static class SetWeather
        {
            public const string Syntax = "world set weather <clear|cloudy|rain|storm|auto>";

            public static ConsoleLine Execute(string[] args, IGameWorld world)
            {
                if (
                    args.Length != 4
                    || !Enum.TryParse(args[3], ignoreCase: true, out WeatherMode mode)
                    || !args[3]
                        .Equals(
                            Enum.GetName(typeof(WeatherMode), mode),
                            StringComparison.OrdinalIgnoreCase
                        )
                )
                    return ConsoleLine.Error("Usage: " + Syntax);
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before setting the weather.");
                if (!world.TrySetWeather(mode))
                    return ConsoleLine.Error("The requested weather is unavailable.");

                return mode == WeatherMode.Auto
                    ? "Restored automatic weather."
                    : $"Set weather to {args[3].ToLowerInvariant()}. Use world set weather auto to reset.";
            }
        }
    }
}
