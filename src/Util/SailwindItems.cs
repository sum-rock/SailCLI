// Resolves held items through the active pointer and spawns saveable items in front of it.
using SailCLI.Player;
using UnityEngine;

namespace SailCLI.Util
{
    internal sealed partial class SailwindWorld
    {
        private static GoPointer PlayerPointer()
        {
            var mouse = MouseButtonPointer.instance;
            if (mouse && mouse.linkedPointer && mouse.linkedPointer.isActiveAndEnabled)
                return mouse.linkedPointer;
            return Refs.ovrCameraRig ? Refs.ovrCameraRig.GetComponentInChildren<GoPointer>() : null;
        }

        private static ShipItem HeldShipItem()
        {
            var pointer = PlayerPointer();
            var held = pointer ? pointer.GetHeldItem() : null;
            return held ? held.GetComponent<ShipItem>() : null;
        }

        public ConsoleLine GetHeldWeight()
        {
            var item = HeldShipItem();
            if (!item)
                return ConsoleLine.Error("Hold an item to weigh it.");
            var body = item.itemRigidbodyC ? item.itemRigidbodyC.GetBody() : null;
            if (!body)
                return ConsoleLine.Error("Held item weight is unavailable.");
            // ItemRigidbody.UpdateMass already accounts for both sealed and loose cargo.
            bool crate = item is ShipItemCrate || item.GetComponent<CrateInventory>();
            return PlayerCommand.HeldItem.DescribeWeight(
                loaded: body.mass,
                empty: crate ? (float?)item.mass : null
            );
        }

        public ConsoleLine PrepareFood(bool smoke)
        {
            var item = HeldShipItem();
            var food = item ? item.GetComponent<ShipItemFood>() : null;
            var cooker = food ? food.GetComponent<CookableFood>() : null;
            if (!cooker)
                return ConsoleLine.Error("Hold a cookable food item.");
            if (smoke)
            {
                var state = food.GetComponent<FoodState>();
                if (!state)
                    return ConsoleLine.Error("This food cannot be smoked.");
                state.AddSmoked(1f);
            }
            else
                food.amount = 1.2f;
            cooker.UpdateMaterial();
            return smoke ? "Smoked the held food." : "Cooked the held food.";
        }

        public ConsoleLine SpawnItem(int index)
        {
            var directory = PrefabsDirectory.instance ? PrefabsDirectory.instance.directory : null;
            if (!SaveLoadManager.instance || directory == null)
                return ConsoleLine.Error("The item directory is unavailable.");
            if (index < 0 || index >= directory.Length || !directory[index])
                return ConsoleLine.Error($"Unknown item ID {index}.");
            var prefab = directory[index];
            if (!prefab.GetComponent<ShipItem>() || !prefab.GetComponent<SaveablePrefab>())
                return ConsoleLine.Error($"Item {index} is not a saveable ship item.");
            var pointer = PlayerPointer();
            if (
                !pointer
                || !FloatingOriginManager.instance
                || GameState.waitingForShift
                || FloatingOriginManager.ShiftingThisFrame
            )
                return ConsoleLine.Error("Cannot spawn an item at the crosshair right now.");
            var aim = pointer.transform;
            // Spawn as a world item. Shop callbacks can depend on delayed OnLoad initialization.
            var spawned = Object.Instantiate(
                prefab,
                aim.position + aim.forward,
                aim.rotation,
                FloatingOriginManager.instance.transform
            );
            spawned.GetComponent<ShipItem>().sold = true;
            var good = spawned.GetComponent<Good>();
            if (good)
                good.RegisterAsMissionless();
            spawned.GetComponent<SaveablePrefab>().RegisterToSave();
            return $"Spawned {prefab.name} (item {index}).";
        }
    }
}
