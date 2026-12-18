// Finds the island's ship release point and rechecks the original boat before moving.
using SailCLI.Util;
using UnityEngine;

namespace SailCLI.Boat
{
    internal sealed class ShipyardDestination : IslandDestination, IShipyardDestination
    {
        private readonly BoatRefs boat;
        private BoatTransfer transfer;

        public ShipyardDestination(IslandHorizon horizon, BoatRefs boat)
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

        public string Prepare()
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

            Physics.SyncTransforms();
            transfer = new BoatTransfer();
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
