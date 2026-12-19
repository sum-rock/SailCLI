// Shares index parsing and one pending move between the player and boat commands.
using System;
using System.Collections.Generic;
using System.Globalization;
using SailCLI.Boat;
using SailCLI.Player;
using SailCLI.World;

namespace SailCLI.Util
{
    internal interface IGameWorld
    {
        bool IsLoaded { get; }
        bool TrySetGlobalHour(int hour);
        (float Local, float Global)? Clock { get; }
        float? DefaultDayRate { get; }
        bool SetDayRate(float? rate);
        bool SetGameSpeed(float speed);
        bool SetWindSpeed(float knots);
        string CurrentRegion { get; }
        IReadOnlyDictionary<int, bool> Shipyards { get; }
        IEnumerable<(int Id, string Name, string Internal)> Catalog(string kind);
        IEnumerable<(int Id, string Name, int? Buy, int Sell)> Prices(bool byPort, int id);
        ConsoleLine RestockShops();
        ConsoleLine Export(string kind, int? boatId);
        bool TrySetWeather(WeatherMode mode);
        ConsoleLine SetWindDirection(int bearing);
        NeedsSnapshot? GetNeeds();
        bool TrySetNeedsDecay(bool enabled);
        bool TrySetWalkSpeed(float speed);
        ConsoleLine GetHeldWeight();
        ConsoleLine PrepareFood(bool smoke);
        ConsoleLine SpawnItem(int index);
        int RequiredReputation(int level);
        int[] PlayerBalances { get; }
        int? GetReputation(int region);
        void AddReputation(int region, int amount);
        float Now { get; }
        IEnumerable<(int Id, string Name)> Boats();
        IIslandDestination[] SceneryAt(Coordinates coords, bool nearby);
        int IslandCount { get; }
        string IslandName(int index);
        void SetNeeds(int? hunger, int? sleep, int? thirst);
        ConsoleLine GetCoordinates();
        ConsoleLine Measure(bool heading, string kind, string target);
        ConsoleLine MovePlayerToObject(int index);
        ConsoleLine MovePlayerUp(float meters);
        ConsoleLine MovePlayerTo(Coordinates coords);
        ConsoleLine MoveToBoat(int index);
        ConsoleLine MoveBoat(int? boatId, Coordinates? destination, bool nearby);
        string FindCondition(int? boatId, out IBoatCondition boat);
        void SetDrive(float speed);
        bool TrySetDamageEnabled(bool enabled);
        ConsoleLine SetSails(bool unfurl);
        string PrepareBoatMove(int index, int? boatId, out IBoatDestination destination);
        bool TryGetIsland(int index, out ITradeOffice office);
    }

    internal sealed class Movement
    {
        private IslandMove move;
        public IGameWorld World { get; }
        public bool Pending => move != null;

        public Movement(IGameWorld world) => World = world;

        public static bool TryNumber(string text, out float value) =>
            float.TryParse(
                text,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out value
            )
            && !float.IsNaN(value)
            && !float.IsInfinity(value);

        public static bool TryIndex(string target, out int index)
        {
            if (target.Length >= 2 && target[0] == '"' && target[target.Length - 1] == '"')
                target = target.Substring(1, target.Length - 2);
            return int.TryParse(target, NumberStyles.None, CultureInfo.InvariantCulture, out index);
        }

        public static bool TryBoatId(IGameWorld world, string selector, out int index)
        {
            if (TryIndex(selector, out index))
                return true;
            if (!world.IsLoaded || string.IsNullOrWhiteSpace(selector))
                return false;

            // Match a whole name or a distinct word in the registered name. Never guess between boats.
            int? match = null;
            foreach (var boat in world.Boats())
            {
                if (
                    !string.Equals(boat.Name, selector, StringComparison.OrdinalIgnoreCase)
                    && !Array.Exists(
                        boat.Name.Split(' ', '_', '-', '(', ')'),
                        word => word.Equals(selector, StringComparison.OrdinalIgnoreCase)
                    )
                )
                    continue;
                if (match.HasValue)
                    return false;
                match = boat.Id;
            }
            index = match.GetValueOrDefault();
            return match.HasValue;
        }

        public ConsoleLine AtCoordinates(Coordinates coords, bool nearby, Func<ConsoleLine> arrive)
        {
            var scenery = World.SceneryAt(coords, nearby);
            if (scenery == null)
                return ConsoleLine.Error("Destination scenery is unavailable.");
            if (scenery.Length == 0)
                return arrive();
            return Start(new CoordinateMove(coords, scenery, World.Now, arrive));
        }

        public string Start(IslandMove next)
        {
            move = next;
            return next.StartMessage;
        }

        public void Cancel()
        {
            move?.Dispose();
            move = null;
        }

        public ConsoleLine? Update()
        {
            if (move == null)
                return null;

            try
            {
                var result = move.Update(now: World.Now);
                if (result != null)
                    Cancel();
                return result;
            }
            catch
            {
                Cancel();
                throw;
            }
        }
    }
}
