using DeftHands.Configuration;
using DeftHands.Runtime;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace DeftHands.Patches
{
    /// <summary>
    /// Records where the look ray hit each time GoPointer casts it.
    /// </summary>
    [HarmonyPatch(typeof(GoPointer), "FixedUpdate")]
    public static class SurfaceAimPatch
    {
        public static void Postfix(GoPointer __instance)
        {
            if (!FeatureGuard.IsRunning(FeatureGuard.Core))
                return;

            try
            {
                SurfaceAim.Record(__instance);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.Core, error);
            }
        }
    }

    /// <summary>
    /// Makes GoPointer point at nothing, after each physics step, when a table or other surface for items lies beyond
    /// Placement Reach, while Neat Item Placement is on.
    /// </summary>
    [HarmonyPatch(typeof(GoPointer), "FixedUpdate")]
    public static class PlacementReachPatch
    {
        public static void Postfix(GoPointer __instance)
        {
            if (!FeatureGuard.IsOn(ModConfig.NeatItemPlacement))
                return;

            try
            {
                SurfaceAim.LeaveSurfaceOutOfReach(__instance, ModConfig.PlacementReach.Value);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(ModConfig.NeatItemPlacement, error);
            }
        }
    }

    /// <summary>
    /// Poses the held item through <see cref="FurniturePlacement"/>, or a tool <see cref="ToolAtFurniture"/> keeps in
    /// the hand through <see cref="ToolPreviewClearance"/> or <see cref="ToolHandPose"/>, right after GoPointer places
    /// it for the frame.
    /// </summary>
    [HarmonyPatch(typeof(GoPointer), "LateUpdate")]
    public static class PlacementPosePatch
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Low)]
        private static void Postfix(GoPointer __instance)
        {
            if (!FeatureGuard.IsRunning(ModConfig.NeatItemPlacement))
                return;

            try
            {
                FurniturePlacement.GetInstance().PlaceHeldItem();
                ToolPreviewClearance.PoseHeldTool(__instance);
                ToolHandPose.PoseHeldTool(__instance);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(ModConfig.NeatItemPlacement, error);
            }
        }
    }

    /// <summary>
    /// Updates <see cref="ToolAtFurniture"/> before GoPointer places the held item for the frame.
    /// </summary>
    [HarmonyPatch(typeof(GoPointer), "LateUpdate")]
    public static class ToolAtFurniturePatch
    {
        [HarmonyPrefix]
        private static void Prefix(GoPointer __instance)
        {
            if (!FeatureGuard.IsRunning(ModConfig.NeatItemPlacement))
                return;

            try
            {
                ToolAtFurniture.Update(__instance);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(ModConfig.NeatItemPlacement, error);
            }
        }
    }

    /// <summary>
    /// Stops placing a hammer, hatchet or fishing rod while the player uses it: holds the alt button with it, or reels
    /// the rod's line.
    /// </summary>
    [HarmonyPatch]
    public static class ToolUsePatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new[]
            {
                AccessTools.DeclaredMethod(typeof(ShipItemHammer), nameof(ShipItemHammer.OnAltHeld), new Type[0]),
                AccessTools.DeclaredMethod(typeof(ShipItemAxe), nameof(ShipItemAxe.OnAltHeld), new Type[0]),
                AccessTools.DeclaredMethod(
                    typeof(ShipItemFishingRod), nameof(ShipItemFishingRod.OnAltHeld), new Type[0]),
                AccessTools.DeclaredMethod(typeof(ShipItemFishingRod), nameof(ShipItemFishingRod.OnScroll)),
            }.Where(method => method != null);
        }

        [HarmonyPostfix]
        private static void Postfix(ShipItem __instance)
        {
            if (!FeatureGuard.IsRunning(ModConfig.NeatItemPlacement))
                return;

            try
            {
                ToolAtFurniture.StopPlacing(__instance);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(ModConfig.NeatItemPlacement, error);
            }
        }
    }

    /// <summary>
    /// Makes a hammer or hatchet placed on a table or other surface for items take aim only at tables and other
    /// surfaces for items, as other small items do, except while <see cref="ToolAtFurniture.IsAskingAboutWork"/>.
    /// </summary>
    [HarmonyPatch]
    public static class PlacedToolAimPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new[]
            {
                AccessTools.DeclaredMethod(typeof(ShipItemHammer), nameof(ShipItemHammer.AllowOnItemClick)),
                AccessTools.DeclaredMethod(typeof(ShipItemAxe), nameof(ShipItemAxe.AllowOnItemClick)),
            }.Where(method => method != null);
        }

        [HarmonyPostfix]
        private static void Postfix(ShipItem __instance, GoPointerButton lookedAtButton, ref bool __result)
        {
            if (!FeatureGuard.IsRunning(ModConfig.NeatItemPlacement))
                return;

            try
            {
                if (FurniturePlacement.IsPlacing(__instance) && !ToolAtFurniture.IsAskingAboutWork)
                    __result = SurfaceAim.CanBePutOnSurfacesForItems(__instance) && lookedAtButton.allowPlacingItems;
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(ModConfig.NeatItemPlacement, error);
            }
        }
    }

    /// <summary>
    /// Lets a surface for items take the held item only where <see cref="FurniturePlacement"/> allows it to be put
    /// down, and makes a click with a tool <see cref="ToolAtFurniture"/> keeps in the hand start placing it instead.
    /// </summary>
    [HarmonyPatch(typeof(GoPointer), "LateUpdate")]
    public static class PlacementClickPatch
    {
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo onItemClick = AccessTools.Method(typeof(GoPointerButton), nameof(GoPointerButton.OnItemClick));
            MethodInfo clickWithItem = AccessTools.Method(typeof(PlacementClickPatch), nameof(ClickWithItem));
            var codes = new List<CodeInstruction>(instructions);
            bool patched = false;

            foreach (CodeInstruction code in codes)
            {
                if (!code.Calls(onItemClick))
                    continue;

                code.opcode = OpCodes.Call;
                code.operand = clickWithItem;
                patched = true;
            }

            if (!patched)
            {
                Plugin.Log.LogError(
                    "Could not find the click with the held item in GoPointer.LateUpdate - the game may have " +
                    "updated. Items will be put down on furniture where the game puts them.");
            }

            return codes;
        }

        /// <summary>
        /// Clicks <paramref name="button"/> with <paramref name="heldItem"/> and returns whether the item is let go.
        /// With the rotation modifier key held and no other key, an item
        /// <see cref="FurniturePlacement.PlacesOnModifierClick"/> is put down without <paramref name="button"/> using
        /// it.
        /// </summary>
        private static bool ClickWithItem(GoPointerButton button, PickupableItem heldItem)
        {
            if (IsPlacedOnModifierClick(heldItem))
                return TryPlace(heldItem);

            return button.OnItemClick(heldItem) && !TryStartPlacingTool(heldItem) && TryPlace(heldItem);
        }

        private static bool IsPlacedOnModifierClick(PickupableItem heldItem)
        {
            if (!FeatureGuard.IsRunning(ModConfig.NeatItemPlacement))
                return false;

            try
            {
                return ModInput.IsOnlyRotationModifierKeyHeldWithPickup()
                    && FurniturePlacement.PlacesOnModifierClick(heldItem);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(ModConfig.NeatItemPlacement, error);
                return false;
            }
        }

        /// <summary>
        /// Starts placing <paramref name="heldItem"/> through <see cref="ToolAtFurniture.TryStartPlacing"/> and
        /// returns whether it did, keeping the item in the hand.
        /// </summary>
        private static bool TryStartPlacingTool(PickupableItem heldItem)
        {
            if (!FeatureGuard.IsRunning(ModConfig.NeatItemPlacement))
                return false;

            try
            {
                return ToolAtFurniture.TryStartPlacing(heldItem);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(ModConfig.NeatItemPlacement, error);
                return false;
            }
        }

        private static bool TryPlace(PickupableItem heldItem)
        {
            if (!FeatureGuard.IsRunning(ModConfig.NeatItemPlacement))
                return true;

            try
            {
                return FurniturePlacement.GetInstance().TryPlace(heldItem);
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(ModConfig.NeatItemPlacement, error);
                return true;
            }
        }
    }
}
