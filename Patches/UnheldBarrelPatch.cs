using DeftHands.Configuration;
using HarmonyLib;

namespace DeftHands.Patches
{
    /// <summary>
    /// Keeps a barrel a big item when it is right-clicked while nobody holds it, as when it is loaded into the cart.
    /// </summary>
    [HarmonyPatch(typeof(ShipItemBottle), nameof(ShipItemBottle.OnAltHeld))]
    public static class UnheldBarrelPatch
    {
        /// <summary>Records whether the bottle is a big item that nobody holds.</summary>
        public static void Prefix(ShipItemBottle __instance, out bool __state)
        {
            __state = __instance.big && __instance.held == null;
        }

        /// <summary>Makes a bottle that nobody held a big item again when the call made it small.</summary>
        public static void Postfix(ShipItemBottle __instance, bool __state)
        {
            if (__state && !__instance.big && FeatureGuard.IsRunning(FeatureGuard.Core))
                __instance.big = true;
        }
    }
}
