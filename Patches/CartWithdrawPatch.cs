using DeftHands.Api;
using DeftHands.Configuration;
using DeftHands.Runtime;
using HarmonyLib;
using System;

namespace DeftHands.Patches
{
    /// <summary>
    /// Gives a big item taken out of a port's cart the pose the reset key gives it, at once.
    /// </summary>
    [HarmonyPatch(typeof(CargoCarrier), nameof(CargoCarrier.WithdrawItem))]
    public static class CartWithdrawPatch
    {
        /// <summary>
        /// Records the big item at <paramref name="index"/> that the cart is about to put into the empty hand of
        /// <paramref name="activatingPointer"/>.
        /// </summary>
        public static void Prefix(
            CargoCarrier __instance, GoPointer activatingPointer, int index, out ShipItem __state)
        {
            __state = null;
            if (!FeatureGuard.IsRunning(FeatureGuard.Core))
                return;

            try
            {
                if (activatingPointer != null && activatingPointer.GetHeldItem() == null
                    && index >= 0 && index < __instance.cargo.Count && __instance.cargo[index].big)
                    __state = __instance.cargo[index];
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.Core, error);
            }
        }

        /// <summary>
        /// Resets the orientation of the item taken out of the cart at once, once <paramref name="activatingPointer"/>
        /// holds it, unless its rules turn that off.
        /// </summary>
        public static void Postfix(GoPointer activatingPointer, ShipItem __state)
        {
            if (__state == null || !FeatureGuard.IsRunning(FeatureGuard.Core))
                return;

            try
            {
                if (activatingPointer.GetHeldItem() == __state
                    && ItemRuleBook.Allows(__state, rules => rules.CartReset))
                    RotationHandler.GetInstance().ResetBigItemAtOnce(__state);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.Core, error);
            }
        }
    }
}
