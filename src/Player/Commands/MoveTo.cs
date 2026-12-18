// Handles player moveto and completes placement when the destination is ready.
using System;
using SailCLI.Util;

namespace SailCLI.Player
{
    internal static partial class PlayerCommand
    {
        private sealed class MoveTo : IslandMove
        {
            public const string Usage =
                "Usage: player moveto island <index> or player moveto boat <id>.";
            private readonly ITradeOffice office;
            protected override string Location => "trade office";
            protected override string Unavailable => "Cannot move the player right now.";

            private MoveTo(string name, ITradeOffice office, float now)
                : base(name, office, now)
            {
                this.office = office;
            }

            public static ConsoleLine Execute(string[] args, Movement movement)
            {
                bool boarding =
                    args.Length == 4 && args[2].Equals("boat", StringComparison.OrdinalIgnoreCase);
                if (
                    args.Length != 4
                    || (!boarding && !args[2].Equals("island", StringComparison.OrdinalIgnoreCase))
                    || !Movement.TryIndex(args[3], out int index)
                )
                    return ConsoleLine.Error(Usage);
                var world = movement.World;
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before moving the player or boat.");
                if (boarding)
                    return world.MoveToBoat(index);
                string name = index < world.IslandCount ? world.IslandName(index) : null;
                if (name == null)
                    return ConsoleLine.Error(
                        $"Unknown island index {index}. See world list islands."
                    );
                if (!world.TryGetIsland(index, out var office))
                    return ConsoleLine.Error($"Cannot load island \"{name}\".");
                if (office == null)
                    return ConsoleLine.Error($"Island \"{name}\" has no trade office.");
                return movement.Start(new MoveTo(name, office, world.Now));
            }

            protected override ConsoleLine Arrive()
            {
                foreach (float distance in new[] { 2f, 2.5f, 1.5f, 3f })
                {
                    switch (office.TryPlace(distance))
                    {
                        case Placement.Moved:
                            return $"Moved to the trade office on {name}.";
                        case Placement.CannotDisembark:
                            return ConsoleLine.Error(
                                "Could not disembark. Leave the boat and try again."
                            );
                    }
                }
                return ConsoleLine.Error(
                    $"No clear standing space in front of the trade office on {name}."
                );
            }
        }
    }
}
