// Resolves a good or port before reading its live market prices.
using System.Collections.Generic;
using System.Linq;
using SailCLI.Util;

namespace SailCLI.World
{
    internal static partial class WorldCommand
    {
        private static class Trade
        {
            public const string PriceSyntax = "world get price <good id>";
            public const string PricesSyntax = "world get prices <port id>";

            public static void Execute(
                string[] args,
                List<ConsoleLine> output,
                IGameWorld world,
                bool byPort
            )
            {
                string target = byPort ? "port" : "good";
                if (args.Length != 4 || !Movement.TryIndex(args[3], out int id))
                {
                    output.Add(
                        ConsoleLine.Error(
                            $"Usage: {(byPort ? PricesSyntax : PriceSyntax)}. See world list {target}s."
                        )
                    );
                    return;
                }
                var match = world.Catalog(target + "s").FirstOrDefault(row => row.Id == id);
                if (match.Name == null)
                {
                    output.Add(
                        ConsoleLine.Error($"Unknown {target} ID {id}. See world list {target}s.")
                    );
                    return;
                }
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
