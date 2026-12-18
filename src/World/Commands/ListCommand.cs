// Lists boats and islands from the live world.
using System.Collections.Generic;
using SailCLI.Util;

namespace SailCLI.World
{
    internal static partial class WorldCommand
    {
        private static class ListCommand
        {
            public const string Usage = "Usage: world list <boats|islands>";

            public static void Execute(string[] args, List<ConsoleLine> output)
            {
                string subject = args.Length == 3 ? args[2].ToLowerInvariant() : "";
                if (subject != "boats" && subject != "islands")
                {
                    output.Add(ConsoleLine.Error(Usage));
                    return;
                }
                if (!GameState.playing || GameState.currentlyLoading)
                {
                    output.Add(ConsoleLine.Error($"Load a world before listing {subject}."));
                    return;
                }

                if (subject == "islands")
                {
                    IslandList.Append(
                        world: new SailwindWorld(),
                        shipyards: ShipyardIndex.Snapshot(),
                        output: output
                    );
                    return;
                }

                if (!SaveLoadManager.instance)
                {
                    output.Add(ConsoleLine.Error("Load a world before listing boats."));
                    return;
                }

                var rows = new SortedList<int, ConsoleLine>();
                foreach (var obj in SaveLoadManager.instance.GetCurrentObjects())
                {
                    if (obj && obj.GetComponent<BoatRefs>())
                        rows.Add(
                            obj.sceneIndex,
                            new ConsoleLine(text: obj.sceneIndex.ToString(), name: obj.name)
                        );
                }

                if (rows.Count == 0)
                {
                    output.Add("No boats found.");
                    return;
                }

                output.Add(new ConsoleLine(text: "Index", name: "Name", isHeader: true));
                output.AddRange(rows.Values);
            }
        }
    }
}
