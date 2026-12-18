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
            lines.Add("world list boats    List boat scene indexes and names.");
            lines.Add(
                "world list islands    Trade offices and shipyards (x = present, ? = unknown)."
            );
            lines.Add(SetTime.Syntax + "    Set the global hour without changing the day.");
            lines.Add(SetWeather.Syntax + "    Change the weather.");
            lines.Add(SetWindDirection.Syntax + "    Apparent wind from 0=N, 90=E, 180=S, 270=W.");
        }

        public static void Execute(string[] args, List<ConsoleLine> output)
        {
            if (args.Length >= 2 && args[1].Equals("list", StringComparison.OrdinalIgnoreCase))
                ListCommand.Execute(args, output);
            else if (args.Length >= 2 && args[1].Equals("set", StringComparison.OrdinalIgnoreCase))
            {
                var world = new SailwindWorld();
                switch (args.Length >= 3 ? args[2].ToLowerInvariant() : "")
                {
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
                            ConsoleLine.Error("Usage: world set <time|weather|wind>. See help.")
                        );
                        break;
                }
            }
            else
                output.Add(
                    ConsoleLine.Error(
                        ListCommand.Usage + " or world set <time|weather|wind>. See help."
                    )
                );
        }
    }
}
