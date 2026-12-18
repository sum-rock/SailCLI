// Shares index parsing and one pending move between the player and boat commands.
using System;
using System.Globalization;
using SailCLI.World;

namespace SailCLI.Util
{
    internal interface IGameWorld
    {
        bool IsLoaded { get; }
        bool TrySetGlobalHour(int hour);
        bool TrySetWeather(WeatherMode mode);
        ConsoleLine SetWindDirection(int bearing);
        int[] PlayerBalances { get; }
        int? GetReputation(int region);
        void AddReputation(int region, int amount);
        float Now { get; }
        int IslandCount { get; }
        string IslandName(int index);
        void SetPlayerStatus(int? hunger, int? sleep, int? thirst);
        ConsoleLine MoveToBoat(int index);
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

        public static bool TryIndex(string target, out int index)
        {
            if (target.Length >= 2 && target[0] == '"' && target[target.Length - 1] == '"')
                target = target.Substring(1, target.Length - 2);
            return int.TryParse(target, NumberStyles.None, CultureInfo.InvariantCulture, out index);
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
