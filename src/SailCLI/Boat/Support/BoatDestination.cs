// Finds the requested port’s dock or its island’s shipyard and rechecks the original boat before moving.
using SailCLI.Util;
using UnityEngine;

namespace SailCLI.Boat
{
    internal sealed class BoatDestination : IslandDestination, IBoatDestination
    {
        private readonly Port port;
        private readonly BoatRefs boat;
        private readonly BoatVisibility visibility;
        private BoatTransfer transfer;

        public BoatDestination(IslandHorizon horizon, Port port, BoatRefs boat)
            : base(horizon)
        {
            this.port = port;
            this.boat = boat;
            visibility = new BoatVisibility(boat);
            PlayerAboard = IsCurrentBoat;
        }

        public string Label => boat.name;
        public bool PlayerAboard { get; }

        private bool IsCurrentBoat =>
            GameState.currentBoat && GameState.currentBoat.GetComponentInParent<BoatRefs>() == boat;

        // Keep the original target and cancel if the player boards or leaves it during loading.
        public override bool CanMove => UnavailableReason == null;

        public string UnavailableReason
        {
            get
            {
                if (!horizon || !port)
                    return "The destination port is no longer loaded.";
                if (!boat)
                    return "The selected boat is no longer loaded.";
                if (IsCurrentBoat != PlayerAboard)
                    return "You boarded or left the selected boat during loading.";
                if (!base.CanMove)
                    return "The player is no longer ready to move.";
                if (!visibility.CanActivate)
                    return "The boat is inactive for a reason other than distance.";
                return null;
            }
        }

        public ConsoleLine WithActiveBoat(System.Func<ConsoleLine> action) =>
            visibility.WithActiveBoat(action);

        public string Prepare(BoatTarget target)
        {
            Physics.SyncTransforms();
            transfer = new BoatTransfer();
            return target == BoatTarget.Dock ? PrepareDock() : PrepareShipyard();
        }

        private string PrepareDock()
        {
            string failure = null;
            foreach (var dock in Resources.FindObjectsOfTypeAll<RecoveryPort>())
            {
                if (
                    !dock
                    || !dock.gameObject.scene.isLoaded
                    || !dock.gameObject.activeInHierarchy
                    || dock.parentPort != port
                )
                    continue;

                var marker = dock.boatPos;
                if (!marker)
                {
                    if (failure == null)
                        failure = $"Missing dock position at {port.GetPortName()}.";
                    continue;
                }

                var release = new Pose(marker.position, marker.rotation);
                string primary =
                    Occupied(dock.mooringFront) || Occupied(dock.mooringBack)
                        ? "moorings occupied"
                        : BoatTransfer.PlacementError(boat, release);
                if (primary == null)
                    return transfer.Prepare(boat, release, playerAboard: PlayerAboard);

                // Use the fallback side from RecoveryPort.GetBoatPos even when our
                // full hull check catches an obstruction outside its center probe.
                release.position += marker.right * (dock.goLeft ? -12f : 12f);
                string alternate = BoatTransfer.PlacementError(boat, release);
                if (alternate == null)
                    return transfer.Prepare(boat, release, playerAboard: PlayerAboard);

                failure =
                    $"No clear dock at {port.GetPortName()}. Main spot {primary}. Alternate spot {alternate}.";
            }

            return failure ?? $"Port \"{port.GetPortName()}\" has no dock.";
        }

        private static bool Occupied(Transform post)
        {
            var mooring = post ? post.GetComponent<GPButtonDockMooring>() : null;
            return mooring && mooring.spring && mooring.spring.connectedBody;
        }

        private string PrepareShipyard()
        {
            Shipyard yard = null;
            foreach (var candidate in Resources.FindObjectsOfTypeAll<Shipyard>())
            {
                if (
                    !candidate
                    || !candidate.gameObject.scene.isLoaded
                    || !candidate.gameObject.activeInHierarchy
                )
                    continue;
                if (ShipyardIndex.IslandOf(candidate) != horizon.islandIndex)
                    continue;
                if (yard)
                    return $"Multiple shipyards found on {horizon.name}.";
                yard = candidate;
            }

            if (!yard)
                return $"Island \"{horizon.name}\" has no shipyard.";
            if (
                !yard.shipReleasePosition
                || yard.GetCurrentBoat()
                || yard.GetBoatsInTriggerCount() > 0
            )
                return "The shipyard is occupied or unavailable.";

            var marker = yard.shipReleasePosition;
            var release = new Pose(marker.position, marker.rotation);
            if (BoatTransfer.PlacementError(boat, release) != null)
                return "The shipyard release point is obstructed.";
            return transfer.Prepare(boat, release, playerAboard: PlayerAboard);
        }

        public void Apply() => transfer.Apply();

        public bool ResetSafeState() => transfer.ResetSafeState();

        public void Recenter()
        {
            horizon.currentDistance = Distance;
            WorldOrigin.Recenter();
        }

        public void Restore() => transfer.Restore();
    }
}
