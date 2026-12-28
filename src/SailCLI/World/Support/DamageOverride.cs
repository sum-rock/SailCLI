// Suppresses only hull impacts and daily wear while the session override is active.
using System;
using HarmonyLib;
using UnityEngine;

namespace SailCLI.World
{
    [HarmonyPatch(typeof(BoatDamage))]
    internal static class DamageOverride
    {
        private static bool installed;
        private static bool enabled = true;

        public static bool TrySet(bool allowDamage)
        {
            if (!allowDamage && !installed)
            {
                try
                {
                    var harmony = new Harmony(PluginInfo.Guid + ".damage");
                    harmony.PatchAll(typeof(DamageOverride));
                    installed = true;
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    return false;
                }
            }
            enabled = allowDamage;
            return true;
        }

        public static void Reset() => enabled = true;

        [HarmonyPrefix]
        [HarmonyPatch(nameof(BoatDamage.Impact))]
        private static bool AllowImpact() => enabled;

        [HarmonyPrefix]
        [HarmonyPatch(nameof(BoatDamage.DailyDamage))]
        private static bool AllowWear() => enabled;
    }
}
