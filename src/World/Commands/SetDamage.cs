// Enables or suppresses collision damage and daily wear across all boats.
using System;
using SailCLI.Util;

namespace SailCLI.World
{
    internal static partial class WorldCommand
    {
        internal static class SetDamage
        {
            public const string Syntax = "world set damage <on|off>";

            public static ConsoleLine Execute(string[] args, IGameWorld world)
            {
                if (args.Length != 4)
                    return ConsoleLine.Error("Usage: " + Syntax + ".");
                bool enabled = args[3].Equals("on", StringComparison.OrdinalIgnoreCase);
                if (!enabled && !args[3].Equals("off", StringComparison.OrdinalIgnoreCase))
                    return ConsoleLine.Error("Usage: " + Syntax + ".");
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before changing boat damage.");
                if (!world.TrySetDamageEnabled(enabled))
                    return ConsoleLine.Error("Could not change global boat damage.");
                return enabled
                    ? "Impact damage and daily wear enabled."
                    : "Impact damage and daily wear disabled.";
            }
        }
    }
}
