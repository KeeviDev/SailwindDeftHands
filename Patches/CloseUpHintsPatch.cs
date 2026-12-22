using DeftHands.Configuration;
using DeftHands.Runtime;
using HarmonyLib;
using System;
using UnityEngine;

namespace DeftHands.Patches
{
    /// <summary>
    /// Hides the hints of the item looked at while the player is close to them.
    /// </summary>
    [HarmonyPatch(typeof(LookUI), nameof(LookUI.ShowLookText))]
    internal static class CloseUpHintsPatch
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        [HarmonyAfter("com.dizzy.sailwind.nudge")]
        private static void Postfix(
            LookUI __instance,
            GoPointerButton button,
            TextMesh ___controlsText,
            GoPointer ___pointer)
        {
            if (!FeatureGuard.IsRunning(FeatureGuard.ControlsHints))
                return;

            try
            {
                CloseUpLook.HideCloseHints(__instance, ___controlsText, ___pointer, button);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.ControlsHints, error);
            }
        }
    }
}
