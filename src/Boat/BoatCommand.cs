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
            lines.Add(
                ConsoleLine.Command(
                    "boat moveto island [boat id] <island id>",
                    "Dock the selected or current boat.",
                    startsSection: true
                )
            );
            lines.Add(
                ConsoleLine.Command(
                    "boat moveto shipyard [boat id] <island id>",
                    "Take the selected or current boat to a yard."
                )
            );
            lines.Add(
                ConsoleLine.Command(DirectMove.Player, "Bring a boat here and move onto deck.")
            );
            lines.Add(
                ConsoleLine.Command(DirectMove.Coords, "Nearby includes owned boats within 100 m.")
            );
            lines.Add(ConsoleLine.Command(Condition.Get, "Show hull damage or bilge contents."));
            lines.Add(ConsoleLine.Command(Condition.Damage, "Set hull damage as a percentage."));
            lines.Add(
                ConsoleLine.Command(Condition.Water, "Use units or %. Full bilges can sink boats.")
            );
            lines.Add(ConsoleLine.Command(Condition.Owned, "Grant or remove boat ownership."));
            lines.Add(
                ConsoleLine.Command(SetDrive.Syntax, "W/S at the helm. Zero disables drive.")
            );
            lines.Add(
                ConsoleLine.Command(Sails.Syntax, "Set or furl all sails on the current boat.")
            );
        }

        public static ConsoleLine Execute(string[] args, Movement movement)
        {
            if (movement.Pending)
                return ConsoleLine.Error("A move is already in progress.");
            if (
                args.Length >= 2
                && (
                    args[1].Equals("get", StringComparison.OrdinalIgnoreCase)
                    || args[1].Equals("set", StringComparison.OrdinalIgnoreCase)
                )
            )
            {
                if (
                    args.Length >= 3
                    && args[1].Equals("set", StringComparison.OrdinalIgnoreCase)
                    && args[2].Equals("drive", StringComparison.OrdinalIgnoreCase)
                )
                    return SetDrive.Execute(args, movement.World);
                return Condition.Execute(args, movement.World);
            }
            if (args.Length >= 2 && args[1].Equals("moveto", StringComparison.OrdinalIgnoreCase))
            {
                if (
                    args.Length >= 3
                    && (
                        args[2].Equals("player", StringComparison.OrdinalIgnoreCase)
                        || args[2].Equals("coords", StringComparison.OrdinalIgnoreCase)
                    )
                )
                    return DirectMove.Execute(args, movement);
                return MoveTo.Execute(args, movement);
            }
            if (args.Length >= 2 && args[1].Equals("sails", StringComparison.OrdinalIgnoreCase))
                return Sails.Execute(args, movement.World);
            return ConsoleLine.Error(
                "Usage: boat moveto, boat get, boat set or boat sails. See help."
            );
        }
    }
}
