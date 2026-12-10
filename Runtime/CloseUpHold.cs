using DeftHands.Api;
using DeftHands.Utils;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Decides which small items can be pulled closer than other small items, and compares how far such a held item is
    /// from its holder with its initial hold distance.
    /// </summary>
    internal static class CloseUpHold
    {
        /// <summary>Sets the closest distance, in metres, an item that can be held close up is pulled to.</summary>
        public const float MinDistance = 0.2f;

        /// <summary>
        /// Sets how far, in metres, an item may be from its initial hold distance and still count as at it.
        /// </summary>
        private const float Tolerance = 0.01f;

        /// <summary>
        /// Sets how far, in metres, beyond its initial hold distance an item may be for a pull under way to count as
        /// taking it closer.
        /// </summary>
        private const float PullTargetMargin = 0.02f;

        private static PickupableItem lastItem;

        private static float lastInitialDistance;

        /// <summary>
        /// Returns whether <paramref name="item"/> can be pulled as close as <see cref="MinDistance"/>: as its rules
        /// say, or, when they don't, when it is a compass; never while they pause Deft Hands for it.
        /// </summary>
        public static bool CanHoldCloseUp(PickupableItem item)
        {
            return item != null
                && !ItemRuleBook.IsPaused(item)
                && ItemRuleBook.Get(item, rules => rules.CloseUp, item is ShipItemCompass);
        }

        /// <summary>
        /// Returns whether the held <paramref name="item"/> can be held close up and is no farther from its holder than
        /// its initial hold distance.
        /// </summary>
        public static bool IsWithinInitialDistance(PickupableItem item)
        {
            return CanHoldCloseUp(item)
                && HoldDepth.TryGetPivotDepth(item, out float depth)
                && depth <= InitialDistanceOf(item) + Tolerance;
        }

        /// <summary>
        /// Returns whether the held <paramref name="item"/> can be held close up and is closer to its holder than its
        /// initial hold distance, or is at most <see cref="PullTargetMargin"/> beyond it while a pull takes it closer.
        /// </summary>
        public static bool IsCloserThanInitialDistance(PickupableItem item)
        {
            if (!CanHoldCloseUp(item) || !HoldDepth.TryGetPivotDepth(item, out float depth))
                return false;

            float initialDistance = InitialDistanceOf(item);
            if (depth < initialDistance - Tolerance)
                return true;

            float targetDepth = depth + PushPullHandler.GetInstance().GetPendingOffset(item);
            return depth <= initialDistance + PullTargetMargin && targetDepth < initialDistance - Tolerance;
        }

        /// <summary>
        /// Returns the initial hold distance the rules of <paramref name="item"/> give, or the hold distance its prefab
        /// gives it, read once for each item in a row that is asked about.
        /// </summary>
        private static float InitialDistanceOf(PickupableItem item)
        {
            if (ItemRuleBook.TryGet(item, rules => rules.InitialHoldDistance, out float initialDistance))
                return initialDistance;

            if (!ReferenceEquals(item, lastItem))
            {
                lastItem = item;
                lastInitialDistance = PickupableItemUtils.GetPrefabHoldDistance(item);
            }

            return lastInitialDistance;
        }
    }
}
