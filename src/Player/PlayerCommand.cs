// Routes player commands to their private handlers.
using System;
using System.Collections.Generic;
using System.Globalization;
using SailCLI.Util;

namespace SailCLI.Player
{
    internal static partial class PlayerCommand
    {
        public static void AddHelp(List<ConsoleLine> lines)
        {
            lines.Add("player moveto island <index>    Move to the trade office by island index.");
            lines.Add("player moveto boat <id>    Board a boat by its world list boats index.");
            lines.Add(SetStatus.Syntax + "    Set needs as a percentage.");
            lines.Add(GiveMoney.Syntax + "    Add to your balance.");
            lines.Add(GiveRep.Syntax + "    Add regional reputation.");
        }

        public static ConsoleLine Execute(string[] args, Movement movement)
        {
            if (args.Length >= 2 && args[1].Equals("set", StringComparison.OrdinalIgnoreCase))
                return SetStatus.Execute(args, movement.World);
            if (args.Length >= 2 && args[1].Equals("give", StringComparison.OrdinalIgnoreCase))
            {
                if (args.Length >= 3 && args[2].Equals("rep", StringComparison.OrdinalIgnoreCase))
                    return GiveRep.Execute(args, movement.World);
                if (args.Length >= 3 && args[2].Equals("money", StringComparison.OrdinalIgnoreCase))
                    return GiveMoney.Execute(args, movement.World);
                return ConsoleLine.Error(
                    "Usage: " + GiveMoney.Syntax + " or " + GiveRep.Syntax + "."
                );
            }
            if (movement.Pending)
                return ConsoleLine.Error("A move is already in progress.");
            if (args.Length >= 2 && args[1].Equals("moveto", StringComparison.OrdinalIgnoreCase))
                return MoveTo.Execute(args, movement);
            return ConsoleLine.Error(
                "Usage: player moveto, player set status, player give money or player give rep. See help."
            );
        }

        private static bool TryAmount(string text, out int amount) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out amount)
            && amount > 0;
    }
}
