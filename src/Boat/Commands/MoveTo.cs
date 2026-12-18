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
                "Usage: boat moveto shipyard <island index>. See world list islands.";
            private readonly IShipyardDestination yard;
            protected override string Location => "shipyard";
            protected override string Unavailable =>
                "Cannot move the boat now. Stay aboard the same boat.";

            private MoveTo(string name, IShipyardDestination yard, float now)
                : base(name, yard, now)
            {
                this.yard = yard;
            }

            public static string Execute(string[] args, Movement movement)
            {
                if (
                    args.Length != 4
                    || !args[2].Equals("shipyard", StringComparison.OrdinalIgnoreCase)
                    || !Movement.TryIndex(args[3], out int index)
                )
                    return Usage;
                var world = movement.World;
                if (!world.IsLoaded)
                    return "Load a world before moving the player or boat.";

                string name = index < world.IslandCount ? world.IslandName(index) : null;
                if (name == null)
                    return $"Unknown island index {index}. See world list islands.";
                string error = world.PrepareShipyardMove(index, out var yard);
                if (error != null)
                    return error;
                return movement.Start(new MoveTo(name, yard, world.Now));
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
                    yard.Recenter();
                    return $"Moved the boat to the shipyard on {name}.";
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
