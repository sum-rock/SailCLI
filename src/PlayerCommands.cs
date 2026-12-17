// Resolves island names and IDs and manages one pending player command per console.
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
                @"^player +moveto +island +(?:""(?<target>[^""]+)""|(?<target>[^"" ]+))$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
            );
            string target = match.Groups["target"].Value.Trim();
            if (target.Length == 0)
                return "Usage: player moveto island \"<name|id>\"";
            if (!world.IsLoaded)
                return "Load a world before moving the player.";

            int selected = -1;
            bool byIndex = int.TryParse(target, out int index);
            for (int i = 0; i < world.IslandCount; i++)
            {
                string candidate = world.IslandName(i);
                if (candidate == null)
                    continue;
                bool matches = byIndex
                    ? i == index
                    : target.Equals(candidate, StringComparison.OrdinalIgnoreCase);
                if (!matches)
                    continue;
                if (selected >= 0)
                    return $"Multiple islands named \"{target}\". Use an island ID.";
                selected = i;
            }
            if (selected < 0)
                return $"Unknown island \"{target}\". See world list islands.";

            string name = world.IslandName(selected);
            if (!world.TryGetIsland(selected, out var office))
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
