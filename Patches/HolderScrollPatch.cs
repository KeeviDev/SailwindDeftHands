using DeftHands.Configuration;
using DeftHands.Runtime;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace DeftHands.Patches
{
    /// <summary>
    /// Lets GoPointer.LateUpdate turn or scroll the held item with the scroll wheel only where
    /// <see cref="HeldItemScroll.LetsHolderReadScroll"/> allows it, and notes each scroll it reads as use of the item
    /// for <see cref="ExtendedHold"/>. A scroll that rotates the item around a level axis
    /// (<see cref="GameRotation.TryRotateLevel"/>) is not passed on.
    /// </summary>
    [HarmonyPatch(typeof(GoPointer), "LateUpdate")]
    public static class HolderScrollPatch
    {
        private static PickupableItem heldItem;

        [HarmonyPrefix]
        private static void Prefix(GoPointer __instance)
        {
            heldItem = __instance.GetHeldItem();
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo mask = AccessTools.Method(typeof(HolderScrollPatch), nameof(MaskScrollValue));
            var codes = new List<CodeInstruction>(instructions);
            bool patched = false;

            for (int i = 1; i < codes.Count; i++)
            {
                if (codes[i].LoadsConstant(0f) && codes[i - 1].IsLdloc())
                {
                    codes.Insert(i, new CodeInstruction(OpCodes.Call, mask));
                    patched = true;
                    break;
                }
            }

            if (!patched)
            {
                Plugin.Log.LogError(
                    "Could not find the scroll check to patch in GoPointer.LateUpdate - the game may have updated. " +
                    "Legacy Rotation Control will not be able to block scroll-wheel rotation.");
            }

            return codes;
        }

        private static float MaskScrollValue(float input)
        {
            if (input == 0f)
                return input;

            if (!FeatureGuard.IsRunning(FeatureGuard.Core))
                return input;

            try
            {
                if (!HeldItemScroll.LetsHolderReadScroll(heldItem, input))
                    return 0f;

                if (GameRotation.TurnsOnScroll(heldItem))
                    GameRotation.ForgetSurfaceRotation(heldItem);

                ExtendedHold.GetInstance().NoteActivity(heldItem);
                return RotatesLevel(input) ? 0f : input;
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.Core, error);
                return input;
            }
        }

        /// <summary>
        /// Rotates the held item around a level axis by the scroll <paramref name="input"/>, and returns whether it did
        /// (<see cref="GameRotation.TryRotateLevel"/>); false after an error, so the game rotates the item instead.
        /// </summary>
        private static bool RotatesLevel(float input)
        {
            try
            {
                return GameRotation.TryRotateLevel(heldItem, input);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(ModConfig.KeepLegacyRotationLevel, error);
                return false;
            }
        }
    }
}
