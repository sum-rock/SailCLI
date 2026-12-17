// Lists world objects using Sailwind's registries and loaded Unity scenes.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SailCLI
{
    internal static class WorldCommands
    {
        public static void Execute(string[] args, List<string> output)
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

            var rows = new SortedList<int, string>();
            string heading = "Index    Name";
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
                            rows.Add(obj.sceneIndex, obj.name);
                    }
                    break;
                case "islands":
                    var islands = Refs.islands;
                    if (islands != null)
                    {
                        for (int index = 0; index < islands.Length; index++)
                        {
                            if (islands[index])
                                rows.Add(index, islands[index].name);
                        }
                    }
                    break;
                case "shipyards":
                    heading = "Instance ID    Name    (Loaded scene)";
                    foreach (var yard in Resources.FindObjectsOfTypeAll<Shipyard>())
                    {
                        if (yard && yard.gameObject.scene.isLoaded)
                            rows.Add(
                                yard.GetInstanceID(),
                                $"{yard.name}    ({yard.gameObject.scene.name})"
                            );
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
            foreach (var row in rows)
                output.Add($"[{row.Key}]    {row.Value}");
        }
    }
}
