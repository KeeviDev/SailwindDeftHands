using DeftHands.Compat;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Measures how far in front of its holder a held item is kept: at the point it turns around, or at the point its
    /// hold distance places.
    /// </summary>
    internal static class HoldDepth
    {
        /// <summary>
        /// Returns how far in front of its holder the held <paramref name="item"/> is kept: for an item held like a big
        /// item, the depth of the point it turns around in the hand, and its hold distance otherwise.
        /// </summary>
        public static float Of(PickupableItem item)
        {
            GoPointer holder = item.held;
            if (holder == null
                || !ExtendedHold.IsHeldLikeBig(item)
                || GoPointerFields.BigItemLocalPos == null
                || GoPointerFields.BigItemLocalRot == null)
                return item.holdDistance;

            Vector3 pivot = GoPointerFields.BigItemLocalPos(holder);
            if (!KeeviFixesCompat.TryGetRotationCenter(holder, item, out Vector3 pivotToCenter))
                return pivot.z;

            Quaternion rotationInHand = Quaternion.AngleAxis(item.heldRotationOffset, Vector3.right)
                * GoPointerFields.BigItemLocalRot(holder);
            return (pivot + rotationInHand * pivotToCenter).z;
        }

        /// <summary>
        /// Gets how far in front of its holder the pivot of the held <paramref name="item"/> is, the point its hold
        /// distance places: for an item held like a big item, the depth of its point in the hand, and its hold distance
        /// otherwise.
        /// </summary>
        /// <returns>False when the item isn't held, or is held like a big item and that depth can't be read.</returns>
        public static bool TryGetPivotDepth(PickupableItem item, out float depth)
        {
            depth = item.holdDistance;
            if (item.held == null)
                return false;

            if (!ExtendedHold.IsHeldLikeBig(item))
                return true;

            if (GoPointerFields.BigItemLocalPos == null)
                return false;

            depth = GoPointerFields.BigItemLocalPos(item.held).z;
            return true;
        }
    }
}
