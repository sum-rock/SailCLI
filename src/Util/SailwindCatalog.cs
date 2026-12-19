// Reads Sailwind's live registries and translates trade good IDs to prefab IDs.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SailCLI.Util
{
    internal sealed partial class SailwindWorld
    {
        public (float Local, float Global)? Clock =>
            Sun.sun ? (Sun.sun.localTime, Sun.sun.globalTime) : ((float, float)?)null;
        public float? DefaultDayRate => WorldRates.Baseline;

        public bool SetDayRate(float? rate) => WorldRates.SetDayRate(rate);

        public bool SetGameSpeed(float speed) => WorldRates.SetGameSpeed(speed);

        public bool SetWindSpeed(float knots) => WorldRates.SetWindSpeed(knots);

        public IReadOnlyDictionary<int, bool> Shipyards => ShipyardIndex.Snapshot();

        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        private static string RegionName(PortRegion region)
        {
            switch (region)
            {
                case PortRegion.alankh:
                    return "Al'Ankh";
                case PortRegion.emerald:
                    return "Emerald Archipelago";
                case PortRegion.medi:
                    return "Aestrin";
                default:
                    return region.ToString();
            }
        }

        public string CurrentRegion
        {
            get
            {
                var blender = RegionBlender.instance;
                var region = blender
                    ? typeof(RegionBlender)
                        .GetField("currentTargetRegion", PrivateInstance)
                        ?.GetValue(blender) as Region
                    : null;
                if (!region && blender)
                    region = blender.initialRegion;
                if (!region && Weather.instance)
                    region = Weather.instance.currentRegion;
                return region
                    ? $"Weather: {region.name}   Port region: {RegionName(region.portRegion)} ({(int)region.portRegion})"
                    : null;
            }
        }

        public IEnumerable<(int Id, string Name, string Internal)> Catalog(string kind)
        {
            switch (kind)
            {
                case "boats":
                    foreach (var boat in Boats())
                        yield return (boat.Id, boat.Name, null);
                    yield break;
                case "objects":
                    if (
                        SaveLoadManager.instance
                        && SaveLoadManager.instance.GetCurrentObjects() is SaveableObject[] objects
                    )
                        for (int i = 0; i < objects.Length; i++)
                            if (objects[i])
                                yield return (i, objects[i].gameObject.name, null);
                    yield break;
                case "ports":
                    if (Port.ports != null)
                        foreach (var port in Port.ports)
                            if (port)
                                yield return (
                                    port.portIndex,
                                    port.GetPortName() ?? port.name,
                                    null
                                );
                    yield break;
                case "regions":
                    foreach (PortRegion region in Enum.GetValues(typeof(PortRegion)))
                        if (region != PortRegion.none)
                            yield return ((int)region, RegionName(region), null);
                    yield break;
            }
            var directory = PrefabsDirectory.instance;
            if (!directory)
                yield break;
            var prefabs = kind == "sails" ? directory.sails : directory.directory;
            if (prefabs == null)
                yield break;
            bool goods = kind == "goods";
            int count = goods ? Refs.goodCount : prefabs.Length;
            for (int id = goods ? 1 : 0; id < count; id++)
            {
                int index = goods ? PrefabsDirectory.GoodToItemIndex(id) : id;
                if (index >= prefabs.Length || !prefabs[index])
                    continue;
                var prefab = prefabs[index];
                string display;
                if (kind == "sails")
                {
                    var sail = prefab.GetComponent<Sail>();
                    display = sail ? sail.sailName : null;
                }
                else
                {
                    var item = prefab.GetComponent<ShipItem>();
                    if (!item || (goods && !prefab.GetComponent<Good>()))
                        continue;
                    display = item.name;
                }
                yield return (
                    id,
                    string.IsNullOrWhiteSpace(display) ? prefab.name : display,
                    prefab.name
                );
            }
        }

        public IEnumerable<(int Id, string Name, int? Buy, int Sell)> Prices(bool byPort, int id)
        {
            if (
                !DebugMarketTracker.instance
                || !PrefabsDirectory.instance
                || PrefabsDirectory.instance.shipItems == null
                || Port.ports == null
            )
                yield break;
            foreach (var port in Port.ports)
            {
                if (!port || (byPort && port.portIndex != id))
                    continue;
                var market = port.GetComponent<IslandMarket>();
                if (!market || market.currentSupply == null)
                    continue;
                if (byPort)
                {
                    foreach (var good in Catalog("goods"))
                    {
                        if (good.Id < market.currentSupply.Length)
                            yield return Quote(market, good.Id, good.Id, good.Name);
                    }
                }
                else if (id < market.currentSupply.Length)
                    yield return Quote(market, id, port.portIndex, port.GetPortName());
            }
        }

        private static (int, string, int?, int) Quote(
            IslandMarket market,
            int good,
            int row,
            string name
        ) =>
            (
                row,
                name,
                market.HasGood(good) ? market.GetBuyPrice(good) : (int?)null,
                market.GetSellPrice(good)
            );

        public ConsoleLine RestockShops()
        {
            var itemField = typeof(ShopItemSpawner).GetField("item", PrivateInstance);
            var spawn = typeof(ShopItemSpawner).GetMethod("SpawnItem", PrivateInstance);
            if (
                itemField == null
                || spawn == null
                || !Refs.observerMirror
                || !Sun.sun
                || Sun.sun.initialTimescale <= 0
            )
                return ConsoleLine.Error("Shop restocking is unavailable.");
            var origin = Refs.observerMirror.transform.position;
            int count = 0;
            foreach (var shop in UnityEngine.Object.FindObjectsOfType<ShopItemSpawner>())
            {
                if (
                    !shop.isActiveAndEnabled
                    || !shop.itemPrefab
                    || !shop.itemPrefab.GetComponent<ShipItem>()
                )
                    continue;
                var offset = shop.transform.position - origin;
                offset.y = 0;
                if (Coordinates.Miles(offset.magnitude, Sun.sun.initialTimescale) > 28)
                    continue;
                var item = itemField.GetValue(shop) as ShipItem;
                if (item && !item.sold)
                    continue;
                spawn.Invoke(shop, null);
                count++;
            }
            return $"Restocked {count} shop slots within 28 miles.";
        }
    }
}
