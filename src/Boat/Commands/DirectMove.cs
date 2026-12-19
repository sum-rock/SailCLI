// Parses boat movement to the player or a pair of globe coordinates.
using System;
using SailCLI.Util;

namespace SailCLI.Boat
{
    internal static partial class BoatCommand
    {
        private static class DirectMove
        {
            public const string Player = "boat moveto player [boat]";
            public const string Coords =
                "boat moveto coords [boat] <latitude> <longitude> [nearby]";

            public static ConsoleLine Execute(string[] args, Movement movement)
            {
                var world = movement.World;
                bool toPlayer = args[2].Equals("player", StringComparison.OrdinalIgnoreCase);
                bool nearby =
                    !toPlayer
                    && args[args.Length - 1].Equals("nearby", StringComparison.OrdinalIgnoreCase);
                int end = args.Length - (nearby ? 1 : 0);
                int selectors = end - (toPlayer ? 3 : 5);
                string usage = "Usage: " + (toPlayer ? Player : Coords) + ".";
                if (selectors < 0 || selectors > 1)
                    return ConsoleLine.Error(usage);
                int? boat = null;
                if (selectors == 1)
                {
                    if (!Movement.TryBoatId(world, args[3], out int id))
                        return ConsoleLine.Error(
                            usage + " Use a unique boat name or ID. See world list boats."
                        );
                    boat = id;
                }
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before moving the player or boat.");
                if (toPlayer)
                    return world.MoveBoat(boat, destination: null, nearby: false);
                if (!Coordinates.TryParse(args[end - 2], args[end - 1], out var coords))
                    return ConsoleLine.Error(usage + " " + Coordinates.Range);
                return movement.AtCoordinates(
                    coords,
                    nearby,
                    () => world.MoveBoat(boat, coords, nearby)
                );
            }
        }
    }
}
