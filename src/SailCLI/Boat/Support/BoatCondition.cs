// Connects hull and bilge fractions and the purchase sign to a live boat.
using System.Reflection;
using UnityEngine;

namespace SailCLI.Boat
{
    internal sealed class BoatCondition : IBoatCondition
    {
        private static readonly FieldInfo PurchaseUI = typeof(PurchasableBoat).GetField(
            "purchaseUI",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        private readonly BoatRefs boat;
        private readonly BoatDamage damage;

        public BoatCondition(BoatRefs boat)
        {
            this.boat = boat;
            damage = boat.GetComponent<BoatDamage>();
        }

        public string Label => boat.name;
        public bool HasDamageModel => damage;
        public bool Sunk => damage.sunk;
        public float Damage
        {
            get => damage.hullDamage;
            set => damage.hullDamage = value;
        }
        public float Water
        {
            get => damage.waterLevel;
            set => damage.waterLevel = value;
        }
        public float Capacity => damage.waterUnitsCapacity;

        public bool TrySetOwned(bool owned)
        {
            var purchase = boat.GetComponent<PurchasableBoat>();
            var saved = boat.GetComponent<SaveableObject>();
            if (!purchase || purchase.isHouse || !saved)
                return false;

            // Recovery retains the last owned boat across several physics steps.
            if (GameState.recovering)
                return false;
            if (owned)
            {
                // LoadAsPurchased hides a registered sign. Boats without one still need the flag.
                saved.extraSetting = true;
                purchase.LoadAsPurchased();
            }
            else
            {
                saved.extraSetting = false;
                // Sailwind has no corresponding method for putting the sign back.
                if (PurchaseUI?.GetValue(purchase) is GameObject sign && sign)
                    sign.SetActive(true);
            }
            if (!owned && GameState.lastOwnedBoat == boat.transform)
                GameState.lastOwnedBoat = null;
            if (owned && GameState.lastBoat == boat.transform)
                GameState.lastOwnedBoat = boat.transform;
            return true;
        }
    }
}
