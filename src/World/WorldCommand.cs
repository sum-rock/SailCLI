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
                    "Offices and shipyards (x = yes, ? = unknown)."
                )
            );
            lines.Add(ConsoleLine.Command(SpawnItem.Syntax, "Spawn an item at the crosshair."));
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

        public static void Execute(string[] args, List<ConsoleLine> output)
        {
            if (args.Length >= 2 && args[1].Equals("list", StringComparison.OrdinalIgnoreCase))
                ListCommand.Execute(args, output);
            else if (
                args.Length >= 2
                && args[1].Equals("spawn", StringComparison.OrdinalIgnoreCase)
            )
                output.Add(SpawnItem.Execute(args, new SailwindWorld()));
            else if (args.Length >= 2 && args[1].Equals("set", StringComparison.OrdinalIgnoreCase))
            {
                var world = new SailwindWorld();
                switch (args.Length >= 3 ? args[2].ToLowerInvariant() : "")
                {
                    case "damage":
                        output.Add(SetDamage.Execute(args, world));
                        break;
                    case "weather":
                        output.Add(SetWeather.Execute(args, world));
                        break;
                    case "time":
                        output.Add(SetTime.Execute(args, world));
                        break;
                    case "wind":
                        output.Add(SetWindDirection.Execute(args, world));
                        break;
                    default:
                        output.Add(
                            ConsoleLine.Error(
                                "Usage: world set <time|weather|wind|damage>. See help."
                            )
                        );
                        break;
                }
            }
            else
                output.Add(
                    ConsoleLine.Error(
                        ListCommand.Usage
                            + ", world spawn item or world set <time|weather|wind|damage>. See help."
                    )
                );
        }
    }
}
