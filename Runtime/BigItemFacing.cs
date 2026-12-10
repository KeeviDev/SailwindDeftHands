using DeftHands.Api;
using DeftHands.Configuration;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Keeps a held big item, or a small item held like one, facing the same way in <see cref="RotationFrame"/> while
    /// the player looks up or down, when Horizontal Stabilization is on, and while the player turns around, when
    /// Heading Stabilization is on. A rotation other code gives the item in the hand becomes its new facing.
    /// </summary>
    internal static class BigItemFacing
    {
        private static PickupableItem facingItem;

        /// <summary>The boat <see cref="facingInReference"/> is measured on, or null for the world.</summary>
        private static Transform frame;

        private static bool isHorizontallyStabilized;

        private static bool isHeadingStabilized;

        private static Quaternion facingInReference;

        private static Quaternion lastWrittenRotationInHand;

        /// <summary>
        /// Rewrites the rotation in the hand of the big item <paramref name="holder"/> carries so that the item keeps
        /// its facing, and folds the item's heldRotationOffset into it. Must be called before the holder places the
        /// item for the frame; calling it again in the same frame keeps the result.
        /// </summary>
        public static void KeepFacing(GoPointer holder)
        {
            PickupableItem heldItem = holder.GetHeldItem();
            if (GoPointerFields.BigItemLocalRot == null || !IsEnabled() || heldItem == null
                || !ExtendedHold.IsHeldLikeBig(heldItem)
                || !ItemRuleBook.Allows(heldItem, rules => rules.Stabilization))
            {
                facingItem = null;
                return;
            }

            if (HasFacingChanged(holder, heldItem))
                CaptureFacing(holder, heldItem);

            lastWrittenRotationInHand =
                Quaternion.Inverse(holder.transform.rotation) * GetReferenceRotation(holder) * facingInReference;
            GoPointerFields.BigItemLocalRot(holder) = lastWrittenRotationInHand;
        }

        /// <summary>Returns whether Horizontal Stabilization or Heading Stabilization is on.</summary>
        public static bool IsEnabled()
        {
            return ModConfig.HorizontalStabilization.Value || ModConfig.HeadingStabilization.Value;
        }

        private static bool HasFacingChanged(GoPointer holder, PickupableItem heldItem)
        {
            return heldItem != facingItem
                || RotationFrame.Boat != frame
                || ModConfig.HorizontalStabilization.Value != isHorizontallyStabilized
                || ModConfig.HeadingStabilization.Value != isHeadingStabilized
                || heldItem.heldRotationOffset != 0f
                || !GoPointerFields.BigItemLocalRot(holder).Equals(lastWrittenRotationInHand);
        }

        /// <summary>
        /// Takes the facing the holder would give <paramref name="heldItem"/> this frame as the facing to keep, in the
        /// current frame and with the current settings, and resets the item's heldRotationOffset.
        /// </summary>
        private static void CaptureFacing(GoPointer holder, PickupableItem heldItem)
        {
            Quaternion offset = Quaternion.AngleAxis(heldItem.heldRotationOffset, Vector3.right);
            Quaternion rotationInHand = offset * GoPointerFields.BigItemLocalRot(holder);
            Quaternion facing = holder.transform.rotation * rotationInHand;

            facingItem = heldItem;
            frame = RotationFrame.Boat;
            isHorizontallyStabilized = ModConfig.HorizontalStabilization.Value;
            isHeadingStabilized = ModConfig.HeadingStabilization.Value;
            facingInReference = Quaternion.Inverse(GetReferenceRotation(holder)) * facing;
            heldItem.heldRotationOffset = 0f;
        }

        /// <summary>
        /// Returns the rotation in which the facing of the big item <paramref name="holder"/> carries is kept with the
        /// current settings: the holder's own rotation while neither Horizontal nor Heading Stabilization is on.
        /// </summary>
        public static Quaternion GetKeptReference(GoPointer holder)
        {
            if (!IsEnabled())
                return holder.transform.rotation;

            return GetReferenceRotation(
                holder,
                RotationFrame.Boat,
                ModConfig.HorizontalStabilization.Value,
                ModConfig.HeadingStabilization.Value);
        }

        private static Quaternion GetReferenceRotation(GoPointer holder)
        {
            return GetReferenceRotation(holder, frame, isHorizontallyStabilized, isHeadingStabilized);
        }

        /// <summary>
        /// Returns the rotation a kept facing is measured against: the rotation of <paramref name="boat"/>, or of the
        /// world when it is null, turned with the player's heading unless <paramref name="keepsHeading"/>, and tilted
        /// with the player's view up or down unless <paramref name="keepsLevel"/>.
        /// </summary>
        private static Quaternion GetReferenceRotation(
            GoPointer holder, Transform boat, bool keepsLevel, bool keepsHeading)
        {
            Vector3 up = RotationFrame.Up;
            Vector3 levelRight = RotationFrame.Flatten(holder.transform.right);
            Vector3 headingForward = Vector3.Cross(levelRight, up);

            Quaternion reference = keepsHeading
                ? RotationFrame.RotationOf(boat)
                : Quaternion.LookRotation(headingForward, up);
            if (keepsLevel)
                return reference;

            Vector3 viewForward = Vector3.ProjectOnPlane(holder.transform.forward, levelRight);
            float viewTilt = Vector3.SignedAngle(headingForward, viewForward, levelRight);
            return Quaternion.AngleAxis(viewTilt, levelRight) * reference;
        }
    }
}
