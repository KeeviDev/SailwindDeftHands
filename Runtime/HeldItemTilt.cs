using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Tilts an item in the hand through its heldRotationOffset, keeping the tilt it is shown at within half a turn of
    /// upright.
    /// </summary>
    internal static class HeldItemTilt
    {
        /// <summary>
        /// Tilts <paramref name="item"/> by <paramref name="degrees"/> of the tilt it is shown at, whatever the game
        /// shows per degree of its heldRotationOffset.
        /// </summary>
        public static void Add(PickupableItem item, float degrees)
        {
            if (degrees == 0f)
                return;

            item.heldRotationOffset += degrees / MugPose.GetTiltPerOffset(item);
            KeepWithinHalfTurn(item);
        }

        /// <summary>
        /// Sets the heldRotationOffset of <paramref name="item"/> so that the tilt it is shown at stays the same but
        /// lies within half a turn of upright.
        /// </summary>
        public static void KeepWithinHalfTurn(PickupableItem item)
        {
            float tiltPerOffset = MugPose.GetTiltPerOffset(item);
            float tilt = item.heldRotationOffset * tiltPerOffset;
            item.heldRotationOffset = Mathf.DeltaAngle(0f, tilt) / tiltPerOffset;
        }
    }
}
