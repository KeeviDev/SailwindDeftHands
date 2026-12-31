using DeftHands.Configuration;
using DeftHands.Runtime;
using DeftHands.Utils;
using HarmonyLib;
using System;
using System.Reflection;
using UnityEngine;

namespace DeftHands.Patches
{
    /// <summary>
    /// Hides the controller button that resets the held item from the game while it does
    /// (<see cref="ControllerControls.TakesPress"/>), so that it doesn't also throw the item.
    /// </summary>
    [HarmonyPatch(typeof(GameInput))]
    internal static class ControllerResetButtonPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(GameInput.GetKeyDown))]
        private static void AfterGetKeyDown(InputName inputName, ref bool __result)
        {
            if (__result && IsTaken(inputName))
                __result = IsPressedOnKeyboard(inputName, Input.GetKeyDown);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(GameInput.GetKey))]
        private static void AfterGetKey(InputName inputName, ref bool __result)
        {
            if (__result && IsTaken(inputName))
                __result = IsPressedOnKeyboard(inputName, Input.GetKey);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(GameInput.GetKeyUp))]
        private static void AfterGetKeyUp(InputName inputName, ref bool __result)
        {
            if (__result && IsTaken(inputName))
                __result = IsPressedOnKeyboard(inputName, Input.GetKeyUp);
        }

        private static bool IsTaken(InputName input)
        {
            if (!FeatureGuard.IsRunning(FeatureGuard.ControllerSupport))
                return false;

            try
            {
                return ControllerControls.TakesPress(input);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.ControllerSupport, error);
                return false;
            }
        }

        private static bool IsPressedOnKeyboard(InputName input, Func<KeyCode, bool> read)
        {
            return read(GameInput.GetKeyCode(input, input2: false, controller: false))
                || read(GameInput.GetKeyCode(input, input2: true, controller: false));
        }
    }

    /// <summary>
    /// Leaves it to <see cref="LastInputDevice"/> to tell the game whether its hints name keys or controller buttons.
    /// </summary>
    [HarmonyPatch(typeof(MouseLook), "CheckControllerUse")]
    internal static class ControllerUsePatch
    {
        private static bool Prefix()
        {
            return !ControllerInput.IsEnabled;
        }
    }

    /// <summary>
    /// Gives the controller's buttons the names of <see cref="ControllerNames"/> in the game's own hints and controls
    /// menu.
    /// </summary>
    [HarmonyPatch]
    internal static class ControllerKeyNamePatches
    {
        /// <summary>The game's name for an input without a button.</summary>
        private const string NoButton = "---";

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameInput), nameof(GameInput.GetControllerKeyString))]
        private static void AfterGetControllerKeyString(InputName inputName, ref string __result)
        {
            if (__result != NoButton)
                __result = GetName(inputName, ControllerNames.InHints, __result);
        }

        /// <summary>Shows the plain name of a controller button in the controls menu.</summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(GPButtonKeybinding), nameof(GPButtonKeybinding.UpdateText))]
        private static void AfterUpdateText(bool ___controllerButton, InputName ___inputNameEnum, TextMesh ___text)
        {
            if (___controllerButton && ___text != null && ___text.text != NoButton)
                ___text.text = GetName(___inputNameEnum, ControllerNames.InWords, ___text.text);
        }

        /// <summary>
        /// Returns the name <paramref name="nameOf"/> gives the button <paramref name="input"/> is set to, or
        /// <paramref name="gameName"/> in VR and while the controls hints are turned off by errors.
        /// </summary>
        private static string GetName(InputName input, Func<ControllerButton, string> nameOf, string gameName)
        {
            if (Settings.VRLookEnabled || !FeatureGuard.IsRunning(FeatureGuard.ControlsHints))
                return gameName;

            try
            {
                return nameOf(ControllerInput.GetBoundButton(input));
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.ControlsHints, error);
                return gameName;
            }
        }
    }

    /// <summary>
    /// Makes the key icons of the game's hints change as soon as the player switches between the controller and the
    /// keyboard and mouse or the controller's buttons get other names, where the game itself swaps them for the
    /// alternative bindings.
    /// </summary>
    [HarmonyPatch(typeof(LookUI), "LateUpdate")]
    internal static class KeyIconPatch
    {
        private static readonly Action<LookUI, bool> SetAltIcons = FindSetAltIcons();

        private static readonly AccessTools.FieldRef<LookUI, bool> AltIconsOn =
            ReflectionUtils.FindFieldRef<LookUI, bool>("altIconsOn");

        private static bool showsController;

        private static bool showsPlayStation;

        private static void Postfix(LookUI __instance)
        {
            bool isController = GameState.lookingWithController;
            bool isPlayStation = isController && ControllerNames.ArePlayStation;
            if ((showsController == isController && showsPlayStation == isPlayStation)
                || SetAltIcons == null
                || AltIconsOn == null
                || !FeatureGuard.IsRunning(FeatureGuard.ControlsHints))
                return;

            showsController = isController;
            showsPlayStation = isPlayStation;
            try
            {
                SetAltIcons(__instance, AltIconsOn(__instance));
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.ControlsHints, error);
            }
        }

        private static Action<LookUI, bool> FindSetAltIcons()
        {
            MethodInfo setAltIcons = AccessTools.Method(typeof(LookUI), "SetAltIcons");
            if (setAltIcons != null)
                return AccessTools.MethodDelegate<Action<LookUI, bool>>(setAltIcons);

            Plugin.Log.LogWarning(
                "Could not find the key icons of the controls text - the game may have updated. " +
                "They may change late when you switch between the controller and the keyboard.");
            return null;
        }
    }
}
