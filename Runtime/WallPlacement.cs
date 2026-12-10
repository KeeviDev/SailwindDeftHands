using DeftHands.Api;
using DeftHands.Configuration;
using DeftHands.Utils;
using HarmonyLib;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Tells whether a held wall-attachable item is being placed: the game shows where it will attach to a wall,
    /// ceiling or floor, rather than drawing the item where it would be set down on a table or other surface for items.
    /// </summary>
    internal static class WallPlacement
    {
        private static readonly AccessTools.FieldRef<ShipItem, bool> InRangeOfWall =
            ReflectionUtils.FindFieldRef<ShipItem, bool>("inRangeOfWall");

        /// <summary>
        /// Returns whether the game shows where the held <paramref name="item"/> will attach.
        /// </summary>
        public static bool ShowsPreview(ShipItem item)
        {
            return InRangeOfWall != null && item != null && item.held != null && InRangeOfWall(item);
        }

        /// <summary>
        /// Returns whether <paramref name="item"/> is aimed along the line of sight and drawn aside while it is being
        /// hung: Easy Wall Hanging is on and runs, and its rules allow it.
        /// </summary>
        public static bool AimsForHanging(PickupableItem item)
        {
            return FeatureGuard.IsOn(ModConfig.EasyWallHanging)
                && ItemRuleBook.Allows(item, rules => rules.EasyWallHanging);
        }

        /// <summary>
        /// Returns whether <paramref name="item"/> is rolled for hanging: Wall Attachment Rotation is on and its rules
        /// allow it.
        /// </summary>
        public static bool RollsForHanging(PickupableItem item)
        {
            return ModConfig.WallAttachmentRotationEnabled.Value && ItemRuleBook.Allows(item, rules => rules.WallRoll);
        }

        /// <summary>
        /// Returns whether <paramref name="item"/> is tilted for hanging: Wall Attachment Tilt is on and its rules
        /// allow it.
        /// </summary>
        public static bool TiltsForHanging(PickupableItem item)
        {
            return ModConfig.WallAttachmentTilt.Value && ItemRuleBook.Allows(item, rules => rules.WallTilt);
        }

        /// <summary>
        /// Returns whether the scroll wheel sets how deep <paramref name="item"/> hangs: Wall Attachment Depth is on
        /// and its rules allow it.
        /// </summary>
        public static bool SetsHangingDepth(PickupableItem item)
        {
            return ModConfig.WallAttachmentDepth.Value && ItemRuleBook.Allows(item, rules => rules.WallDepth);
        }

        /// <summary>
        /// Returns whether the wall-attachable <paramref name="item"/> turns on the surface it will attach to rather
        /// than in the hand: <see cref="AimsForHanging"/>, with <see cref="RollsForHanging"/>,
        /// <see cref="TiltsForHanging"/> or <see cref="SetsHangingDepth"/>.
        /// </summary>
        public static bool TurnsItemOnWall(PickupableItem item)
        {
            return AimsForHanging(item)
                && (RollsForHanging(item) || TiltsForHanging(item) || SetsHangingDepth(item));
        }

        /// <summary>
        /// Returns whether the player sets how <paramref name="item"/> hangs: <see cref="RollsForHanging"/>,
        /// <see cref="SetsHangingDepth"/> or <see cref="TurnsItemOnWall"/>.
        /// </summary>
        public static bool AdjustsHangingPose(PickupableItem item)
        {
            return RollsForHanging(item) || SetsHangingDepth(item) || TurnsItemOnWall(item);
        }

        /// <summary>
        /// Returns whether the held <paramref name="item"/> is being hung: it is wall-attachable, and the game shows
        /// where it will attach rather than where it would be set down on a table or other surface for items.
        /// </summary>
        public static bool IsBeingHung(PickupableItem item)
        {
            return item is ShipItem shipItem
                && shipItem.wallAttachment
                && ShowsPreview(shipItem)
                && !SurfaceAim.IsAimedAtSurfaceForItems(shipItem);
        }

        /// <summary>
        /// Returns whether the held <paramref name="item"/> turns on the surface it will attach to rather than in the
        /// hand: it <see cref="IsBeingHung"/>, and <see cref="TurnsItemOnWall"/>.
        /// </summary>
        public static bool TurnsOnWall(PickupableItem item)
        {
            return TurnsItemOnWall(item) && IsBeingHung(item);
        }

        /// <summary>
        /// Shows <paramref name="item"/>, just let go and hanging on a surface, where its physics twin hangs, so it is
        /// not drawn in the hand for the frame it is let go in.
        /// </summary>
        public static void ShowWhereHung(ShipItem item)
        {
            ItemRigidbody body = item.wallAttachment ? item.GetItemRigidbody() : null;
            if (body == null || !HungItemPose.IsHanging(body))
                return;

            item.transform.SetPositionAndRotation(
                AttachmentSpace.ToVisibleWorld(item, body.transform.position),
                AttachmentSpace.ToVisibleWorld(item, body.transform.rotation));
            WallAttachmentRoll.NoteFinalPose(item);
        }
    }
}
