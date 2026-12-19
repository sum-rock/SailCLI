// Validates export selectors before accessing the filesystem.
using SailCLI.Util;

namespace SailCLI.World
{
    internal static partial class WorldCommand
    {
        private static class ExportData
        {
            public static ConsoleLine Execute(string[] args, IGameWorld world, string kind)
            {
                if (kind == "parts" && args.Length > 3)
                {
                    if (args.Length != 4 || !Movement.TryIndex(args[3], out int id))
                        return ConsoleLine.Error(
                            "Usage: world export parts [boat id]. Use a numeric ID from world list boats."
                        );
                    return world.Export(kind, id);
                }
                if (args.Length == 3)
                {
                    switch (kind)
                    {
                        case "boats":
                        case "islands":
                        case "objects":
                        case "items":
                        case "food":
                        case "parts":
                            return world.Export(kind, null);
                    }
                }
                return ConsoleLine.Error(
                    "Usage: world export <boats|islands|objects|items|food|parts [boat id]>."
                );
            }
        }
    }
}
