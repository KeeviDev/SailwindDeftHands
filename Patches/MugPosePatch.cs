using DeftHands.Configuration;
using DeftHands.Runtime;
using HarmonyLib;
using System;
using UnityEngine;

namespace DeftHands.Patches
{
    /// <summary>
    /// Shows a mug or bucket in the hand in its <see cref="MugPose"/> instead of the pose its own per-frame code gives
    /// it.
    /// </summary>
    [HarmonyPatch(typeof(ShipItemBottle), nameof(ShipItemBottle.ExtraLateUpdate))]
    public static class MugPosePatch
    {
        /// <summary>
        /// Records the pose the bottle takes this frame, or null when it keeps the one its own code gives it.
        /// </summary>
        public static void Prefix(ShipItemBottle __instance, out Quaternion? __state)
        {
            __state = null;
            if (!FeatureGuard.IsRunning(FeatureGuard.Core))
                return;

            try
            {
                if (!MugPose.Shows(__instance))
                    return;

                __state = MugPose.GetPose(__instance);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.Core, error);
            }
        }

        public static void Postfix(ShipItemBottle __instance, Quaternion? __state)
        {
            if (__state.HasValue)
                __instance.transform.rotation = __state.Value;
        }
    }
}
