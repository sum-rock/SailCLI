// Converts console units to Sailwind hours per second, simulation speed and knots.
using System;
using SailCLI.Util;

namespace SailCLI.World
{
    internal static partial class WorldCommand
    {
        private static class Rates
        {
            private static string TimeText(float hours) =>
                TimeSpan
                    .FromMinutes(((int)Math.Round(hours * 60) % 1440 + 1440) % 1440)
                    .ToString(@"hh\:mm");

            public static ConsoleLine Get(string[] args, IGameWorld world, string subject)
            {
                if (args.Length == 3 && subject == "region")
                    return world.CurrentRegion ?? ConsoleLine.Error("Region is unavailable.");
                if (args.Length != 3 || subject != "time")
                    return ConsoleLine.Error("Usage: world get <time|region|price|prices>.");
                var clock = world.Clock;
                if (!clock.HasValue)
                    return ConsoleLine.Error("Clock is unavailable.");
                return $"Local {TimeText(clock.Value.Local)}   Global {TimeText(clock.Value.Global)}";
            }

            public static ConsoleLine Day(string[] args, IGameWorld world)
            {
                const string usage =
                    "Usage: world set timescale <raw|ratio|percent> <positive value> or auto.";
                var baseline = world.DefaultDayRate;
                if (!baseline.HasValue)
                    return ConsoleLine.Error("Clock is unavailable.");
                float? rate = null;
                if (args.Length != 4 || !args[3].Equals("auto", StringComparison.OrdinalIgnoreCase))
                {
                    if (args.Length != 5 || !Movement.TryNumber(args[4], out float value))
                        return ConsoleLine.Error(usage);
                    switch (args[3].ToLowerInvariant())
                    {
                        case "raw":
                            rate = value;
                            break;
                        case "ratio":
                            rate = value / 3600f;
                            break;
                        case "percent":
                            rate = baseline.Value * (value / 100f);
                            break;
                        default:
                            return ConsoleLine.Error(usage);
                    }
                    if (rate <= 0 || float.IsInfinity(rate.Value))
                        return ConsoleLine.Error(usage);
                }
                if (!world.SetDayRate(rate))
                    return ConsoleLine.Error("Clock is unavailable.");
                return $"Day rate: {rate ?? baseline.Value:G6} game hours per second.";
            }

            public static ConsoleLine Game(string[] args, IGameWorld world)
            {
                if (
                    args.Length != 4
                    || !Movement.TryNumber(args[3], out float speed)
                    || speed <= 0
                    || speed > 100
                )
                    return ConsoleLine.Error(
                        "Use world set gamespeed with a multiplier above 0 and at most 100."
                    );
                if (!world.SetGameSpeed(speed))
                    return ConsoleLine.Error("Cannot change speed while paused or sleeping.");
                return $"Game speed: {speed}x.";
            }

            public static ConsoleLine WindSpeed(string[] args, IGameWorld world)
            {
                const string usage = "Usage: world set wind speed <knots|calm|breeze|gale|storm>.";
                if (args.Length != 5)
                    return ConsoleLine.Error(usage);
                float knots;
                switch (args[4].ToLowerInvariant())
                {
                    case "calm":
                        knots = 0;
                        break;
                    case "breeze":
                        knots = 10;
                        break;
                    case "gale":
                        knots = 35;
                        break;
                    case "storm":
                        knots = 50;
                        break;
                    default:
                        if (!Movement.TryNumber(args[4], out knots) || knots < 0)
                            return ConsoleLine.Error(usage);
                        break;
                }
                if (!world.SetWindSpeed(knots))
                    return ConsoleLine.Error("Wind is unavailable.");
                return $"Wind speed: {knots} knots for 90 seconds.";
            }
        }
    }
}
