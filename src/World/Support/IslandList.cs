// Lists registered islands in index order with their port IDs.
using System.Collections.Generic;
using SailCLI.Util;

namespace SailCLI.World
{
    internal static class IslandList
    {
        public static void Append(IGameWorld world, List<ConsoleLine> output)
        {
            int start = output.Count;
            for (int index = 0; index < world.IslandCount; index++)
            {
                string name = world.IslandName(index);
                if (name == null)
                    continue;

                if (output.Count == start)
                    output.Add(new ConsoleLine("Index", "Name", "Port ID", isHeader: true));

                output.Add(
                    new ConsoleLine(
                        index.ToString(),
                        name,
                        string.Join(", ", world.IslandPortIds(index))
                    )
                );
            }

            if (output.Count == start)
                output.Add("No islands found.");
        }
    }
}
