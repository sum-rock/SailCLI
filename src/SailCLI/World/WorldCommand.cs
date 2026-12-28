// Routes world commands to their handlers.
using System;
using System.Collections.Generic;
using SailCLI.Util;

namespace SailCLI.World
{
    internal static partial class WorldCommand
    {
        public static void AddHelp(List<ConsoleLine> lines)
        {
            lines.Add(
                ConsoleLine.Command(
                    "world list boats",
                    "List boat IDs and names.",
                    startsSection: true
                )
            );
            lines.Add(
                ConsoleLine.Command(
                    "world list islands",
                    "Show island IDs, names and associated port IDs."
                )
            );
            lines.Add(
                ConsoleLine.Command(
                    "world list <items|goods|ports|objects|sails|regions>",
                    "Show names and IDs."
                )
            );
            lines.Add(
                ConsoleLine.Command("world find item <text>", "Search display and prefab names.")
            );
            lines.Add(ConsoleLine.Command("world get time", "Show local and global time."));
            lines.Add(ConsoleLine.Command("world get region", "Show weather and port region."));
            lines.Add(ConsoleLine.Command(Trade.PriceSyntax, "Compare prices across ports."));
            lines.Add(ConsoleLine.Command(Trade.PricesSyntax, "Show prices at a port by ID."));
            lines.Add(
                ConsoleLine.Command("world respawn shops", "Restock empty slots within 28 miles.")
            );
            lines.Add(ConsoleLine.Command(SpawnItem.Syntax, "Spawn an item at the crosshair."));
            lines.Add(
                ConsoleLine.Command(
                    "world export <boats|islands|objects|items|food>",
                    "Export data to CSV."
                )
            );
            lines.Add(
                ConsoleLine.Command(
                    "world export <goods|ports|sails|regions>",
                    "Export IDs and names to CSV."
                )
            );
            lines.Add(
                ConsoleLine.Command(
                    "world export parts [boat id]",
                    "Export parts for one boat or all."
                )
            );
            lines.Add(
                ConsoleLine.Command(
                    "world set timescale <raw|ratio|percent> <value>",
                    "Hours/sec, game seconds/sec or % of default."
                )
            );
            lines.Add(
                ConsoleLine.Command("world set timescale auto", "Restore the original day rate.")
            );
            lines.Add(
                ConsoleLine.Command(
                    "world set gamespeed <multiplier>",
                    "Scale simulation speed. Normal is 1."
                )
            );
            lines.Add(
                ConsoleLine.Command(
                    "world set wind speed <knots>",
                    "Hold wind speed for 90 seconds."
                )
            );
            lines.Add(
                ConsoleLine.Command(
                    "world set wind speed <calm|breeze|gale|storm>",
                    "0, 10, 35 or 50 knots for 90 seconds."
                )
            );
            lines.Add(
                ConsoleLine.Command(SetDamage.Syntax, "Toggle impact damage and daily wear.")
            );
            lines.Add(
                ConsoleLine.Command(SetTime.Syntax, "Set the global hour on the current day.")
            );
            lines.Add(
                ConsoleLine.Command(SetWeather.Syntax, "Choose a preset or use auto to reset.")
            );
            lines.Add(
                ConsoleLine.Command(SetWindDirection.Syntax, "Wind from 0=N, 90=E, 180=S, 270=W.")
            );
        }

        public static void Execute(string[] args, List<ConsoleLine> output, IGameWorld world)
        {
            if (!world.IsLoaded)
            {
                output.Add(ConsoleLine.Error("Load a world before using world commands."));
                return;
            }
            string verb = args.Length > 1 ? args[1].ToLowerInvariant() : "";
            string subject = args.Length > 2 ? args[2].ToLowerInvariant() : "";
            switch (verb)
            {
                case "list":
                case "find":
                    ListCommand.Execute(args, output, world);
                    return;
                case "get":
                    if (subject == "price" || subject == "prices")
                        Trade.Execute(args, output, world, byPort: subject == "prices");
                    else
                        output.Add(Rates.Get(args, world, subject));
                    return;
                case "export":
                    output.Add(ExportData.Execute(args, world, subject));
                    return;
                case "respawn":
                    output.Add(
                        args.Length == 3 && subject == "shops"
                            ? world.RestockShops()
                            : ConsoleLine.Error("Usage: world respawn shops.")
                    );
                    return;
                case "spawn":
                    output.Add(SpawnItem.Execute(args, world));
                    return;
                case "set":
                    output.Add(Set(args, world, subject));
                    return;
                default:
                    output.Add(
                        ConsoleLine.Error(
                            "Usage: world <list|find|get|set|spawn|respawn|export>. See help."
                        )
                    );
                    return;
            }
        }

        private static ConsoleLine Set(string[] args, IGameWorld world, string subject)
        {
            switch (subject)
            {
                case "damage":
                    return SetDamage.Execute(args, world);
                case "weather":
                    return SetWeather.Execute(args, world);
                case "time":
                    return SetTime.Execute(args, world);
                case "timescale":
                    return Rates.Day(args, world);
                case "gamespeed":
                    return Rates.Game(args, world);
                case "wind":
                    if (
                        args.Length >= 4
                        && args[3].Equals("speed", StringComparison.OrdinalIgnoreCase)
                    )
                        return Rates.WindSpeed(args, world);
                    return SetWindDirection.Execute(args, world);
                default:
                    return ConsoleLine.Error(
                        "Usage: world set <time|timescale|gamespeed|weather|wind|damage>. See help."
                    );
            }
        }
    }
}
