// Reads and adjusts a selected boat's hull, bilge and ownership.
using System;
using SailCLI.Util;

namespace SailCLI.Boat
{
    internal interface IBoatCondition
    {
        string Label { get; }
        bool HasDamageModel { get; }
        bool Sunk { get; }
        float Damage { get; set; }
        float Water { get; set; }
        float Capacity { get; }
        bool TrySetOwned(bool owned);
    }

    internal static partial class BoatCommand
    {
        private static class Condition
        {
            public const string Get = "boat get <damage|water> [boat]";
            public const string Damage = "boat set damage [boat] <0-100>";
            public const string Water = "boat set water [boat] <amount>";
            public const string Owned = "boat set owned [boat] <true|false>";

            public static ConsoleLine Execute(string[] args, IGameWorld world)
            {
                bool reading = args[1].Equals("get", StringComparison.OrdinalIgnoreCase);
                string field = args.Length > 2 ? args[2].ToLowerInvariant() : "";
                if (field != "damage" && field != "water" && (reading || field != "owned"))
                    return ConsoleLine.Error(
                        reading
                            ? "Usage: " + Get + "."
                            : "Usage: boat set <damage|water|owned|drive>. See help."
                    );

                string syntax =
                    reading ? Get
                    : field == "damage" ? Damage
                    : field == "water" ? Water
                    : Owned;
                string usage = "Usage: " + syntax + ".";
                int required = reading ? 3 : 4;
                int? id = null;
                if (args.Length == required + 1)
                {
                    if (!Movement.TryBoatId(world, args[3], out int index))
                        return ConsoleLine.Error(
                            usage + " Use a unique boat name or ID. See world list boats."
                        );
                    id = index;
                }
                else if (args.Length != required)
                    return ConsoleLine.Error(usage);
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before checking boat condition.");
                string error = world.FindCondition(id, out var boat);
                if (error != null)
                    return ConsoleLine.Error(error);

                string value = reading ? null : args[args.Length - 1];
                if (field == "owned")
                {
                    if (!bool.TryParse(value, out bool owned))
                        return ConsoleLine.Error(usage);
                    if (!boat.TrySetOwned(owned))
                        return ConsoleLine.Error($"Cannot change ownership of {boat.Label}.");
                    return owned
                        ? $"{boat.Label} is now owned."
                        : $"{boat.Label} is now unowned. Its saved state may reset on reload.";
                }
                if (!boat.HasDamageModel)
                    return ConsoleLine.Error($"Hull and bilge data unavailable for {boat.Label}.");
                if (field == "damage")
                {
                    if (!reading)
                    {
                        if (
                            !Movement.TryNumber(value, out float percent)
                            || percent < 0
                            || percent > 100
                        )
                            return ConsoleLine.Error(usage);
                        boat.Damage = percent / 100f;
                    }
                    return FormattableString.Invariant(
                        $"{boat.Label} damage: {boat.Damage * 100:0.##}%."
                    );
                }
                return Bilge(boat, value);
            }

            private static ConsoleLine Bilge(IBoatCondition boat, string value)
            {
                float capacity = boat.Capacity;
                if (!(capacity > 0 && capacity < float.PositiveInfinity))
                    return ConsoleLine.Error($"Bilge capacity unavailable for {boat.Label}.");
                if (value != null)
                {
                    if (boat.Sunk)
                        return ConsoleLine.Error(
                            "Recover the sunk boat before changing bilge water."
                        );
                    bool percent = value.EndsWith("%", StringComparison.Ordinal);
                    string number = percent ? value.Substring(0, value.Length - 1) : value;
                    if (!Movement.TryNumber(number, out float amount) || amount < 0)
                        return ConsoleLine.Error(
                            "Usage: " + Water + ". Use units or a percentage."
                        );
                    float limit = percent ? 100 : capacity;
                    if (amount > limit)
                        return ConsoleLine.Error($"Water cannot exceed {capacity} units or 100%.");
                    boat.Water = amount / limit;
                }
                string warning = boat.Water >= 1 ? " A full bilge can sink the boat." : "";
                return FormattableString.Invariant(
                    $"{boat.Label} water: {boat.Water * capacity:0.##} of {capacity:0.##} units ({boat.Water * 100:0.##}%).{warning}"
                );
            }
        }
    }
}
