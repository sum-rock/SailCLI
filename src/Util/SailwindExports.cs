// Builds CSV rows from live objects, island registrations and prefab metadata.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SailCLI.Util
{
    internal sealed partial class SailwindWorld
    {
        public ConsoleLine Export(string kind, int? boatId)
        {
            if (boatId.HasValue)
            {
                string error = FindBoat(boatId.Value, out _);
                if (error != null)
                    return ConsoleLine.Error(error);
            }
            IEnumerable<object[]> rows;
            switch (kind)
            {
                case "boats":
                    rows = BoatRows();
                    break;
                case "parts":
                    rows = PartRows(boatId);
                    break;
                case "objects":
                    rows = ObjectRows();
                    break;
                case "islands":
                    rows = IslandRows();
                    break;
                case "goods":
                case "ports":
                case "sails":
                case "regions":
                    rows = CsvFile.CatalogRows(kind, Catalog(kind));
                    break;
                case "items":
                case "food":
                    rows = ItemRows(kind == "food");
                    break;
                default:
                    return ConsoleLine.Error("Unknown export.");
            }
            try
            {
                string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (string.IsNullOrEmpty(documents))
                    return ConsoleLine.Error("Documents folder unavailable.");
                string path = CsvFile.Write(Path.Combine(documents, "SailCLI"), kind, rows);
                return $"Exported to {path}";
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return ConsoleLine.Error($"Export failed: {e.Message}");
            }
        }

        private IEnumerable<object[]> ObjectRows()
        {
            yield return new object[] { "id", "name", "x", "y", "z" };
            foreach (var row in Catalog("objects"))
            {
                var p = SceneObject(row.Id).transform.position;
                yield return new object[] { row.Id, row.Name, p.x, p.y, p.z };
            }
        }

        private IEnumerable<object[]> BoatRows()
        {
            yield return new object[]
            {
                "id",
                "name",
                "price",
                "mass",
                "durability_days",
                "water_capacity",
                "intake_rate",
                "drain_rate",
                "impact_multiplier",
                "minimum_impact_velocity",
            };
            foreach (var row in Boats())
            {
                var obj = SceneObject(row.Id);
                var damage = obj.GetComponent<BoatDamage>();
                yield return new object[]
                {
                    row.Id,
                    row.Name,
                    obj.GetComponent<PurchasableBoat>()?.price,
                    obj.GetComponent<Rigidbody>()?.mass,
                    damage?.durabilityDays,
                    damage?.waterUnitsCapacity,
                    damage?.waterIntakeRate,
                    damage?.waterDrainRate,
                    damage?.impactDamageMult,
                    damage?.minimumImpactVelocity,
                };
            }
        }

        private IEnumerable<object[]> PartRows(int? boatId)
        {
            yield return new object[]
            {
                "boat_id",
                "boat",
                "part_id",
                "category",
                "option_id",
                "option",
                "installed",
                "price",
                "install_cost",
                "mass",
                "can_install",
            };
            foreach (var row in Boats())
            {
                if (boatId.HasValue && row.Id != boatId.Value)
                    continue;
                var parts = SceneObject(row.Id).GetComponent<BoatCustomParts>()?.availableParts;
                if (parts == null)
                    continue;
                for (int i = 0; i < parts.Count; i++)
                {
                    var part = parts[i];
                    if (part?.partOptions == null)
                        continue;
                    for (int j = 0; j < part.partOptions.Count; j++)
                    {
                        var option = part.partOptions[j];
                        if (option)
                            yield return new object[]
                            {
                                row.Id,
                                row.Name,
                                i,
                                part.category,
                                j,
                                option.optionName,
                                part.activeOption == j,
                                option.basePrice,
                                option.installCost,
                                option.mass,
                                option.canInstall,
                            };
                    }
                }
            }
        }

        private IEnumerable<object[]> IslandRows()
        {
            yield return new object[]
            {
                "id",
                "name",
                "latitude",
                "longitude",
                "trade_office",
                "shipyard",
                "port_ids",
            };
            var shipyards = ShipyardIndex.Snapshot();
            for (int i = 0; i < IslandCount; i++)
            {
                var island = Refs.islands[i];
                if (!island)
                    continue;
                var horizon = island.GetComponent<IslandHorizon>();
                var center = horizon && horizon.overrideCenter ? horizon.overrideCenter : island;
                var coords = FloatingOriginManager.instance.GetGlobeCoords(center);
                var ports = new List<int>();
                bool hasOffice = false;
                foreach (var port in IslandPorts(horizon))
                {
                    ports.Add(port.portIndex);
                    if (port.GetComponent<IslandMissionOffice>())
                        hasOffice = true;
                }
                yield return new object[]
                {
                    i,
                    IslandName(i),
                    coords.z,
                    coords.x,
                    hasOffice,
                    shipyards.TryGetValue(i, out bool yard) ? yard : (bool?)null,
                    string.Join(" ", ports),
                };
            }
        }

        private IEnumerable<object[]> ItemRows(bool foodOnly)
        {
            yield return foodOnly
                ? new object[]
                {
                    "id",
                    "name",
                    "prefab",
                    "mass",
                    "value",
                    "energy_per_bite",
                    "protein",
                    "vitamins",
                    "slices",
                    "spoil_duration",
                }
                : new object[] { "id", "name", "prefab", "mass", "value", "category", "buoyancy" };
            foreach (var row in Catalog("items"))
            {
                var item = PrefabsDirectory.instance.directory[row.Id].GetComponent<ShipItem>();
                if (!foodOnly)
                {
                    yield return new object[]
                    {
                        row.Id,
                        row.Name,
                        row.Internal,
                        item.mass,
                        item.value,
                        item.category,
                        item.buoyancy,
                    };
                    continue;
                }
                var food = item as ShipItemFood;
                if (!food)
                    continue;
                var state = food.GetComponent<FoodState>();
                yield return new object[]
                {
                    row.Id,
                    row.Name,
                    row.Internal,
                    item.mass,
                    item.value,
                    food.GetEnergyPerBite(),
                    food.GetProtein(),
                    food.GetVitamins(),
                    state?.slicesCount,
                    state?.spoilDuration,
                };
            }
        }
    }
}
