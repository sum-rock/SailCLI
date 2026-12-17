// Lists world objects using Sailwind's registries and loaded Unity scenes.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SailCLI
{
    internal static class WorldCommands
    {
        // Reserve room for the command echo, column headings and page hint.
        private const int RowsPerPage = ConsoleSession.OutputLines - 3;

        public static void Execute(string[] args, Queue<string> output)
        {
            int page = 1;
            string subject = args.Length >= 3 ? args[2].ToLowerInvariant() : "";
            if (
                args.Length < 3
                || args.Length > 4
                || (subject != "boats" && subject != "islands" && subject != "shipyards")
                || !args[1].Equals("list", StringComparison.OrdinalIgnoreCase)
                || (args.Length == 4 && (!int.TryParse(args[3], out page) || page < 1))
            )
            {
                output.Enqueue("Usage: world list <boats|islands|shipyards> [page]");
                return;
            }

            if (!GameState.playing || GameState.currentlyLoading)
            {
                output.Enqueue($"Load a world before listing {subject}.");
                return;
            }

            var rows = new SortedList<int, string>();
            string heading = "Index    Name";
            switch (subject)
            {
                case "boats":
                    if (!SaveLoadManager.instance)
                    {
                        output.Enqueue("Load a world before listing boats.");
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
                output.Enqueue(
                    subject == "shipyards"
                        ? "No shipyards in loaded scenes."
                        : $"No {subject} found."
                );
                return;
            }

            int pages = (rows.Count + RowsPerPage - 1) / RowsPerPage;
            if (page > pages)
            {
                output.Enqueue($"Choose a page from 1 to {pages}.");
                return;
            }

            output.Enqueue(heading);
            int start = (page - 1) * RowsPerPage;
            for (int i = start; i < Math.Min(start + RowsPerPage, rows.Count); i++)
                output.Enqueue($"[{rows.Keys[i]}]    {rows.Values[i]}");
            if (pages > 1)
            {
                string next = page < pages ? $"    Next: world list {subject} {page + 1}" : "";
                output.Enqueue($"Page {page}/{pages}{next}");
            }
        }
    }
}
