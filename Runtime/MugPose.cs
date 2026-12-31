using DeftHands.Api;
using HarmonyLib;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Gives a mug or bucket in the hand the pose the game gives it, level with the horizon and tilted by
    /// <see cref="TiltPerOffset"/> times its heldRotationOffset, without snapping it back level past a steep tilt.
    /// </summary>
    internal static class MugPose
    {
        /// <summary>How many times its heldRotationOffset the game tilts a mug or bucket in the hand.</summary>
        private const float TiltPerOffset = 2f;

        private const float BucketCapacity = 9f;

        /// <summary>Capacity below which a bottle is a mug.</summary>
        private const float MugCapacityLimit = 4f;

        private static readonly AccessTools.FieldRef<ShipItemBottle, float> InitialHoldDistance =
            AccessTools.FieldRefAccess<ShipItemBottle, float>("initialHoldDistance");

        /// <summary>
        /// Returns how many times its heldRotationOffset the game tilts <paramref name="item"/> in the hand:
        /// <see cref="TiltPerOffset"/> for a mug or bucket, 1 for any other item.
        /// </summary>
        public static float GetTiltPerOffset(PickupableItem item)
        {
            return IsMugOrBucket(item) ? TiltPerOffset : 1f;
        }

        /// <summary>
        /// Returns whether <paramref name="bottle"/> is a mug or bucket the game levels in the hand this frame, held in
        /// the hand, and its rules don't leave its pose to the item.
        /// </summary>
        public static bool Shows(ShipItemBottle bottle)
        {
            return bottle.held != null
                && InitialHoldDistance(bottle) != 0f
                && IsMugOrBucket(bottle)
                && !ExtendedHold.IsHeldLikeBig(bottle)
                && !ItemRuleBook.Says(bottle, rules => rules.OwnsPose);
        }

        /// <summary>
        /// Returns the pose of <paramref name="bottle"/>, which its holder has just placed: its heading as
        /// <see cref="HeldItemHeading"/> reads it, tilted by <see cref="TiltPerOffset"/> times its heldRotationOffset.
        /// </summary>
        public static Quaternion GetPose(ShipItemBottle bottle)
        {
            float heading = HeldItemHeading.ReadEulerAngles(bottle).y;
            float tilt = TiltPerOffset * bottle.heldRotationOffset;
            return Quaternion.Euler(0f, heading, 0f) * Quaternion.Euler(tilt, 0f, 0f);
        }

        public static bool IsMugOrBucket(PickupableItem item)
        {
            if (!(item is ShipItemBottle bottle))
                return false;

            float capacity = bottle.GetCapacity();
            return capacity < MugCapacityLimit || capacity == BucketCapacity;
        }
    }
}
