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
        }

        public static void Execute(string[] args, List<ConsoleLine> output)
        {
            if (args.Length >= 2 && args[1].Equals("list", StringComparison.OrdinalIgnoreCase))
                ListCommand.Execute(args, output);
            else if (args.Length >= 2 && args[1].Equals("set", StringComparison.OrdinalIgnoreCase))
                output.Add(SetTime.Execute(args, world: new SailwindWorld()));
            else
                output.Add(ConsoleLine.Error(ListCommand.Usage + " or " + SetTime.Syntax));
        }
    }
}
