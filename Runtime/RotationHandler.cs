using DeftHands.Configuration;
using DeftHands.Utils;
using System;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Rotates the held item with mouse movement while the rotation modifier key is held,
    /// optionally smoothed to make heavier items feel weighted.
    /// </summary>
    public class RotationHandler : MonoBehaviour
    {
        /// <summary>
        /// Rotation speed of single-axis rotations (small items, wall-attachment roll)
        /// relative to big items.
        /// </summary>
        private const float SingleAxisSpeedMultiplier = 2f;

        /// <summary>Mouse movement below this on both axes is ignored.</summary>
        private const float MinAppliedInput = 0.001f;

        /// <summary>Mouse movement is ignored for this many seconds after rotating starts.</summary>
        private const float RotationStartDelay = 0.1f;

        private static RotationHandler instance;

        private PickupableItem currentItem;

        private bool wasRotating;

        private float rotationStartTime;

        /// <summary>
        /// Holds whether the current rotation started while the item was placed on or shown at a surface for items
        /// (<see cref="IsAtSurface"/>).
        /// </summary>
        private bool rotatesOnSurface;

        private readonly RotationInertia inertia = new RotationInertia();

        private readonly OrientationReset orientationReset = new OrientationReset();

        /// <summary>Gets whether the held item is still easing into the pose the last reset gave it.</summary>
        public bool IsResetting => orientationReset.IsEasing;

        /// <summary>
        /// Gets whether the player is currently mouse-rotating the held item where <see cref="TakesMouseRotation"/>;
        /// never true for items with their own OnScroll behaviour that can't be held like a big item, unless placed on
        /// a surface for items, or for a compass locked to the course.
        /// </summary>
        public bool IsRotating =>
            ModInput.IsRotationModifierKeyHeld()
            && IsHoldingRotatableItem
            && TakesMouseRotation(currentItem)
            && !CompassAlignment.IsLockedToCourse(currentItem);

        private bool IsHoldingRotatableItem =>
            currentItem != null
            && currentItem.held != null
            && !HeldItemVisibility.IsHidden(currentItem)
            && (FurniturePlacement.IsPlacing(currentItem)
                || !PickupableItemUtils.HasCustomOnScroll(currentItem)
                || ExtendedHold.IsHeldLikeBig(currentItem)
                || ExtendedHold.CanHoldLikeBig(currentItem));

        /// <summary>
        /// Returns whether mouse movement with the rotation modifier key turns the held <paramref name="item"/> where
        /// it is now: always on a surface for items it is placed on or shown at (<see cref="IsAtSurface"/>); on its
        /// wall while <see cref="WallPlacement.TurnsOnWall"/>, with Wall Attachment Rotation on or
        /// <see cref="WallAttachmentAdjustment.TakesTiltInput"/>; in the hand while Mouse Rotation Control is on, or
        /// for an item being hung while <see cref="WallAttachmentRoll.IsActive"/>.
        /// </summary>
        private static bool TakesMouseRotation(PickupableItem item)
        {
            if (IsAtSurface(item))
                return true;

            if (WallPlacement.TurnsOnWall(item))
                return ModConfig.WallAttachmentRotationEnabled.Value || WallAttachmentAdjustment.TakesTiltInput(item);

            return ModConfig.MouseRotationEnabled.Value
                || (WallAttachmentRoll.IsActive && WallPlacement.IsBeingHung(item));
        }

        public static RotationHandler GetInstance()
        {
            if (instance == null)
                instance = PersistentObject.Create<RotationHandler>();

            return instance;
        }

        /// <summary>
        /// Stops the handler's updates, so that the held item no longer turns with the mouse.
        /// </summary>
        public static void Disable()
        {
            if (instance == null)
                return;

            instance.enabled = false;
            instance.orientationReset.Stop();
        }

        /// <summary>
        /// Registers the currently held item and resets per-item rotation state.
        /// </summary>
        /// <param name="item">The item now held, or null if nothing is held.</param>
        public void SetCurrentItem(PickupableItem item)
        {
            currentItem = item;
            inertia.Reset();
            orientationReset.Stop();
        }

        /// <summary>
        /// Resets the orientation of the held big <paramref name="item"/> as the reset key does, but puts it in its new
        /// pose at once instead of easing it there.
        /// </summary>
        public void ResetBigItemAtOnce(PickupableItem item)
        {
            if (item == null || !item.big || item != currentItem || item.held == null)
                return;

            inertia.Reset();
            orientationReset.ResetBigItemAtOnce(item);
        }

        private void Update()
        {
            try
            {
                ResetOrRotate();
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.Core, error);
            }
        }

        /// <summary>
        /// Resets the held item's orientation when the reset key is pressed, unless the item is still easing into the
        /// pose of the last reset (<see cref="IsResetting"/>), and turns the item by this frame's mouse movement while
        /// <see cref="IsRotating"/> and not <see cref="IsResetting"/>, from <see cref="RotationStartDelay"/> after the
        /// rotation started; a tool that <see cref="ToolAtFurniture.CanStartPlacing"/> starts being placed at the
        /// rotation it is shown at instead.
        /// </summary>
        private void ResetOrRotate()
        {
            if (!IsResetting && ModInput.IsResetOrientationPressed()
                && (IsHoldingRotatableItem || CompassAlignment.IsLockedToCourse(currentItem)))
                ResetHeldItemOrientation();

            orientationReset.Update();
            if (!IsRotating)
            {
                EndRotation();
                return;
            }

            if (!wasRotating)
                BeginRotation();

            if (IsResetting || Time.unscaledTime - rotationStartTime < RotationStartDelay)
                return;

            Vector2 input = ReadMouseInput();
            if (Mathf.Abs(input.x) < MinAppliedInput && Mathf.Abs(input.y) < MinAppliedInput)
                return;

            if (FurniturePlacement.IsPlacing(currentItem))
            {
                TurnOnSurface(input.x, input.y);
            }
            else if (ToolAtFurniture.CanStartPlacing(currentItem))
            {
                ToolAtFurniture.StartPlacingAsShown(currentItem);
            }
            else if (!rotatesOnSurface)
            {
                FurniturePlacement.GetInstance().ForgetRotation();
                ExtendedHold.GetInstance().TryHoldLikeBig(currentItem);
                RotateHeldItem(input.x, input.y);
            }
        }

        /// <summary>
        /// Returns this frame's mouse movement, smoothed according to the held item's weight when rotation inertia is
        /// enabled.
        /// </summary>
        private Vector2 ReadMouseInput()
        {
            return inertia.Apply(new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")), currentItem);
        }

        private void BeginRotation()
        {
            wasRotating = true;
            rotationStartTime = Time.unscaledTime;
            rotatesOnSurface = IsAtSurface(currentItem);
        }

        /// <summary>
        /// Returns whether <paramref name="item"/> is placed on a table or other surface for items, or shown at one
        /// where turning it with the mouse starts placing it (<see cref="ToolAtFurniture.CanStartPlacing"/>).
        /// </summary>
        private static bool IsAtSurface(PickupableItem item)
        {
            return FurniturePlacement.IsPlacing(item) || ToolAtFurniture.CanStartPlacing(item);
        }

        private void EndRotation()
        {
            wasRotating = false;
            inertia.Reset();
            WallAttachmentRoll.RecenterDeadzone();
            WallAttachmentAdjustment.RecenterDeadzone();
        }

        /// <summary>
        /// Stops any movement of the held item still drifting from mouse rotation and resets its orientation, easing it
        /// into its new pose (<see cref="OrientationReset.Start"/>), and unlocks it from the course when it is a
        /// compass locked to it.
        /// </summary>
        private void ResetHeldItemOrientation()
        {
            inertia.Reset();
            CompassAlignment.Unlock(currentItem);
            orientationReset.Start(currentItem);
        }

        /// <summary>
        /// Applies this frame's input to the held item's rotation, as to a big item for an item held like one.
        /// Horizontal movement on the roll axis also rolls wall-attachable small items for attaching; while Mouse
        /// Rotation Control is off, that roll is all the input does. While <see cref="WallPlacement.TurnsOnWall"/>, the
        /// input tilts the item to its surface while <see cref="WallAttachmentAdjustment.TakesTiltInput"/>, and
        /// otherwise only horizontal movement rolls it around its surface's normal while Wall Attachment Rotation is
        /// on.
        /// </summary>
        private void RotateHeldItem(float horizontalInput, float verticalInput)
        {
            if (WallAttachmentAdjustment.TakesTiltInput(currentItem))
            {
                TiltToSurface(horizontalInput, verticalInput);
                return;
            }

            if (WallPlacement.TurnsOnWall(currentItem))
            {
                if (ModConfig.WallAttachmentRotationEnabled.Value)
                    TurnAroundSurfaceAxis(horizontalInput);
                return;
            }

            Camera mainCamera = Camera.main;
            if (mainCamera == null)
                return;

            bool turnsInHand = ModConfig.MouseRotationEnabled.Value;
            float sensitivity = ModConfig.RotationSensitivity.Value;
            float singleAxisSensitivity = sensitivity * SingleAxisSpeedMultiplier;
            float tiltInput = turnsInHand ? ModInput.ApplyInversion(verticalInput, ModConfig.InvertVertical) : 0f;
            bool turnsInsteadOfRolling = turnsInHand && ModInput.TurnsInsteadOfRolls();

            if (WallAttachmentRoll.IsActive && !currentItem.big)
            {
                float roll = -ModInput.ApplyInversion(horizontalInput, ModConfig.InvertRoll);
                WallAttachmentRoll.AddRollInput(roll * singleAxisSensitivity);
            }

            if (ExtendedHold.IsHeldLikeBig(currentItem))
                BigItemRotation.Rotate(
                    currentItem, mainCamera, horizontalInput, tiltInput, sensitivity, turnsInsteadOfRolling);
            else
                currentItem.heldRotationOffset += tiltInput * singleAxisSensitivity;
        }

        /// <summary>
        /// Tilts the held item being hung to its surface: <paramref name="horizontalInput"/> around the axis running up
        /// the surface, <paramref name="verticalInput"/> around the axis running across it.
        /// </summary>
        private static void TiltToSurface(float horizontalInput, float verticalInput)
        {
            float sensitivity = ModConfig.RotationSensitivity.Value;
            WallAttachmentAdjustment.AddTilt(
                -ModInput.ApplyInversion(horizontalInput, ModConfig.InvertHangingTurn) * sensitivity,
                ModInput.ApplyInversion(verticalInput, ModConfig.InvertVertical) * sensitivity);
        }

        /// <summary>
        /// Rolls the held item being hung around its surface's normal by <paramref name="horizontalInput"/>, a small
        /// item at the single-axis speed.
        /// </summary>
        private void TurnAroundSurfaceAxis(float horizontalInput)
        {
            float speed = currentItem.big ? 1f : SingleAxisSpeedMultiplier;
            float roll = -ModInput.ApplyInversion(horizontalInput, ModConfig.InvertRoll);
            WallAttachmentAdjustment.AddRoll(roll * ModConfig.RotationSensitivity.Value * speed);
        }

        /// <summary>
        /// Turns the item placed on a surface for items by this frame's input the way a big item turns, around axes
        /// level with the surface.
        /// </summary>
        private static void TurnOnSurface(float horizontalInput, float verticalInput)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
                return;

            FurniturePlacement placement = FurniturePlacement.GetInstance();
            Vector3 up = placement.SurfaceUp;
            Vector3 tiltAxis = placement.GetTiltAxis(mainCamera.transform);
            float sensitivity = ModConfig.RotationSensitivity.Value;
            Vector3 rollAxis = Vector3.Cross(tiltAxis, up);
            float turnAngle = ModInput.ApplyInversion(horizontalInput, ModConfig.InvertTurn) * sensitivity;
            float rollAngle = -ModInput.ApplyInversion(horizontalInput, ModConfig.InvertRoll) * sensitivity;
            Quaternion turn = ModInput.TurnsInsteadOfRolls()
                ? Quaternion.AngleAxis(turnAngle, up)
                : Quaternion.AngleAxis(rollAngle, rollAxis);
            if (!ModInput.IsTiltLocked())
            {
                float tilt = ModInput.ApplyInversion(verticalInput, ModConfig.InvertVertical) * sensitivity;
                turn = Quaternion.AngleAxis(tilt, tiltAxis) * turn;
            }

            placement.Turn(turn);
        }
    }
}
