// Reports survival stats and controls the player's needs and movement multiplier.
using System;
using System.Globalization;
using SailCLI.Util;

namespace SailCLI.Player
{
    internal readonly struct NeedsSnapshot
    {
        private readonly float sleep;
        private readonly float hunger;
        private readonly float thirst;
        private readonly float sleepReserve;
        private readonly float foodReserve;
        private readonly float protein;
        private readonly float vitamins;

        public NeedsSnapshot(
            float sleep,
            float hunger,
            float thirst,
            float sleepReserve,
            float foodReserve,
            float protein,
            float vitamins
        )
        {
            this.sleep = sleep;
            this.hunger = hunger;
            this.thirst = thirst;
            this.sleepReserve = sleepReserve;
            this.foodReserve = foodReserve;
            this.protein = protein;
            this.vitamins = vitamins;
        }

        // Sailwind stores the remaining reserve, so a full reserve means zero debt.
        private static float Debt(float reserve) => Math.Max(0, 100 - reserve);

        public override string ToString() =>
            FormattableString.Invariant(
                $"Sleep {sleep:0.#}% (debt {Debt(sleepReserve):0.#}%), hunger {hunger:0.#}% (debt {Debt(foodReserve):0.#}%), thirst {thirst:0.#}%, protein {protein:0.#}%, vitamins {vitamins:0.#}%."
            );
    }

    internal static partial class PlayerCommand
    {
        private static class PlayerNeeds
        {
            public const string GetSyntax = "player get needs";
            public const string SetSyntax = "player set needs <hunger|sleep|thirst|all> <0-100>";
            public const string Decay = "player set needs decay <on|off>";
            public const string WalkSpeed = "player set walkspeed <multiplier>";

            public static ConsoleLine GetNeeds(string[] args, IGameWorld world)
            {
                if (args.Length != 3)
                    return ConsoleLine.Error("Usage: " + GetSyntax + ".");
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before checking player needs.");
                var needs = world.GetNeeds();
                if (!needs.HasValue)
                    return ConsoleLine.Error("Player needs are unavailable.");
                return needs.Value.ToString();
            }

            public static ConsoleLine SetNeeds(string[] args, IGameWorld world)
            {
                if (args.Length >= 4 && args[3].Equals("decay", StringComparison.OrdinalIgnoreCase))
                    return SetDecay(args, world);

                const string usage = "Usage: " + SetSyntax + ".";
                if (
                    args.Length != 5
                    || !int.TryParse(
                        args[4],
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out int value
                    )
                    || value > 100
                )
                    return ConsoleLine.Error(usage);

                string target = args[3].ToLowerInvariant();
                bool all = target == "all";
                bool hunger = all || target == "hunger";
                bool sleep = all || target == "sleep";
                bool thirst = all || target == "thirst";
                if (!hunger && !sleep && !thirst)
                    return ConsoleLine.Error(usage);
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before setting player needs.");

                world.SetNeeds(
                    hunger: hunger ? value : (int?)null,
                    sleep: sleep ? value : (int?)null,
                    thirst: thirst ? value : (int?)null
                );
                return $"Set {(all ? "all needs" : target)} to {value}%.";
            }

            private static ConsoleLine SetDecay(string[] args, IGameWorld world)
            {
                const string usage = "Usage: " + Decay + ".";
                if (args.Length != 5)
                    return ConsoleLine.Error(usage);
                bool enabled = args[4].Equals("on", StringComparison.OrdinalIgnoreCase);
                if (!enabled && !args[4].Equals("off", StringComparison.OrdinalIgnoreCase))
                    return ConsoleLine.Error(usage);
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before changing needs decay.");
                if (!world.TrySetNeedsDecay(enabled))
                    return ConsoleLine.Error("Player needs are unavailable.");
                return enabled
                    ? "Needs decay enabled."
                    : "All needs updates paused, including sleep recovery and eating cooldown.";
            }

            public static ConsoleLine SetWalkSpeed(string[] args, IGameWorld world)
            {
                if (args.Length != 4 || !Movement.TryNumber(args[3], out float speed) || speed <= 0)
                    return ConsoleLine.Error("Usage: " + WalkSpeed + ". Enter a positive number.");
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before changing walking speed.");
                if (!world.TrySetWalkSpeed(speed))
                    return ConsoleLine.Error("Walking speed is unavailable.");
                return FormattableString.Invariant($"Set walking speed to {speed}x.");
            }
        }
    }
}
