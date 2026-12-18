// Lists boats, islands and shipyards from the live world.
using System.Collections.Generic;
using SailCLI.Util;
using UnityEngine;

namespace SailCLI.World
{
    internal static partial class WorldCommand
    {
        private static class ListCommand
        {
            public const string Usage = "Usage: world list <boats|islands|shipyards>";

            public static void Execute(string[] args, List<ConsoleLine> output)
            {
                string subject = args.Length == 3 ? args[2].ToLowerInvariant() : "";
                if (subject != "boats" && subject != "islands" && subject != "shipyards")
                {
                    output.Add(Usage);
                    return;
                }
                if (!GameState.playing || GameState.currentlyLoading)
                {
                    output.Add($"Load a world before listing {subject}.");
                    return;
                }

                var rows = new SortedList<int, ConsoleLine>();
                var heading = new ConsoleLine(text: "Index", name: "Name", isHeader: true);
                switch (subject)
                {
                    case "boats":
                        if (!SaveLoadManager.instance)
                        {
                            output.Add("Load a world before listing boats.");
                            return;
                        }
                        foreach (var obj in SaveLoadManager.instance.GetCurrentObjects())
                        {
                            if (obj && obj.GetComponent<BoatRefs>())
                                rows.Add(
                                    obj.sceneIndex,
                                    new ConsoleLine(text: obj.sceneIndex.ToString(), name: obj.name)
                                );
                        }
                        break;
                    case "islands":
                        IslandList.Append(
                            world: new SailwindWorld(),
                            shipyards: ShipyardIndex.Snapshot(),
                            output: output
                        );
                        return;
                    case "shipyards":
                        heading = new ConsoleLine(
                            text: "Instance ID",
                            name: "Name",
                            thirdColumn: "Loaded scene",
                            isHeader: true
                        );
                        foreach (var yard in Resources.FindObjectsOfTypeAll<Shipyard>())
                        {
                            if (yard && yard.gameObject.scene.isLoaded)
                            {
                                int id = yard.GetInstanceID();
                                rows.Add(
                                    id,
                                    new ConsoleLine(
                                        text: id.ToString(),
                                        name: yard.name,
                                        thirdColumn: yard.gameObject.scene.name
                                    )
                                );
                            }
                        }
                        break;
                }

                if (rows.Count == 0)
                {
                    output.Add(
                        subject == "shipyards"
                            ? "No shipyards in loaded scenes."
                            : $"No {subject} found."
                    );
                    return;
                }

                output.Add(heading);
                output.AddRange(rows.Values);
            }
        }
    }
}
