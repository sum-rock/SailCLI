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
            lines.Add(
                ConsoleLine.Command(PlayerNeeds.GetSyntax, "Show needs, debts and nutrition.")
            );
            lines.Add(
                ConsoleLine.Command(HeldItem.Weight, "Weigh the held item and its contents.")
            );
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
                ConsoleLine.Command(PlayerNeeds.SetSyntax, "Set one or all needs as a percentage.")
            );
            lines.Add(
                ConsoleLine.Command(
                    PlayerNeeds.Decay,
                    "Pause all needs updates, including recovery."
                )
            );
            lines.Add(
                ConsoleLine.Command(PlayerNeeds.WalkSpeed, "Set walking speed. Normal is 1.")
            );
            lines.Add(
                ConsoleLine.Command(
                    GiveMoney.SetSyntax,
                    "Set balance. 0 lions, 1 dragons, 2 crowns, 3 gold."
                )
            );
            lines.Add(
                ConsoleLine.Command(
                    GiveRep.LevelSyntax,
                    "Set level. 0 Al'Ankh, 1 Emerald, 2 Aestrin."
                )
            );
            lines.Add(ConsoleLine.Command(HeldItem.Cook, "Cook the held food."));
            lines.Add(ConsoleLine.Command(HeldItem.Smoke, "Smoke the held food."));
            lines.Add(
                ConsoleLine.Command(
                    GiveMoney.Syntax,
                    "Add money. 0 lions, 1 dragons, 2 crowns, 3 gold."
                )
            );
            lines.Add(
                ConsoleLine.Command(GiveRep.Syntax, "Add rep. 0 Al'Ankh, 1 Emerald, 2 Aestrin.")
            );
        }

        public static ConsoleLine Execute(string[] args, Movement movement)
        {
            if (args.Length >= 2 && args[1].Equals("set", StringComparison.OrdinalIgnoreCase))
            {
                switch (args.Length > 2 ? args[2].ToLowerInvariant() : "")
                {
                    case "money":
                        return GiveMoney.Execute(args, movement.World, replace: true);
                    case "level":
                        return GiveRep.Execute(args, movement.World, setLevel: true);
                    case "walkspeed":
                        return PlayerNeeds.SetWalkSpeed(args, movement.World);
                    case "needs":
                        return PlayerNeeds.SetNeeds(args, movement.World);
                    default:
                        return ConsoleLine.Error(
                            "Usage: player set <needs|walkspeed|money|level>. See help."
                        );
                }
            }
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
            {
                if (args.Length >= 3 && args[2].Equals("needs", StringComparison.OrdinalIgnoreCase))
                    return PlayerNeeds.GetNeeds(args, movement.World);
                if (
                    args.Length >= 3
                    && args[2].Equals("weight", StringComparison.OrdinalIgnoreCase)
                )
                    return HeldItem.Execute(args, movement.World);
                return Navigation.Get(args, movement.World);
            }
            if (
                args.Length >= 2
                && (
                    args[1].Equals("cook", StringComparison.OrdinalIgnoreCase)
                    || args[1].Equals("smoke", StringComparison.OrdinalIgnoreCase)
                )
            )
                return HeldItem.Execute(args, movement.World);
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
                "Usage: player moveto, get, set, give, cook or smoke. See help."
            );
        }

        private static bool TryAmount(string text, out int amount, bool allowZero = false) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out amount)
            && (allowZero || amount > 0);
    }
}
