// Routes player commands to their private handlers.
using System;
using System.Collections.Generic;
using SailCLI.Util;

namespace SailCLI.Player
{
    internal static partial class PlayerCommand
    {
        public static void AddHelp(List<ConsoleLine> lines)
        {
            lines.Add("player moveto island <index>    Move to the trade office by island index.");
            lines.Add("player moveto boat <id>    Board a boat by its world list boats index.");
        }

        public static ConsoleLine Execute(string[] args, Movement movement)
        {
            if (movement.Pending)
                return ConsoleLine.Error("A move is already in progress.");
            if (args.Length >= 2 && args[1].Equals("moveto", StringComparison.OrdinalIgnoreCase))
                return MoveTo.Execute(args, movement);
            return ConsoleLine.Error(MoveTo.Usage);
        }
    }
}
