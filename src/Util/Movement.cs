// Shares index parsing and one pending move between the player and boat commands.
using System;
using System.Globalization;

namespace SailCLI.Util
{
    internal interface IGameWorld
    {
        bool IsLoaded { get; }
        float Now { get; }
        int IslandCount { get; }
        string IslandName(int index);
        string MoveToBoat(int index);
        string PrepareShipyardMove(int index, int? boatId, out IShipyardDestination destination);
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

        public string Update()
        {
            if (move == null)
                return null;

            try
            {
                string result = move.Update(now: World.Now);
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
