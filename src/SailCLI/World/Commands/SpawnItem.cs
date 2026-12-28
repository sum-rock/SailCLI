// Validates a numeric prefab ID before requesting an item at the crosshair.
using System;
using SailCLI.Util;

namespace SailCLI.World
{
    internal static partial class WorldCommand
    {
        internal static class SpawnItem
        {
            public const string Syntax = "world spawn item <item id>";

            public static ConsoleLine Execute(string[] args, IGameWorld world)
            {
                if (
                    args.Length != 4
                    || !args[2].Equals("item", StringComparison.OrdinalIgnoreCase)
                    || !Movement.TryIndex(args[3], out int index)
                )
                    return ConsoleLine.Error("Usage: " + Syntax + ".");
                if (!world.IsLoaded)
                    return ConsoleLine.Error("Load a world before spawning an item.");
                return world.SpawnItem(index);
            }
        }
    }
}
