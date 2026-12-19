// Provides access to the world clock, player data, boats and island destinations.
using System.Collections.Generic;
using System.Linq;
using SailCLI.Boat;
using SailCLI.Player;
using SailCLI.World;

namespace SailCLI.Util
{
    internal sealed partial class SailwindWorld : IGameWorld
    {
        public bool IsLoaded => GameState.playing && !GameState.currentlyLoading;
        public int[] PlayerBalances => PlayerGold.currency;

        public bool TrySetWeather(WeatherMode mode) => WeatherOverride.TrySet(mode);

        public ConsoleLine SetWindDirection(int bearing)
        {
            if (
                !Wind.instance
                || !Wind.instance.isActiveAndEnabled
                || !Weather.instance
                || !Weather.instance.currentRegion
                || !FloatingOriginManager.instance
                || !Refs.observerMirror
            )
                return ConsoleLine.Error("Wind is unavailable.");

            var velocity = UnityEngine.Vector3.zero;
            if (GameState.currentBoat)
            {
                var hull = GameState.currentBoat.GetComponentInParent<UnityEngine.Rigidbody>();
                if (!hull)
                    return ConsoleLine.Error("Cannot determine the current boat's velocity.");
                velocity = hull.velocity;
            }

            var wind = Wind.currentWind;
            var target = WorldCommand.SetWindDirection.WorldWind(
                bearing: bearing,
                windEast: wind.x,
                windNorth: wind.z,
                boatEast: velocity.x,
                boatNorth: velocity.z
            );
            if (!target.HasValue)
                return ConsoleLine.Error("There is no apparent wind to redirect.");

            Wind.instance.ForceNewWind(
                new UnityEngine.Vector3(target.Value.East, wind.y, target.Value.North)
            );
            return $"Set apparent wind from {bearing}°.";
        }

        public bool TrySetGlobalHour(int hour)
        {
            if (!Sun.sun)
                return false;
            Sun.sun.globalTime = hour;
            return true;
        }

        public NeedsSnapshot? GetNeeds()
        {
            if (!PlayerNeeds.instance)
                return null;
            return new NeedsSnapshot(
                sleep: PlayerNeeds.sleep,
                hunger: PlayerNeeds.food,
                thirst: PlayerNeeds.water,
                sleepReserve: PlayerNeeds.sleepDebt,
                foodReserve: PlayerNeeds.foodDebt,
                protein: PlayerNeeds.protein,
                vitamins: PlayerNeeds.vitamins
            );
        }

        public bool TrySetNeedsDecay(bool enabled) => PlayerOverrides.TrySetNeedsDecay(enabled);

        public bool TrySetWalkSpeed(float speed) => PlayerOverrides.TrySetWalkSpeed(speed);

        public int RequiredReputation(int level) => PlayerReputation.GetRequiredRep(level);

        public int? GetReputation(int region)
        {
            var values = PlayerReputation.GetSaveData();
            return values != null && region < values.Length ? values[region] : (int?)null;
        }

        public void AddReputation(int region, int amount) =>
            PlayerReputation.ChangeReputation(amount, (PortRegion)region);

        public float Now => UnityEngine.Time.realtimeSinceStartup;
        public int IslandCount => Refs.islands?.Length ?? 0;

        public string IslandName(int index) =>
            Refs.islands[index] ? Refs.islands[index].name : null;

        public void SetNeeds(int? hunger, int? sleep, int? thirst)
        {
            if (hunger.HasValue)
                PlayerNeeds.food = hunger.Value;
            if (sleep.HasValue)
                PlayerNeeds.sleep = sleep.Value;
            if (thirst.HasValue)
                PlayerNeeds.water = thirst.Value;
        }

        public ConsoleLine MoveToBoat(int index)
        {
            if (!CanMoveNow)
                return ConsoleLine.Error("Cannot move the player right now.");

            string error = FindBoat(index, out var boat);
            return error == null ? BoatBoarding.Board(boat, index) : ConsoleLine.Error(error);
        }

        private static IEnumerable<(int Id, string Name)> Boats()
        {
            var objects = SaveLoadManager.instance
                ? SaveLoadManager.instance.GetCurrentObjects()
                : null;
            if (objects == null)
                yield break;
            foreach (var obj in objects)
                if (obj && obj.GetComponent<BoatRefs>())
                    yield return (obj.sceneIndex, obj.name);
        }

        private static SaveableObject SceneObject(int index)
        {
            var objects = SaveLoadManager.instance
                ? SaveLoadManager.instance.GetCurrentObjects()
                : null;
            return objects != null && index >= 0 && index < objects.Length ? objects[index] : null;
        }

        private static string FindBoat(int index, out BoatRefs boat)
        {
            var obj = SceneObject(index);
            boat = obj ? obj.GetComponent<BoatRefs>() : null;
            return boat ? null : $"Unknown boat ID {index}. See world list boats.";
        }

        private static string SelectBoat(int? id, out BoatRefs boat)
        {
            if (id.HasValue)
                return FindBoat(id.Value, out boat);
            var selected = GameState.currentBoat ? GameState.currentBoat : GameState.lastBoat;
            boat = selected ? selected.GetComponentInParent<BoatRefs>() : null;
            return boat ? null : "No current or last boat. Specify a boat ID.";
        }

        public string FindCondition(int? boatId, out IBoatCondition condition)
        {
            string error = SelectBoat(boatId, out var boat);
            condition = boat ? new BoatCondition(boat) : null;
            return error;
        }

        public void SetDrive(float speed) => BoatDrive.Set(speed);

        public bool TrySetDamageEnabled(bool enabled) => DamageOverride.TrySet(enabled);

        public ConsoleLine SetSails(bool unfurl)
        {
            var boat = GameState.currentBoat
                ? GameState.currentBoat.GetComponentInParent<BoatRefs>()
                : null;
            if (!boat)
                return ConsoleLine.Error("Board a boat before adjusting its sails.");

            var sails = new BoatCommand.Sails(unfurl);
            foreach (var reef in boat.GetComponentsInChildren<RopeControllerSailReef>())
            {
                var sail = reef.sail;
                if (sail && sail.IsInstalled() && sail.GetComponentInParent<BoatRefs>() == boat)
                    sails.Apply(ref reef.currentLength, reef.reverseReefing);
            }
            return sails.Result();
        }

        public string PrepareBoatMove(int portId, int? boatId, out IBoatDestination destination)
        {
            destination = null;
            BoatRefs boat;
            if (boatId.HasValue)
            {
                string error = FindBoat(boatId.Value, out boat);
                if (error != null)
                    return error;
            }
            else
            {
                if (!GameState.currentBoat)
                    return "Board a boat before moving it.";
                boat = GameState.currentBoat.GetComponentInParent<BoatRefs>();
            }
            if (!boat || !PlayerPlacement.Available)
                return "Cannot move the boat right now.";
            var port = PortAt(portId);
            var horizon = PortHorizon(port);
            if (!horizon)
                return $"Cannot load port {portId}.";
            destination = new BoatDestination(horizon, port, boat);
            return null;
        }

        private static Port PortAt(int id) =>
            Port.ports != null && id >= 0 && id < Port.ports.Length ? Port.ports[id] : null;

        public string PortName(int portId)
        {
            var port = PortAt(portId);
            return port ? port.GetPortName() ?? port.name : null;
        }

        private static IslandHorizon PortHorizon(Port port)
        {
            if (!port)
                return null;
            var parent = port.GetComponentInParent<IslandHorizon>();
            if (parent || !port.island || Refs.islands == null)
                return parent;
            foreach (var island in Refs.islands)
            {
                var horizon = island ? island.GetComponent<IslandHorizon>() : null;
                if (horizon && horizon.economy == port.island)
                    return horizon;
            }
            return null;
        }

        public bool TryGetPortOffice(int portId, out ITradeOffice office)
        {
            office = null;
            var port = PortAt(portId);
            var horizon = PortHorizon(port);
            if (!horizon)
                return false;
            if (port.GetComponent<IslandMissionOffice>())
                office = new TradeOffice(horizon, port);
            return true;
        }

        private static IEnumerable<Port> IslandPorts(IslandHorizon horizon)
        {
            if (!horizon || Port.ports == null)
                yield break;
            foreach (var port in Port.ports)
                if (
                    port
                    && (
                        port.transform.IsChildOf(horizon.transform)
                        || (horizon.economy && port.island == horizon.economy)
                    )
                )
                    yield return port;
        }

        public IEnumerable<int> IslandPortIds(int index) =>
            IslandPorts(Refs.islands[index].GetComponent<IslandHorizon>())
                .Select(port => port.portIndex);
    }
}
