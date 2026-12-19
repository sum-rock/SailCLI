// Resolves a good or port before reading its live market prices.
using System;
using System.Collections.Generic;
using System.Linq;
using SailCLI.Util;

namespace SailCLI.World
{
    internal static partial class WorldCommand
    {
        private static class Trade
        {
            public static void Execute(
                string[] args,
                List<ConsoleLine> output,
                IGameWorld world,
                bool byPort
            )
            {
                string query = Query(args);
                string target = byPort ? "port" : "good";
                if (query.Length == 0)
                {
                    output.Add(
                        ConsoleLine.Error(
                            byPort
                                ? "Usage: world get prices <port>."
                                : "Usage: world get price <good name>."
                        )
                    );
                    return;
                }
                bool numeric = Movement.TryIndex(query, out int id);
                var matches = world
                    .Catalog(byPort ? "ports" : "goods")
                    .Where(row =>
                        numeric
                            ? row.Id == id
                            : row.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    )
                    .ToList();
                if (matches.Count > 1)
                {
                    var exact = matches
                        .Where(row => row.Name.Equals(query, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    if (exact.Count > 0)
                        matches = exact;
                }
                if (matches.Count != 1)
                {
                    output.Add(
                        ConsoleLine.Error(
                            matches.Count == 0
                                ? $"Unknown {target}: {query}."
                                : $"Multiple matches for {query}. Use a full name or ID."
                        )
                    );
                    return;
                }
                var match = matches[0];
                int start = output.Count;
                foreach (var price in world.Prices(byPort, match.Id))
                {
                    if (output.Count == start)
                    {
                        output.Add($"{match.Name} (ID {match.Id})   - = unavailable");
                        output.Add(
                            new ConsoleLine(
                                "ID",
                                byPort ? "Good" : "Port",
                                "Buy",
                                "Sell",
                                isHeader: true
                            )
                        );
                    }
                    output.Add(
                        new ConsoleLine(
                            price.Id.ToString(),
                            price.Name,
                            price.Buy?.ToString() ?? "-",
                            price.Sell.ToString()
                        )
                    );
                }
                if (output.Count == start)
                    output.Add(ConsoleLine.Error("No market data available."));
            }
        }
    }
}
