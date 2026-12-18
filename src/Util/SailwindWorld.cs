// Resolves live boats and island destinations from Sailwind registries.
using SailCLI.Boat;
using SailCLI.Player;

namespace SailCLI.Util
{
    internal sealed class SailwindWorld : IGameWorld
    {
        public bool IsLoaded => GameState.playing && !GameState.currentlyLoading;
        public float Now => UnityEngine.Time.realtimeSinceStartup;
        public int IslandCount => Refs.islands?.Length ?? 0;

        public string IslandName(int index) =>
            Refs.islands[index] ? Refs.islands[index].name : null;

        public string MoveToBoat(int index)
        {
            if (
                !SaveLoadManager.instance
                || !PlayerPlacement.Available
                || GameState.waitingForShift
                || FloatingOriginManager.ShiftingThisFrame
            )
                return "Cannot move the player right now.";

            var objects = SaveLoadManager.instance.GetCurrentObjects();
            if (objects == null)
                return "Boat list is unavailable.";
            foreach (var obj in objects)
            {
                if (!obj || obj.sceneIndex != index)
                    continue;
                var boat = obj.GetComponent<BoatRefs>();
                if (boat)
                    return BoatBoarding.Board(boat, index);
            }
            return $"Unknown boat ID {index}. See world list boats.";
        }

        public string PrepareShipyardMove(int index, out IShipyardDestination destination)
        {
            destination = null;
            if (!GameState.currentBoat)
                return "Board a boat before moving it to a shipyard.";
            var boat = GameState.currentBoat.GetComponentInParent<BoatRefs>();
            if (!boat || !PlayerPlacement.Available)
                return "Cannot move the boat right now.";
            var horizon = Refs.islands[index].GetComponent<IslandHorizon>();
            if (!horizon)
                return $"Cannot load island {index}.";
            destination = new ShipyardDestination(horizon, boat);
            return null;
        }

        public bool TryGetIsland(int index, out ITradeOffice office)
        {
            office = null;
            var island = Refs.islands[index];
            var horizon = island.GetComponent<IslandHorizon>();
            if (!horizon || Port.ports == null)
                return false;
            foreach (var port in Port.ports)
            {
                if (
                    port
                    && (
                        port.transform.IsChildOf(island)
                        || (horizon.economy && port.island == horizon.economy)
                    )
                    && port.GetComponent<IslandMissionOffice>()
                )
                {
                    office = new TradeOffice(horizon: horizon, port: port);
                    break;
                }
            }
            return true;
        }
    }
}
