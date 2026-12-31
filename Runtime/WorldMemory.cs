using DeftHands.Compat;
using DeftHands.Configuration;
using DeftHands.Patches;
using DeftHands.Utils;
using System;
using UnityEngine.SceneManagement;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Makes Deft Hands forget every item of a world once a newly loaded scene has replaced that world.
    /// </summary>
    internal static class WorldMemory
    {
        /// <summary>Starts forgetting each world when a scene replaces it.</summary>
        public static void WatchWorlds()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single)
                return;

            try
            {
                ForgetWorld();
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.Core, error);
            }
        }

        private static void ForgetWorld()
        {
            ForgetHeldItem();
            PushPullHandler.ForgetHandDistances();
            ExtendedHold.ForgetPutDowns();
            FurniturePlacement.ForgetSurfaceRotations();
            HungItemPose.ForgetAll();
            ItemBoxRiders.ForgetAll();
            CompassAlignment.UnlockCourse();
            ToolAtFurniture.ForgetPlacingTool();
            ToolPreviewClearance.ForgetMeasuredTool();
            HungPickupHint.ForgetCheckedItem();
            CloseUpLook.ForgetHiddenHints();
            ModifierClickLine.ForgetCopies();
            PickupableItemUtils.ForgetInitialHoldDistance();
            KeeviFixesCompat.ForgetRotationCenter();
        }

        private static void ForgetHeldItem()
        {
            if (!ReferenceEquals(HeldItemTracker.CurrentItem, null))
                HeldItemTracker.SetCurrentItem(null, false);
        }
    }
}
