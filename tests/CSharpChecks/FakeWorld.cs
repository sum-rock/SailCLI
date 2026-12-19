// Supplies a sparse island registry, a controllable clock and one simulated trade office.
using System;
using System.Collections.Generic;
using SailCLI.Boat;
using SailCLI.Player;
using SailCLI.Util;
using SailCLI.World;

namespace SailCLI.Tests
{
    internal sealed class FakeWorld : IGameWorld, ITradeOffice
    {
        public readonly string[] Names = { null, "West Bay", null, "Reef" };
        public readonly List<float> Attempts = new List<float>();
        public bool IsLoaded { get; set; } = true;
        public bool ClockAvailable { get; set; } = true;
        public (float Local, float Global)? Clock => ClockAvailable ? (1.5f, 23.75f) : null;
        public float? DefaultDayRate => 0.01f;
        public float? DayRate,
            GameSpeed,
            WindSpeed;

        public bool SetDayRate(float? rate)
        {
            DayRate = rate;
            return true;
        }

        public bool SetGameSpeed(float speed)
        {
            GameSpeed = speed;
            return true;
        }

        public bool SetWindSpeed(float knots)
        {
            WindSpeed = knots;
            return true;
        }

        public string CurrentRegion => "Aestrin";
        public IReadOnlyDictionary<int, bool> Shipyards => new Dictionary<int, bool>();

        public IEnumerable<(int Id, string Name, string Internal)> Catalog(string kind)
        {
            if (kind == "items")
            {
                yield return (40, "Red Wine", "Bottle_Red");
                yield return (3, "White Wine", "Bottle_White");
            }
            else if (kind == "goods")
            {
                yield return (31, "Red Wine", null);
                yield return (2, "White Wine", null);
            }
            else if (kind == "ports")
                yield return (8, "West Bay", null);
        }

        public IEnumerable<(int Id, string Name, int? Buy, int Sell)> Prices(bool byPort, int id)
        {
            if (byPort && id == 8)
                yield return (31, "Red Wine", 103, 98);
            if (!byPort && id == 31)
                yield return (8, "West Bay", null, 98);
        }

        public bool Restocked;

        public ConsoleLine RestockShops()
        {
            Restocked = true;
            return "Done";
        }

        public (string Kind, int? Boat)? Exported;

        public ConsoleLine Export(string kind, int? boatId)
        {
            Exported = (kind, boatId);
            return "Done";
        }

        public bool WeatherAvailable { get; set; } = true;
        public WeatherMode Weather { get; private set; }
        public int? WindBearing { get; private set; }

        public ConsoleLine SetWindDirection(int bearing)
        {
            WindBearing = bearing;
            return $"Set apparent wind from {bearing}°.";
        }

        public bool TrySetWeather(WeatherMode mode)
        {
            if (!WeatherAvailable)
                return false;
            Weather = mode;
            return true;
        }

        public int? GlobalHour { get; private set; }

        public bool TrySetGlobalHour(int hour)
        {
            if (!ClockAvailable)
                return false;
            GlobalHour = hour;
            return true;
        }

        public int[] PlayerBalances { get; set; } = new[] { 10, 20, 30, 40 };
        public int[] Reputation { get; set; } = new[] { 10, 20, 30 };

        public int RequiredReputation(int level) => level * 300;

        public bool PlayerAvailable { get; set; } = true;
        public bool NeedsDecay { get; private set; } = true;
        public float WalkSpeed { get; private set; } = 1;
        public bool? Smoked { get; private set; }
        public int? Spawned { get; private set; }
        public bool HoldingItem { get; set; } = true;

        public NeedsSnapshot? GetNeeds() =>
            PlayerAvailable
                ? new NeedsSnapshot(
                    Needs.Sleep,
                    Needs.Hunger,
                    Needs.Thirst,
                    sleepReserve: 100,
                    foodReserve: 75,
                    protein: 85,
                    vitamins: 65
                )
                : null;

        public bool TrySetNeedsDecay(bool enabled)
        {
            if (!PlayerAvailable)
                return false;
            NeedsDecay = enabled;
            return true;
        }

        public bool TrySetWalkSpeed(float speed)
        {
            if (!PlayerAvailable)
                return false;
            WalkSpeed = speed;
            return true;
        }

        public ConsoleLine GetHeldWeight() =>
            HoldingItem
                ? PlayerCommand.HeldItem.DescribeWeight(loaded: 7.5f, empty: 2)
                : ConsoleLine.Error("Nothing held.");

        public ConsoleLine PrepareFood(bool smoke)
        {
            if (!HoldingItem)
                return ConsoleLine.Error("Nothing held.");
            Smoked = smoke;
            return "Prepared food.";
        }

        public ConsoleLine SpawnItem(int index)
        {
            if (index != 79)
                return ConsoleLine.Error("Unknown item.");
            Spawned = index;
            return "Spawned item.";
        }

        public int? GetReputation(int region) => Reputation?[region];

        public void AddReputation(int region, int amount) => Reputation[region] += amount;

        public float Now { get; set; } = 50f;
        public IIslandDestination[] Scenery { get; set; } = Array.Empty<IIslandDestination>();

        public IIslandDestination[] SceneryAt(Coordinates coords, bool nearby) => Scenery;

        public int IslandCount => Names.Length;

        public string IslandName(int index) => Names[index];

        public (int Hunger, int Sleep, int Thirst) Needs { get; private set; } = (10, 20, 30);

        public void SetNeeds(int? hunger, int? sleep, int? thirst)
        {
            Needs = (hunger ?? Needs.Hunger, sleep ?? Needs.Sleep, thirst ?? Needs.Thirst);
        }

        public bool IslandAvailable { get; set; } = true;

        public FakeBoatDestination Destination { get; } = new();
        public bool Aboard { get; set; } = true;
        public int? LastBoat { get; set; } = 77;
        public FakeBoatCondition Condition { get; } = new();
        public float Drive { get; private set; }
        public bool DamageEnabled { get; private set; } = true;
        public bool OverrideAvailable { get; set; } = true;

        public void SetDrive(float speed) => Drive = speed;

        public bool TrySetDamageEnabled(bool enabled)
        {
            if (!OverrideAvailable)
                return false;
            DamageEnabled = enabled;
            return true;
        }

        public string FindCondition(int? boatId, out IBoatCondition boat)
        {
            boat = null;
            SelectedBoat = boatId ?? (Aboard ? 42 : LastBoat);
            if (!SelectedBoat.HasValue)
                return "No current or last boat.";
            if (SelectedBoat != 42 && SelectedBoat != 77 && SelectedBoat != 40)
                return "Unknown boat ID.";
            boat = Condition;
            return null;
        }

        public int? BoardingTarget { get; private set; }
        public int? SelectedBoat { get; private set; }
        public int? DestinationPort { get; private set; }

        public Coordinates? TargetCoords { get; private set; }
        public float? Height { get; private set; }
        public bool Nearby { get; private set; }

        public ConsoleLine GetCoordinates() => "Latitude and longitude: 36 0";

        public ConsoleLine Measure(bool heading, string kind, int target) =>
            $"{(heading ? "heading" : "distance")} {kind} {target}";

        public ConsoleLine MovePlayerTo(Coordinates coords)
        {
            TargetCoords = coords;
            return "Moved player.";
        }

        public int? ObjectTarget { get; private set; }

        public ConsoleLine MovePlayerToObject(int index)
        {
            if (index != 45)
                return ConsoleLine.Error($"Unknown object {index}.");
            ObjectTarget = index;
            return $"Moved to object {index}.";
        }

        public ConsoleLine MovePlayerUp(float meters)
        {
            Height = meters;
            return "Raised player.";
        }

        public ConsoleLine MoveBoat(int? boatId, Coordinates? destination, bool nearby)
        {
            SelectedBoat = boatId ?? 42;
            TargetCoords = destination;
            Nearby = nearby;
            return "Moved boat.";
        }

        public ConsoleLine MoveToBoat(int index)
        {
            BoardingTarget = index;
            return index == 42 ? "Moved to boat 42." : ConsoleLine.Error("Unknown boat ID.");
        }

        public (float Length, bool Reverse)[] Reefs = Array.Empty<(float, bool)>();

        public ConsoleLine SetSails(bool unfurl)
        {
            if (!Aboard)
                return ConsoleLine.Error("Board a boat first.");
            var sails = new BoatCommand.Sails(unfurl);
            foreach (ref var reef in Reefs.AsSpan())
                sails.Apply(ref reef.Length, reef.Reverse);
            return sails.Result();
        }

        public string PrepareBoatMove(int portId, int? boatId, out IBoatDestination destination)
        {
            destination = null;
            if (!boatId.HasValue && !Aboard)
                return "Board a boat first.";
            if (boatId.HasValue && boatId != 42 && boatId != 77)
                return "Unknown boat ID.";

            DestinationPort = portId;
            SelectedBoat = boatId ?? 42;
            Destination.PlayerAboard = Aboard && SelectedBoat == 42;
            destination = Destination;
            return null;
        }

        // Two ports share an island. Only West Bay has a trade office.
        public string PortName(int portId) =>
            portId switch
            {
                8 => "West Bay",
                3 => "Reef Harbor",
                _ => null,
            };

        public bool HasTradeOffice(int islandId) => IslandAvailable && islandId == 1;

        public bool TryGetPortOffice(int portId, out ITradeOffice office)
        {
            office = IslandAvailable && portId == 8 ? this : null;
            return IslandAvailable;
        }

        public bool CanMove { get; set; } = true;
        public bool IsReady { get; set; } = true;
        public float Distance { get; set; } = 40000f;
        public IslandDistances Distances { get; set; } = new(1800f, 1000f, 10000f);
        public Func<float, Placement> Place { get; set; } = _ => Placement.Moved;

        public Placement TryPlace(float distance)
        {
            Attempts.Add(distance);
            return Place(distance);
        }
    }
}
