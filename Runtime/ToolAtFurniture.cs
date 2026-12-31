using DeftHands.Api;
using DeftHands.Configuration;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Keeps a tool aimed at a table or other surface for items from being placed there while Neat Item Placement is
    /// on: a hammer or hatchet at a surface it works on (<see cref="CanWorkOn"/>), and an item placed on click
    /// (<see cref="IsPlacedOnlyOnClick"/>) at any surface within Placement Reach. The tool is placed once the surface
    /// lies within Placement Reach and the tool is held like a big item or the player started placing it.
    /// </summary>
    internal static class ToolAtFurniture
    {
        /// <summary>Holds the tool the player started placing on a surface, or null.</summary>
        private static ShipItem placingTool;

        private static float lastAimedAtSurfaceTime;

        /// <summary>
        /// Returns whether the held <paramref name="item"/> is a bought tool aimed at a table or other surface for
        /// items that is not placed there: a hammer or hatchet <see cref="IsAimedAtWork"/> beyond Placement Reach, or
        /// within it held as a small item the player has not started placing; an item
        /// <see cref="IsPlacedOnlyOnClick"/> within Placement Reach, held as a small item the player has not started
        /// placing.
        /// </summary>
        public static bool IsKeptOffSurface(PickupableItem item)
        {
            if (!(item is ShipItem tool) || !IsAimedAtSurface(tool))
                return false;

            bool isWithinReach = IsWithinPlacementReach(tool);
            if (isWithinReach && (IsInPlaceMode(tool) || ExtendedHold.IsHeldLikeBig(tool)))
                return false;

            return IsPlacedOnlyOnClick(tool) ? isWithinReach : CanWorkOnSurfaceAimedAt(tool);
        }

        /// <summary>
        /// Returns whether <paramref name="tool"/> stays in the hand at any table or other surface for items until the
        /// player starts placing it: as its rules say, or when it is a fishing rod.
        /// </summary>
        private static bool IsPlacedOnlyOnClick(ShipItem tool)
        {
            return ItemRuleBook.Get(tool, rules => rules.ClickToPlace, tool is ShipItemFishingRod);
        }

        /// <summary>
        /// Returns whether the held <paramref name="item"/> <see cref="IsKeptOffSurface"/> as a small item.
        /// </summary>
        public static bool IsKeptInHand(PickupableItem item)
        {
            return IsKeptOffSurface(item) && !ExtendedHold.IsHeldLikeBig(item);
        }

        /// <summary>
        /// Returns whether the held <paramref name="item"/> <see cref="IsKeptInHand"/> where the game previews it: at
        /// the surface it <see cref="IsAimedAtWork"/>.
        /// </summary>
        public static bool IsPreviewedAtWork(PickupableItem item)
        {
            return IsKeptInHand(item) && IsAimedAtWork(item);
        }

        /// <summary>
        /// Returns whether a click or a turn with the mouse starts placing the held <paramref name="item"/>: it
        /// <see cref="IsKeptInHand"/>, and the surface lies within Placement Reach.
        /// </summary>
        public static bool CanStartPlacing(PickupableItem item)
        {
            return IsKeptInHand(item) && IsWithinPlacementReach((ShipItem)item);
        }

        /// <summary>
        /// Returns whether the held <paramref name="item"/> is a bought hammer or hatchet aimed at a table or other
        /// surface for items it works on (<see cref="CanWorkOn"/>), while Neat Item Placement is on.
        /// </summary>
        public static bool IsAimedAtWork(PickupableItem item)
        {
            return item is ShipItem tool && IsAimedAtSurface(tool) && CanWorkOnSurfaceAimedAt(tool);
        }

        /// <summary>
        /// Returns whether a click with the held <paramref name="item"/> on the surface it is aimed at places it there
        /// or starts placing it: it <see cref="IsAimedAtWork"/>, and the surface lies within Placement Reach.
        /// </summary>
        public static bool IsPlacedOnClick(PickupableItem item)
        {
            return IsAimedAtWork(item) && IsWithinPlacementReach((ShipItem)item);
        }

        /// <summary>
        /// Starts placing the held <paramref name="item"/> on the surface it is aimed at when it
        /// <see cref="CanStartPlacing"/>, and returns whether it did.
        /// </summary>
        public static bool TryStartPlacing(PickupableItem item)
        {
            if (!CanStartPlacing(item))
                return false;

            placingTool = (ShipItem)item;
            lastAimedAtSurfaceTime = Time.time;
            return true;
        }

        /// <summary>
        /// Starts placing the held <paramref name="item"/> on the surface it is aimed at, at the rotation it is shown
        /// at, when it <see cref="CanStartPlacing"/>.
        /// </summary>
        public static void StartPlacingAsShown(PickupableItem item)
        {
            Quaternion shownRotation = item.transform.rotation;
            if (TryStartPlacing(item))
                FurniturePlacement.GetInstance().StartPlacingAt(shownRotation);
        }

        public static void StopPlacing(ShipItem tool)
        {
            if (tool == placingTool)
                placingTool = null;
        }

        public static void ForgetPlacingTool()
        {
            placingTool = null;
        }

        /// <summary>
        /// Returns whether the player started placing <paramref name="item"/> on a surface, while Neat Item Placement
        /// is on and the item's rules allow it.
        /// </summary>
        public static bool IsInPlaceMode(ShipItem item)
        {
            return item != null
                && item == placingTool
                && FeatureGuard.IsOn(ModConfig.NeatItemPlacement)
                && ItemRuleBook.Allows(item, rules => rules.NeatPlacement);
        }

        /// <summary>
        /// Stops placing the tool held by <paramref name="holder"/> once Neat Item Placement is turned off or the
        /// tool's rules no longer allow it, nobody holds the tool, or it has been aimed at no table or other surface
        /// for items within Placement Reach for <see cref="FurniturePlacement.MemoryTime"/> seconds. Must be called
        /// before the holder poses the held item for the frame.
        /// </summary>
        public static void Update(GoPointer holder)
        {
            if (placingTool == null || (placingTool.held != null && placingTool.held != holder))
                return;

            if (!FeatureGuard.IsOn(ModConfig.NeatItemPlacement)
                || !ItemRuleBook.Allows(placingTool, rules => rules.NeatPlacement)
                || placingTool.held == null)
            {
                placingTool = null;
                return;
            }

            if (SurfaceAim.IsPointedAtSurfaceForItems(placingTool) && IsWithinPlacementReach(placingTool))
                lastAimedAtSurfaceTime = Time.time;
            else if (Time.time - lastAimedAtSurfaceTime > FurniturePlacement.MemoryTime)
                placingTool = null;
        }

        /// <summary>
        /// Returns whether <paramref name="tool"/> is bought and its holder points at a table or other surface for
        /// items, while Neat Item Placement is on and places it there
        /// (<see cref="FurniturePlacement.PlacesOnSurfaceAimedAt"/>).
        /// </summary>
        private static bool IsAimedAtSurface(ShipItem tool)
        {
            return tool.sold
                && FeatureGuard.IsOn(ModConfig.NeatItemPlacement)
                && SurfaceAim.IsPointedAtSurfaceForItems(tool)
                && FurniturePlacement.PlacesOnSurfaceAimedAt(tool);
        }

        /// <summary>
        /// Gets whether <see cref="CanWorkOn"/> is asking a tool whether it works on what it is aimed at.
        /// </summary>
        public static bool IsAskingAboutWork { get; private set; }

        /// <summary>
        /// Returns whether a click with the hammer or hatchet <paramref name="tool"/> on <paramref name="target"/> does
        /// the tool's own work there, such as locking or chopping it, as the game and other mods decide it, rather than
        /// only putting the tool down on it. The target takes no items for the duration of the call.
        /// </summary>
        public static bool CanWorkOn(ShipItem tool, GoPointerButton target)
        {
            if (!(tool is ShipItemHammer || tool is ShipItemAxe) || target == null)
                return false;

            bool takesItems = target.allowPlacingItems;
            target.allowPlacingItems = false;
            IsAskingAboutWork = true;
            try
            {
                return tool.AllowOnItemClick(target);
            }
            finally
            {
                IsAskingAboutWork = false;
                target.allowPlacingItems = takesItems;
            }
        }

        /// <summary>
        /// Returns whether the hammer or hatchet <paramref name="tool"/> <see cref="CanWorkOn"/> what its holder points
        /// at.
        /// </summary>
        private static bool CanWorkOnSurfaceAimedAt(ShipItem tool)
        {
            return CanWorkOn(tool, GoPointerFields.PointedAtButton(tool.held));
        }

        private static bool IsWithinPlacementReach(ShipItem tool)
        {
            return SurfaceAim.IsWithinReach(tool.held, ModConfig.PlacementReach.Value);
        }
    }
}
