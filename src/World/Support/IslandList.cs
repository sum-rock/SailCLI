// Lists registered islands in index order using the same office lookup as player moveto.
using System.Collections.Generic;
using SailCLI.Util;

namespace SailCLI.World
{
    internal static class IslandList
    {
        public static void Append(
            IGameWorld world,
            IReadOnlyDictionary<int, bool> shipyards,
            List<ConsoleLine> output
        )
        {
            int start = output.Count;
            for (int index = 0; index < world.IslandCount; index++)
            {
                string name = world.IslandName(index);
                if (name == null)
                    continue;

                if (output.Count == start)
                    output.Add(
                        new ConsoleLine(
                            text: "Index",
                            name: "Name",
                            thirdColumn: "Trade office",
                            fourthColumn: "Shipyard",
                            isHeader: true
                        )
                    );

                bool known = shipyards.TryGetValue(index, out bool hasShipyard);
                bool hasOffice = world.TryGetIsland(index, out var office) && office != null;
                output.Add(
                    new ConsoleLine(
                        text: index.ToString(),
                        name: name,
                        thirdColumn: hasOffice ? "x" : "",
                        fourthColumn: !known ? "?"
                            : hasShipyard ? "x"
                            : ""
                    )
                );
            }

            if (output.Count == start)
                output.Add("No islands found.");
        }
    }
}
