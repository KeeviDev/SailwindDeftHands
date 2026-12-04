using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Keeps a big item, or a small item held like one, dropped or thrown into the world in the pose it was shown in at
    /// that moment.
    /// </summary>
    internal static class LetGoPose
    {
        /// <summary>
        /// Moves the physics body of <paramref name="item"/>, just let go by <paramref name="holder"/>, to the pose the
        /// item is shown in, when the player dropped or threw it into the world while holding it like a big item
        /// (<see cref="ExtendedHold.IsHeldLikeBig"/>): by releasing the pick-up or throw key while pointing at nothing,
        /// with the item sold, not attached, nailed or in an inventory slot. Must be called before the holder stops
        /// tracking the item.
        /// </summary>
        public static void KeepShownPose(GoPointer holder, ShipItem item)
        {
            ItemRigidbody body = item.GetItemRigidbody();
            if (body == null || !IsDroppedIntoWorld(holder, item, body))
                return;

            Vector3 position = AttachmentSpace.ToAttachmentSpace(item, item.transform.position);
            Quaternion rotation = AttachmentSpace.ToAttachmentSpace(item, item.transform.rotation);
            body.transform.SetPositionAndRotation(position, rotation);

            Rigidbody rigidbody = body.GetBody();
            if (rigidbody == null)
                return;

            rigidbody.position = position;
            rigidbody.rotation = rotation;
        }

        private static bool IsDroppedIntoWorld(GoPointer holder, ShipItem item, ItemRigidbody body)
        {
            return ExtendedHold.IsHeldLikeBig(item)
                && item.sold
                && !item.nailed
                && !body.attached
                && body.GetCurrentInventorySlot() == null
                && GoPointerFields.PointedAtButton != null
                && GoPointerFields.PointedAtButton(holder) == null
                && (GameInput.GetKeyUp(InputName.PickUp) || GameInput.GetKeyUp(InputName.Throw));
        }
    }
}
