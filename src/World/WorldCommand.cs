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
        }

        public static void Execute(string[] args, List<ConsoleLine> output)
        {
            if (args.Length >= 2 && args[1].Equals("list", StringComparison.OrdinalIgnoreCase))
                ListCommand.Execute(args, output);
            else if (args.Length >= 2 && args[1].Equals("set", StringComparison.OrdinalIgnoreCase))
            {
                var world = new SailwindWorld();
                if (
                    args.Length >= 3
                    && args[2].Equals("weather", StringComparison.OrdinalIgnoreCase)
                )
                    output.Add(SetWeather.Execute(args, world));
                else if (
                    args.Length >= 3
                    && args[2].Equals("time", StringComparison.OrdinalIgnoreCase)
                )
                    output.Add(SetTime.Execute(args, world));
                else
                    output.Add(
                        ConsoleLine.Error("Usage: " + SetTime.Syntax + " or " + SetWeather.Syntax)
                    );
            }
            else
                output.Add(
                    ConsoleLine.Error(ListCommand.Usage + " or world set <time|weather>. See help.")
                );
        }
    }
}
