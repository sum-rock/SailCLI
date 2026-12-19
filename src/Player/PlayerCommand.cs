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
                    "player moveto island <island id>",
                    "Go to the island's trade office.",
                    startsSection: true
                )
            );
            lines.Add(
                ConsoleLine.Command(
                    "player moveto boat <boat id>",
                    "Board a boat by its listed ID."
                )
            );
            lines.Add(ConsoleLine.Command(Navigation.Coords, "Move to decimal coordinates."));
            lines.Add(ConsoleLine.Command(Navigation.Object, "Move to a world object by ID."));
            lines.Add(ConsoleLine.Command(Navigation.Up, "Rise by 5 meters or the given height."));
            lines.Add(ConsoleLine.Command("player get coords", "Show latitude and longitude."));
            lines.Add(
                ConsoleLine.Command(
                    "player get distance " + Navigation.Target,
                    "Show miles and degrees."
                )
            );
            lines.Add(
                ConsoleLine.Command(
                    "player get heading " + Navigation.Target,
                    "Show compass bearing in degrees."
                )
            );
            lines.Add(
                ConsoleLine.Command(SetStatus.Syntax, "Set one or all needs as a percentage.")
            );
            lines.Add(ConsoleLine.Command(GiveMoney.Syntax, "Add money in the selected currency."));
            lines.Add(
                ConsoleLine.Command(GiveRep.Syntax, "Add reputation in the selected region.")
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
            if (args.Length >= 2 && args[1].Equals("get", StringComparison.OrdinalIgnoreCase))
                return Navigation.Get(args, movement.World);
            if (movement.Pending)
                return ConsoleLine.Error("A move is already in progress.");
            if (args.Length >= 2 && args[1].Equals("moveto", StringComparison.OrdinalIgnoreCase))
            {
                if (
                    args.Length >= 3
                    && (
                        args[2].Equals("coords", StringComparison.OrdinalIgnoreCase)
                        || args[2].Equals("object", StringComparison.OrdinalIgnoreCase)
                        || args[2].Equals("up", StringComparison.OrdinalIgnoreCase)
                    )
                )
                    return Navigation.Move(args, movement);
                return MoveTo.Execute(args, movement);
            }
            return ConsoleLine.Error(
                "Usage: player moveto, player get, player set status, player give money or player give rep. See help."
            );
        }

        private static bool TryAmount(string text, out int amount) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out amount)
            && amount > 0;
    }
}
