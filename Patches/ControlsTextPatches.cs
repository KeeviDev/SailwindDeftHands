using DeftHands.Api;
using DeftHands.Configuration;
using DeftHands.Runtime;
using HarmonyLib;
using System;
using UnityEngine;

namespace DeftHands.Patches
{
    /// <summary>
    /// Adds Deft Hands' lines to the controls text the game shows for the held item or the item looked at.
    /// </summary>
    [HarmonyPatch]
    public static class ControlsTextPatches
    {
        /// <summary>
        /// Hides the keys of <see cref="ModifierClickLine"/>, then adds the compass course line and
        /// <see cref="RotationControlsHint"/> above the held item's controls text unless the item's rules turn its
        /// hints off, or clears the whole text while the held item is closer than its initial hold distance or a pull
        /// is taking it there.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(LookUI), nameof(LookUI.ShowHoldText))]
        private static void AfterShowHoldText(LookUI __instance, PickupableItem item, TextMesh ___controlsText)
        {
            if (!FeatureGuard.IsRunning(FeatureGuard.ControlsHints))
                return;

            try
            {
                ModifierClickLine.Hide(__instance);
                if (CloseUpHold.IsCloserThanInitialDistance(item))
                {
                    __instance.ClearText();
                    return;
                }

                if (!ItemRuleBook.Allows(item, rules => rules.ControlsHints))
                    return;

                CompassCourseHint.AddToHoldText(__instance, ___controlsText, item);
                RotationControlsHint.AddTo(___controlsText, item);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.ControlsHints, error);
            }
        }

        /// <summary>
        /// Clears the controls text before the game writes it for the surface looked at, while the held item is being
        /// placed on that surface.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        [HarmonyPatch(typeof(LookUI), nameof(LookUI.ShowLookText))]
        private static void BeforeShowLookText(TextMesh ___controlsText, GoPointer ___pointer)
        {
            if (!FeatureGuard.IsRunning(FeatureGuard.ControlsHints))
                return;

            try
            {
                if (___controlsText != null
                    && ___pointer != null
                    && FurniturePlacement.IsPlacing(___pointer.GetHeldItem()))
                    ___controlsText.text = "";
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.ControlsHints, error);
            }
        }

        /// <summary>
        /// Matches the controls text of the item looked at to the held tool through <see cref="ToolControlsHint"/>,
        /// then, unless the rules of the held item or the item looked at turn their hints off, adds the compass course
        /// line, the line for picking an item up as it hangs, the line for placing the held item with the rotation
        /// modifier key held (<see cref="ModifierPlaceHint"/>), and <see cref="RotationControlsHint"/> for a held item
        /// placed on the surface looked at.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(LookUI), nameof(LookUI.ShowLookText))]
        private static void AfterShowLookText(
            LookUI __instance,
            GoPointerButton button,
            TextMesh ___controlsText,
            GoPointer ___pointer)
        {
            if (!FeatureGuard.IsRunning(FeatureGuard.ControlsHints))
                return;

            try
            {
                ToolControlsHint.MatchLookText(__instance, ___controlsText, ___pointer, button);
                PickupableItem heldItem = ___pointer != null ? ___pointer.GetHeldItem() : null;
                if (!ItemRuleBook.Allows(heldItem, rules => rules.ControlsHints)
                    || !ItemRuleBook.Allows(button as PickupableItem, rules => rules.ControlsHints))
                    return;

                CompassCourseHint.AddToLookText(__instance, ___controlsText, button);
                HungPickupHint.AddToLookText(__instance, ___controlsText, ___pointer, button);
                ModifierPlaceHint.AddToLookText(__instance, ___controlsText, ___pointer);
                if (___pointer != null)
                    RotationControlsHint.AddOnSurfaceTo(___controlsText, ___pointer.GetHeldItem());
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.ControlsHints, error);
            }
        }

        /// <summary>
        /// Hides the keys of <see cref="ModifierClickLine"/> along with the game's own key icons.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(LookUI), "HideIcons")]
        private static void AfterHideIcons(LookUI __instance)
        {
            if (!FeatureGuard.IsRunning(FeatureGuard.ControlsHints))
                return;

            try
            {
                ModifierClickLine.Hide(__instance);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.ControlsHints, error);
            }
        }
    }
}
