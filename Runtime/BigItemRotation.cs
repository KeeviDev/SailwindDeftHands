using BepInEx.Configuration;
using DeftHands.Api;
using DeftHands.Configuration;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Rotates a held big item, or a small item held like one, through the rotation its holder keeps for it in the
    /// hand.
    /// </summary>
    internal static class BigItemRotation
    {
        /// <summary>
        /// Rotates a big item freely relative to the camera. Vertical movement tilts it around the camera's right axis;
        /// horizontal movement rolls it around the camera's forward axis, or turns it around the camera's up axis while
        /// <paramref name="turnsInsteadOfRolling"/>. Keep Turning Level, Keep Rolling Level and Keep Tilting Level, or
        /// the item's rules, replace these axes with level ones in <see cref="RotationFrame"/>. Vertical movement is
        /// ignored while <see cref="ModInput.IsTiltLocked"/>. Wall-attachable items roll through a dead zone at
        /// upright.
        /// </summary>
        /// <param name="horizontalInput">Raw horizontal input; inverted here per the active axis's setting.</param>
        /// <param name="tiltInput">Vertical input with vertical inversion already applied.</param>
        public static void Rotate(
            PickupableItem item,
            Camera mainCamera,
            float horizontalInput,
            float tiltInput,
            float sensitivity,
            bool turnsInsteadOfRolling)
        {
            Transform camera = mainCamera.transform;
            TurnToHolderPose(item);

            if (turnsInsteadOfRolling)
            {
                float turn = ModInput.ApplyInversion(horizontalInput, ModConfig.InvertTurn) * sensitivity;
                item.transform.Rotate(GetTurnAxis(item, camera), turn, Space.World);
            }
            else
            {
                float roll = -ModInput.ApplyInversion(horizontalInput, ModConfig.InvertRoll) * sensitivity;
                Roll(item, GetRollAxis(item, camera), roll);
            }

            if (!ModInput.IsTiltLocked(item))
                item.transform.Rotate(GetTiltAxis(item, camera), tiltInput * sensitivity, Space.World);

            if (WallAttachmentRoll.IsActive)
                WallAttachmentRoll.HoldBigItemUpright(item.transform);

            StoreRotation(item);
        }

        /// <summary>
        /// Turns the held big <paramref name="item"/> by <paramref name="degrees"/> around the up axis of
        /// <see cref="RotationFrame"/>, and returns whether it did: only while the item turns around a level axis.
        /// </summary>
        public static bool TryTurnLevel(PickupableItem item, float degrees)
        {
            return TryRotateLevel(item, ModConfig.KeepTurningLevel, RotationFrame.Up, degrees);
        }

        /// <summary>
        /// Rolls the held big <paramref name="item"/> by <paramref name="degrees"/> around the level axis along its
        /// holder's view, and returns whether it did: only while the item rolls around a level axis.
        /// </summary>
        public static bool TryRollLevel(PickupableItem item, float degrees)
        {
            return TryRotateLevel(
                item, ModConfig.KeepRollingLevel, GetLevelForward(item.held.transform), degrees);
        }

        /// <summary>
        /// Tilts the held big <paramref name="item"/> by <paramref name="degrees"/> around the level axis across its
        /// holder's view, and returns whether it did: only while the item tilts around a level axis.
        /// </summary>
        public static bool TryTiltLevel(PickupableItem item, float degrees)
        {
            return TryRotateLevel(
                item, ModConfig.KeepTiltingLevel, RotationFrame.Flatten(item.held.transform.right), degrees);
        }

        private static bool TryRotateLevel(
            PickupableItem item, ConfigEntry<bool> setting, Vector3 levelAxis, float degrees)
        {
            if (GoPointerFields.BigItemLocalRot == null || !KeepsLevel(item, setting))
                return false;

            TurnToHolderPose(item);
            item.transform.Rotate(levelAxis, degrees, Space.World);
            StoreRotation(item);
            return true;
        }

        /// <summary>
        /// Returns the rotation that stands a big item <paramref name="holder"/> carries upright in
        /// <see cref="RotationFrame"/>, facing the player's heading.
        /// </summary>
        public static Quaternion GetUprightRotation(GoPointer holder)
        {
            Vector3 up = RotationFrame.Up;
            Vector3 heading = Vector3.Cross(RotationFrame.Flatten(holder.transform.right), up);
            return Quaternion.LookRotation(heading, up);
        }

        private static Vector3 GetTurnAxis(PickupableItem item, Transform camera)
        {
            return KeepsLevel(item, ModConfig.KeepTurningLevel) ? RotationFrame.Up : camera.up;
        }

        private static Vector3 GetRollAxis(PickupableItem item, Transform camera)
        {
            return KeepsLevel(item, ModConfig.KeepRollingLevel)
                ? GetLevelForward(camera)
                : camera.forward;
        }

        /// <summary>
        /// Returns the forward direction of <paramref name="view"/> level in <see cref="RotationFrame"/>.
        /// </summary>
        private static Vector3 GetLevelForward(Transform view)
        {
            return Vector3.Cross(RotationFrame.Flatten(view.right), RotationFrame.Up);
        }

        private static Vector3 GetTiltAxis(PickupableItem item, Transform camera)
        {
            return KeepsLevel(item, ModConfig.KeepTiltingLevel) ? RotationFrame.Flatten(camera.right) : camera.right;
        }

        /// <summary>
        /// Returns whether <paramref name="item"/> rotates around a level axis: as its rules say, or as
        /// <paramref name="setting"/> says when they don't.
        /// </summary>
        private static bool KeepsLevel(PickupableItem item, ConfigEntry<bool> setting)
        {
            return ItemRuleBook.Get(item, rules => rules.KeepsLevel, setting.Value);
        }

        private static void Roll(PickupableItem item, Vector3 axis, float degrees)
        {
            if (WallAttachmentRoll.IsActive)
                WallAttachmentRoll.RollBigItem(item.transform, axis, degrees);
            else
                item.transform.Rotate(axis, degrees, Space.World);
        }

        /// <summary>
        /// Sets the held big <paramref name="item"/>'s rotation to the one its holding GoPointer gives it this frame,
        /// with <see cref="BigItemFacing"/> applied first.
        /// </summary>
        public static void TurnToHolderPose(PickupableItem item)
        {
            if (GoPointerFields.BigItemLocalRot == null)
                return;

            BigItemFacing.KeepFacing(item.held);
            Quaternion rotationInHand = GoPointerFields.BigItemLocalRot(item.held);
            Quaternion offset = Quaternion.AngleAxis(item.heldRotationOffset, Vector3.right);
            item.transform.rotation = item.held.transform.rotation * offset * rotationInHand;
        }

        /// <summary>
        /// Stores the item's current rotation as the holding GoPointer's bigItemLocalRot, so it
        /// persists on following frames, and resets the item's heldRotationOffset.
        /// </summary>
        private static void StoreRotation(PickupableItem item)
        {
            if (GoPointerFields.BigItemLocalRot == null)
                return;

            Quaternion holderRotation = item.held.transform.rotation;
            GoPointerFields.BigItemLocalRot(item.held) = Quaternion.Inverse(holderRotation) * item.transform.rotation;
            item.heldRotationOffset = 0f;
        }
    }
}
