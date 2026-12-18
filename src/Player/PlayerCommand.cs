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
            lines.Add(
                ConsoleLine.Command(
                    "+--",
                    "player moveto island <island id>",
                    "Go to the island's trade office."
                )
            );
            lines.Add(
                ConsoleLine.Command(
                    "|--",
                    "player moveto boat <boat id>",
                    "Board a boat by its listed ID."
                )
            );
            lines.Add(
                ConsoleLine.Command(
                    "|--",
                    SetStatus.Syntax,
                    "Set one or all needs as a percentage."
                )
            );
            lines.Add(
                ConsoleLine.Command("|--", GiveMoney.Syntax, "Add money in the selected currency.")
            );
            lines.Add(
                ConsoleLine.Command(
                    "\\--",
                    GiveRep.Syntax,
                    "Add reputation in the selected region."
                )
            );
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
