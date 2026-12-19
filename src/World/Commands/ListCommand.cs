// Lists indexed world data and searches both item names and prefab names.
using System;
using System.Collections.Generic;
using System.Linq;
using SailCLI.Util;

namespace SailCLI.World
{
    internal static partial class WorldCommand
    {
        private static class ListCommand
        {
            public static void Execute(string[] args, List<ConsoleLine> output, IGameWorld world)
            {
                bool search = args[1].Equals("find", StringComparison.OrdinalIgnoreCase);
                string kind = args.Length > 2 ? args[2].ToLowerInvariant() : "";
                string query =
                    args.Length <= 3
                        ? ""
                        : string.Join(" ", args, 3, args.Length - 3).Trim('"').Trim();
                if (search)
                {
                    if (kind != "item" || query.Length == 0)
                    {
                        output.Add(ConsoleLine.Error("Usage: world find item <text>."));
                        return;
                    }
                    kind = "items";
                }
                else if (
                    args.Length != 3
                    || !new[]
                    {
                        "boats",
                        "islands",
                        "items",
                        "goods",
                        "ports",
                        "objects",
                        "sails",
                        "regions",
                    }.Contains(kind)
                )
                {
                    output.Add(
                        ConsoleLine.Error(
                            "Usage: world list <boats|islands|items|goods|ports|objects|sails|regions>."
                        )
                    );
                    return;
                }
                if (kind == "islands")
                {
                    IslandList.Append(world, world.Shipyards, output);
                    return;
                }
                int start = output.Count;
                foreach (var entry in world.Catalog(kind).OrderBy(row => row.Id))
                {
                    if (
                        search
                        && entry.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0
                        && (entry.Internal ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase)
                            < 0
                    )
                        continue;
                    if (output.Count == start)
                        output.Add(
                            new ConsoleLine(
                                "Index",
                                "Name",
                                entry.Internal == null ? null : "Prefab",
                                isHeader: true
                            )
                        );
                    output.Add(new ConsoleLine(entry.Id.ToString(), entry.Name, entry.Internal));
                }
                if (output.Count == start)
                    output.Add($"No {kind} found.");
            }
        }
    }
}
