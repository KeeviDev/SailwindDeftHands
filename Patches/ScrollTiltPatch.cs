using DeftHands.Api;
using DeftHands.Configuration;
using DeftHands.Runtime;
using HarmonyLib;
using System;

namespace DeftHands.Patches
{
    /// <summary>
    /// Keeps the tilt the game's own scroll gives a held item within half a turn of upright
    /// (<see cref="HeldItemTilt.KeepWithinHalfTurn"/>).
    /// </summary>
    [HarmonyPatch(typeof(PickupableItem), nameof(PickupableItem.OnScroll))]
    public static class ScrollTiltPatch
    {
        /// <summary>Records the item's heldRotationOffset before the scroll.</summary>
        public static void Prefix(PickupableItem __instance, out float __state)
        {
            __state = __instance.heldRotationOffset;
        }

        /// <summary>
        /// Keeps the item's tilt within half a turn of upright when the scroll changed its heldRotationOffset, unless
        /// the item's rules leave its pose to it.
        /// </summary>
        public static void Postfix(PickupableItem __instance, float __state)
        {
            if (__instance.heldRotationOffset == __state || !FeatureGuard.IsRunning(FeatureGuard.Core))
                return;

            try
            {
                if (!ItemRuleBook.Says(__instance, rules => rules.OwnsPose))
                    HeldItemTilt.KeepWithinHalfTurn(__instance);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.Core, error);
            }
        }
    }
}
