using DeftHands.Api;
using DeftHands.Configuration;
using DeftHands.Runtime;
using HarmonyLib;
using System;

namespace DeftHands.Patches
{
    /// <summary>
    /// Moves the tilt the game's own scroll gives a held item to a level axis
    /// (<see cref="GameRotation.TryMoveTiltToLevel"/>), or else keeps it within half a turn of upright
    /// (<see cref="HeldItemTilt.KeepWithinHalfTurn"/>). The tilt of an item held like a big item makes it
    /// forget its rotation on the last surface for items (<see cref="GameRotation.ForgetSurfaceRotation"/>).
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
        /// Levels or limits the item's tilt when the scroll changed its heldRotationOffset, unless the item's rules
        /// leave its pose to it.
        /// </summary>
        /// <param name="__runOriginal">Whether the game's own scroll behaviour ran, so the change is its tilt.</param>
        public static void Postfix(PickupableItem __instance, float __state, bool __runOriginal)
        {
            if (__instance.heldRotationOffset == __state || !FeatureGuard.IsRunning(FeatureGuard.Core))
                return;

            try
            {
                if (__runOriginal)
                {
                    GameRotation.ForgetSurfaceRotation(__instance);
                    if (MovesTiltToLevel(__instance, __state))
                        return;
                }

                if (!ItemRuleBook.Says(__instance, rules => rules.OwnsPose))
                    HeldItemTilt.KeepWithinHalfTurn(__instance);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.Core, error);
            }
        }

        /// <summary>
        /// Moves the tilt the scroll gave <paramref name="item"/> to a level axis, and returns whether it did
        /// (<see cref="GameRotation.TryMoveTiltToLevel"/>); false after an error, with the game's own tilt kept.
        /// </summary>
        private static bool MovesTiltToLevel(PickupableItem item, float offsetBefore)
        {
            float offsetAfter = item.heldRotationOffset;
            try
            {
                return GameRotation.TryMoveTiltToLevel(item, offsetBefore);
            }
            catch (Exception error)
            {
                item.heldRotationOffset = offsetAfter;
                FeatureGuard.ReportError(ModConfig.KeepLegacyRotationLevel, error);
                return false;
            }
        }
    }
}
