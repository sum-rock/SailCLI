// Lists world objects using Sailwind's registries and loaded Unity scenes.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SailCLI
{
    internal static class WorldCommands
    {
        public static void Execute(string[] args, List<ConsoleLine> output)
        {
            string subject = args.Length >= 3 ? args[2].ToLowerInvariant() : "";
            if (
                args.Length != 3
                || (subject != "boats" && subject != "islands" && subject != "shipyards")
                || !args[1].Equals("list", StringComparison.OrdinalIgnoreCase)
            )
            {
                output.Add("Usage: world list <boats|islands|shipyards>");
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
                    var islands = Refs.islands;
                    if (islands != null)
                    {
                        for (int index = 0; index < islands.Length; index++)
                        {
                            if (islands[index])
                                rows.Add(
                                    index,
                                    new ConsoleLine(
                                        text: index.ToString(),
                                        name: islands[index].name
                                    )
                                );
                        }
                    }
                    break;
                case "shipyards":
                    heading = new ConsoleLine(
                        text: "Instance ID",
                        name: "Name",
                        scene: "Loaded scene",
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
                                    scene: yard.gameObject.scene.name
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
