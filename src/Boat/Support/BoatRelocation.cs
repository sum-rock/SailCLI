// Prepares a shared translation for the selected boat and nearby owned hulls.
using System.Collections.Generic;
using SailCLI.Player;
using SailCLI.Util;
using UnityEngine;

namespace SailCLI.Boat
{
    internal sealed class BoatRelocation
    {
        private readonly List<BoatRefs> boats = new List<BoatRefs>();
        private readonly Vector3 target;
        private readonly Coordinates? destination;
        private bool Boarding => !destination.HasValue;
        private readonly int index;

        public BoatRelocation(BoatRefs primary, int index, Vector3 target, Coordinates? destination)
        {
            boats.Add(primary);
            this.index = index;
            this.target = target;
            this.destination = destination;
        }

        public ConsoleLine Move(bool nearby)
        {
            if (nearby && destination.HasValue)
            {
                var objects = SaveLoadManager.instance
                    ? SaveLoadManager.instance.GetCurrentObjects()
                    : null;
                if (objects == null)
                    return ConsoleLine.Error("Boat list is unavailable.");
                var origin = boats[0].transform.position;
                foreach (var obj in objects)
                {
                    // PurchasableBoat persists ownership in the saveable object's extraSetting.
                    if (
                        !obj
                        || !BoatMove.IncludeNearby(
                            owned: obj.extraSetting,
                            squaredDistance: (obj.transform.position - origin).sqrMagnitude
                        )
                    )
                        continue;
                    var boat = obj.GetComponent<BoatRefs>();
                    if (!boat || boat == boats[0] || !boat.GetComponent<PurchasableBoat>())
                        continue;
                    var offset = boat.transform.position - origin;
                    if (!destination.Value.OffsetBy(east: offset.x, north: offset.z).InWorld)
                        return ConsoleLine.Error(
                            $"Cannot move {boat.name} (ID {obj.sceneIndex}) outside the game area."
                        );
                    boats.Add(boat);
                }
            }
            return Activate(0);
        }

        // Keep every distance-hidden boat active until the whole group commits or rolls back.
        private ConsoleLine Activate(int i)
        {
            if (i == boats.Count)
                return Transfer();
            var visibility = new BoatVisibility(boats[i]);
            if (!visibility.CanActivate)
                return ConsoleLine.Error($"Cannot activate {boats[i].name}.");
            return visibility.WithActiveBoat(() => Activate(i + 1));
        }

        private ConsoleLine Transfer()
        {
            Physics.SyncTransforms();
            var current = GameState.currentBoat
                ? GameState.currentBoat.GetComponentInParent<BoatRefs>()
                : null;
            var offset = target - boats[0].transform.position;
            offset.y = 0;
            var transfers = new List<IBoatTransfer>();
            foreach (var boat in boats)
            {
                var release = new Pose(boat.transform.position + offset, boat.transform.rotation);
                var transfer = new BoatTransfer();
                string error =
                    BoatTransfer.PlacementError(boat, release, boats, Boarding)
                    ?? transfer.Prepare(boat, release, playerAboard: boat == current);
                if (error != null)
                    return ConsoleLine.Error(
                        $"Cannot move {boat.name} ({boat.GetComponent<SaveableObject>().sceneIndex}). {error}"
                    );
                transfers.Add(transfer);
            }
            var result = BoatMove.Commit(transfers, Finish);
            if (!result.IsError && !Boarding && current && boats.Contains(current))
                WorldOrigin.Recenter();
            return result;
        }

        private ConsoleLine Finish()
        {
            if (Boarding)
            {
                var result = BoatBoarding.Board(boats[0], index);
                if (result.IsError)
                    return result;
                return $"Brought boat {index} here and placed you on deck.";
            }
            return boats.Count == 1 ? $"Moved boat {index}." : $"Moved {boats.Count} boats.";
        }
    }
}
