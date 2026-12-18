// Looks up islands by index and manages one pending player command per console.
using System;
using System.Text.RegularExpressions;

namespace SailCLI
{
    internal interface IPlayerWorld
    {
        bool IsLoaded { get; }
        float Now { get; }
        int IslandCount { get; }
        string IslandName(int index);
        bool TryGetIsland(int index, out ITradeOffice office);
    }

    internal sealed class PlayerCommands
    {
        private readonly IPlayerWorld world;
        private IslandMove move;

        public PlayerCommands(IPlayerWorld world) => this.world = world;

        public string Execute(string command)
        {
            if (move != null)
                return "A move is already in progress.";

            var match = Regex.Match(
                command,
                @"^player +moveto +island +(?:""(?<index>[0-9]+)""|(?<index>[0-9]+))$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
            );
            if (!int.TryParse(match.Groups["index"].Value, out int index))
                return "Usage: player moveto island <index>. See world list islands.";
            if (!world.IsLoaded)
                return "Load a world before moving the player.";

            string name = index < world.IslandCount ? world.IslandName(index) : null;
            if (name == null)
                return $"Unknown island index {index}. See world list islands.";

            if (!world.TryGetIsland(index, out var office))
                return $"Cannot load island \"{name}\".";
            if (office == null)
                return $"Island \"{name}\" has no trade office.";

            move = new IslandMove(name: name, office: office, now: world.Now);
            return $"Locating the trade office on {name}...";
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
                string result = move.Update(now: world.Now);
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
