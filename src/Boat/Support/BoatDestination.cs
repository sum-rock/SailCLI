// Finds a dock or shipyard on the requested island and rechecks the original boat before moving.
using SailCLI.Util;
using UnityEngine;

namespace SailCLI.Boat
{
    internal sealed class BoatDestination : IslandDestination, IBoatDestination
    {
        private readonly BoatRefs boat;
        private BoatTransfer transfer;

        public BoatDestination(IslandHorizon horizon, BoatRefs boat)
            : base(horizon)
        {
            this.boat = boat;
            PlayerAboard = IsCurrentBoat;
        }

        public bool PlayerAboard { get; }

        private bool IsCurrentBoat =>
            GameState.currentBoat && GameState.currentBoat.GetComponentInParent<BoatRefs>() == boat;

        // Keep the original target and cancel if the player boards or leaves it during loading.
        public override bool CanMove =>
            base.CanMove
            && boat
            && boat.gameObject.activeInHierarchy
            && IsCurrentBoat == PlayerAboard;

        public string Prepare(BoatTarget target)
        {
            Physics.SyncTransforms();
            transfer = new BoatTransfer();
            return target == BoatTarget.Dock ? PrepareDock() : PrepareShipyard();
        }

        private string PrepareDock()
        {
            bool found = false;
            foreach (var dock in Resources.FindObjectsOfTypeAll<RecoveryPort>())
            {
                if (
                    !dock
                    || !dock.gameObject.scene.isLoaded
                    || !dock.gameObject.activeInHierarchy
                    || !SailwindWorld.IsIslandPort(dock.parentPort, horizon)
                )
                    continue;

                found = true;
                if (
                    !dock.boatPos
                    || Occupied(dock.mooringFront)
                    || Occupied(dock.mooringBack)
                    || !BoatTransfer.CanPlace(boat, dock.boatPos)
                )
                    continue;

                return transfer.Prepare(boat, dock.boatPos, playerAboard: PlayerAboard);
            }

            return found
                ? $"No clear dock on {horizon.name}."
                : $"Island \"{horizon.name}\" has no dock.";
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

            if (!BoatTransfer.CanPlace(boat, yard.shipReleasePosition))
                return "The shipyard release point is obstructed.";
            return transfer.Prepare(boat, yard.shipReleasePosition, playerAboard: PlayerAboard);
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
