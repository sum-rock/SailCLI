// Handles boat moveto and completes placement when the destination is ready.
using System;
using SailCLI.Util;

namespace SailCLI.Boat
{
    internal static partial class BoatCommand
    {
        private sealed class MoveTo : IslandMove
        {
            public const string Usage =
                "Usage: boat moveto island <island id> or boat moveto shipyard [boat id] <island id>.";
            private readonly IBoatDestination destination;
            private readonly BoatTarget target;
            private readonly int? boatId;
            protected override string Location => target == BoatTarget.Dock ? "dock" : "shipyard";
            protected override string Unavailable =>
                boatId.HasValue
                    ? $"Cannot move boat {boatId} right now."
                    : "Cannot move the boat now. Stay aboard the same boat.";

            private MoveTo(
                string name,
                BoatTarget target,
                int? boatId,
                IBoatDestination destination,
                float now
            )
                : base(name, destination, now)
            {
                this.destination = destination;
                this.boatId = boatId;
                this.target = target;
            }

            public static ConsoleLine Execute(string[] args, Movement movement)
            {
                if (
                    (args.Length != 4 && args.Length != 5)
                    || !Movement.TryIndex(args[args.Length - 1], out int index)
                )
                    return ConsoleLine.Error(Usage);
                BoatTarget target;
                if (
                    args[2].Equals("island", StringComparison.OrdinalIgnoreCase)
                    && args.Length == 4
                )
                    target = BoatTarget.Dock;
                else if (args[2].Equals("shipyard", StringComparison.OrdinalIgnoreCase))
                    target = BoatTarget.Shipyard;
                else
                    return ConsoleLine.Error(Usage);

                int? boatId = null;
                if (args.Length == 5)
                {
                    if (!Movement.TryIndex(args[3], out int id))
                        return ConsoleLine.Error(Usage);
                    boatId = id;
                }

                var world = movement.World;
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before moving the player or boat.");

                string name = index < world.IslandCount ? world.IslandName(index) : null;
                if (name == null)
                    return ConsoleLine.Error(
                        $"Unknown island index {index}. See world list islands."
                    );
                string error = world.PrepareBoatMove(index, boatId, out var destination);
                if (error != null)
                    return ConsoleLine.Error(error);
                return movement.Start(new MoveTo(name, target, boatId, destination, world.Now));
            }

            protected override ConsoleLine Arrive()
            {
                string error = destination.Prepare(target);
                if (error != null)
                    return ConsoleLine.Error(error);

                bool accepted = false;
                try
                {
                    destination.Apply();
                    accepted = destination.ResetSafeState();
                    if (!accepted)
                        return ConsoleLine.Error(
                            "Boat physics rejected the move. Restored the original position."
                        );
                    if (destination.PlayerAboard)
                        destination.Recenter();
                    string subject = boatId.HasValue ? $"boat {boatId}" : "the boat";
                    return $"Moved {subject} to the {Location} on {name}.";
                }
                finally
                {
                    if (!accepted)
                    {
                        destination.Restore();
                        if (!destination.ResetSafeState())
                            throw new InvalidOperationException(
                                "Could not restore the boat's safe physics state."
                            );
                    }
                }
            }
        }
    }
}
