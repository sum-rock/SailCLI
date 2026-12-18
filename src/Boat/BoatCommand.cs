// Routes boat commands to their private handlers.
using System;
using System.Collections.Generic;
using SailCLI.Util;

namespace SailCLI.Boat
{
    internal static partial class BoatCommand
    {
        public static void AddHelp(List<ConsoleLine> lines)
        {
            lines.Add("boat moveto island <island id>    Move your current boat to a dock.");
            lines.Add("boat moveto island <boat id> <island id>    Move a listed boat to a dock.");
            lines.Add("boat moveto shipyard <island id>    Move your current boat to a shipyard.");
            lines.Add(
                "boat moveto shipyard <boat id> <island id>    Move a boat by its list index."
            );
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
