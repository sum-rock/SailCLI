// Validates navigation queries and direct player moves before accessing the world.
using System;
using SailCLI.Util;

namespace SailCLI.Player
{
    internal static partial class PlayerCommand
    {
        private static class Navigation
        {
            public const string Coords = "player moveto coords <latitude> <longitude>";
            public const string Object = "player moveto object <object id>";
            public const string Up = "player moveto up [meters]";
            public const string Target = "<island|boat|port|object> <target>";
            private const string Measure = "player get <distance|heading> " + Target;

            public static ConsoleLine Get(string[] args, IGameWorld world)
            {
                const string usage = "Usage: player get coords or " + Measure + ".";
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before checking navigation.");
                if (
                    args.Length == 3
                    && args[2].Equals("coords", StringComparison.OrdinalIgnoreCase)
                )
                    return world.GetCoordinates();
                if (args.Length < 5)
                    return ConsoleLine.Error(usage);
                bool heading = args[2].Equals("heading", StringComparison.OrdinalIgnoreCase);
                if (!heading && !args[2].Equals("distance", StringComparison.OrdinalIgnoreCase))
                    return ConsoleLine.Error(usage);
                string kind = args[3].ToLowerInvariant();
                if (kind == "port")
                {
                    string name = string.Join(" ", args, 4, args.Length - 4).Trim('"');
                    if (string.IsNullOrWhiteSpace(name))
                        return ConsoleLine.Error(usage);
                    return world.Measure(heading, kind, name);
                }
                if (args.Length != 5 || (kind != "boat" && kind != "island" && kind != "object"))
                    return ConsoleLine.Error(usage);
                if (kind != "boat" && !Movement.TryIndex(args[4], out _))
                    return ConsoleLine.Error(usage);
                return world.Measure(heading, kind, args[4]);
            }

            public static ConsoleLine Move(string[] args, Movement movement)
            {
                var world = movement.World;
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before moving the player or boat.");
                if (args[2].Equals("object", StringComparison.OrdinalIgnoreCase))
                {
                    if (args.Length != 4 || !Movement.TryIndex(args[3], out int index))
                        return ConsoleLine.Error("Usage: " + Object + ".");
                    return world.MovePlayerToObject(index);
                }
                if (args[2].Equals("up", StringComparison.OrdinalIgnoreCase))
                {
                    float meters = 5;
                    if (
                        args.Length > 4
                        || (args.Length == 4 && !Movement.TryNumber(args[3], out meters))
                        || meters <= 0
                        || meters > 10000
                    )
                        return ConsoleLine.Error(
                            "Usage: " + Up + ". Enter a height above 0 and at most 10000 meters."
                        );
                    return world.MovePlayerUp(meters);
                }
                if (args.Length != 5 || !Coordinates.TryParse(args[3], args[4], out var coords))
                    return ConsoleLine.Error("Usage: " + Coords + ". " + Coordinates.Range);
                return movement.AtCoordinates(
                    coords,
                    nearby: false,
                    arrive: () => world.MovePlayerTo(coords)
                );
            }
        }
    }
}
