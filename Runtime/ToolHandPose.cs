using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Poses a held tool <see cref="ToolAtFurniture"/> keeps in the hand at a table or other surface for items it
    /// doesn't work on in the hand, as the game holds small items, instead of where the game previews it.
    /// </summary>
    internal static class ToolHandPose
    {
        /// <summary>
        /// Poses the item <paramref name="holder"/> holds where the game holds a small item in the hand, at its hold
        /// distance, hold height and tilt, when it <see cref="ToolAtFurniture.IsKeptInHand"/> but not
        /// <see cref="ToolAtFurniture.IsPreviewedAtWork"/>. Must be called right after the holder places the held item
        /// for the frame.
        /// </summary>
        public static void PoseHeldTool(GoPointer holder)
        {
            if (!(holder.GetHeldItem() is ShipItem tool)
                || !ToolAtFurniture.IsKeptInHand(tool)
                || ToolAtFurniture.IsPreviewedAtWork(tool))
                return;

            Transform hand = holder.transform;
            tool.transform.SetPositionAndRotation(
                hand.position + hand.forward * tool.holdDistance + hand.up * tool.holdHeight,
                hand.rotation * Quaternion.Euler(tool.heldRotationOffset, 0f, 0f));
        }
    }
}
