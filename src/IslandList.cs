// Lists registered islands in index order using the same office lookup as player moveto.
using System.Collections.Generic;

namespace SailCLI
{
    internal static class IslandList
    {
        public static void Append(IPlayerWorld world, List<ConsoleLine> output)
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
                            isHeader: true
                        )
                    );

                bool hasOffice = world.TryGetIsland(index, out var office) && office != null;
                output.Add(
                    new ConsoleLine(
                        text: index.ToString(),
                        name: name,
                        thirdColumn: hasOffice ? "x" : ""
                    )
                );
            }

            if (output.Count == start)
                output.Add("No islands found.");
        }
    }
}
