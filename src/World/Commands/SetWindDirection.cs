// Converts a compass bearing for incoming apparent wind to a world wind vector.
using System;
using System.Globalization;
using SailCLI.Util;

namespace SailCLI.World
{
    internal static partial class WorldCommand
    {
        internal static class SetWindDirection
        {
            public const string Syntax = "world set wind direction <0-359>";

            public static ConsoleLine Execute(string[] args, IGameWorld world)
            {
                if (
                    args.Length != 5
                    || !args[3].Equals("direction", StringComparison.OrdinalIgnoreCase)
                    || !int.TryParse(
                        args[4],
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out int bearing
                    )
                    || bearing > 359
                )
                    return ConsoleLine.Error("Usage: " + Syntax);
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before setting the wind.");
                return world.SetWindDirection(bearing);
            }

            public static (float East, float North)? WorldWind(
                int bearing,
                float windEast,
                float windNorth,
                float boatEast,
                float boatNorth
            )
            {
                double east = windEast - boatEast;
                double north = windNorth - boatNorth;
                double speed = Math.Sqrt(east * east + north * north);
                if (!(speed > 0) || double.IsInfinity(speed))
                    return null;
                double radians = bearing * Math.PI / 180;
                // Compass bearings describe the source. The air travels the opposite way.
                return (
                    boatEast - (float)(speed * Math.Sin(radians)),
                    boatNorth - (float)(speed * Math.Cos(radians))
                );
            }
        }
    }
}
