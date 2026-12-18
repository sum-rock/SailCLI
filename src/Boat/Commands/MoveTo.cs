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
                "Usage: boat moveto shipyard [boat id] <island id>. See world list boats and world list islands.";
            private readonly IShipyardDestination yard;
            private readonly int? boatId;
            protected override string Location => "shipyard";
            protected override string Unavailable =>
                boatId.HasValue
                    ? $"Cannot move boat {boatId} right now."
                    : "Cannot move the boat now. Stay aboard the same boat.";

            private MoveTo(string name, int? boatId, IShipyardDestination yard, float now)
                : base(name, yard, now)
            {
                this.yard = yard;
                this.boatId = boatId;
            }

            public static string Execute(string[] args, Movement movement)
            {
                if (
                    (args.Length != 4 && args.Length != 5)
                    || !args[2].Equals("shipyard", StringComparison.OrdinalIgnoreCase)
                    || !Movement.TryIndex(args[args.Length - 1], out int index)
                )
                    return Usage;
                int? boatId = null;
                if (args.Length == 5)
                {
                    if (!Movement.TryIndex(args[3], out int id))
                        return Usage;
                    boatId = id;
                }

                var world = movement.World;
                if (!world.IsLoaded)
                    return "Load a world before moving the player or boat.";

                string name = index < world.IslandCount ? world.IslandName(index) : null;
                if (name == null)
                    return $"Unknown island index {index}. See world list islands.";
                string error = world.PrepareShipyardMove(index, boatId, out var yard);
                if (error != null)
                    return error;
                return movement.Start(new MoveTo(name, boatId, yard, world.Now));
            }

            protected override string Arrive()
            {
                string error = yard.Prepare();
                if (error != null)
                    return error;

                bool accepted = false;
                try
                {
                    yard.Apply();
                    accepted = yard.ResetSafeState();
                    if (!accepted)
                        return "Boat physics rejected the move. Restored the original position.";
                    if (yard.PlayerAboard)
                        yard.Recenter();
                    string subject = boatId.HasValue ? $"boat {boatId}" : "the boat";
                    return $"Moved {subject} to the shipyard on {name}.";
                }
                finally
                {
                    if (!accepted)
                    {
                        yard.Restore();
                        if (!yard.ResetSafeState())
                            throw new InvalidOperationException(
                                "Could not restore the boat's safe physics state."
                            );
                    }
                }
            }
        }
    }
}
