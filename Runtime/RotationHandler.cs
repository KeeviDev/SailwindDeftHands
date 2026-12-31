using DeftHands.Api;
using DeftHands.Configuration;
using DeftHands.Utils;
using System;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Rotates the held item with the mouse or the controller's right stick while a rotation key is held
    /// (<see cref="IsRotationKeyHeld"/>), optionally smoothed to make heavier items feel weighted.
    /// </summary>
    public class RotationHandler : MonoBehaviour
    {
        /// <summary>
        /// Speed, relative to big items, at which the mouse tilts small items in the hand and rolls them for hanging.
        /// </summary>
        private const float SmallItemMouseSpeed = 2f;

        /// <summary>Speed, relative to big items, at which the stick tilts a mug or bucket in the hand.</summary>
        private const float MugStickSpeed = 1.5f;

        /// <summary>Rotation, in degrees, below this on both axes is ignored.</summary>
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

        private readonly AxisSnapping axisSnapping = new AxisSnapping();

        private readonly OrientationReset orientationReset = new OrientationReset();

        /// <summary>Gets whether the held item is still easing into the pose the last reset gave it.</summary>
        public bool IsResetting => orientationReset.IsEasing;

        /// <summary>
        /// Gets whether the player is currently rotating the held item with the mouse or the controller's right stick
        /// where <see cref="TakesRotation"/>; never true for items with their own OnScroll behaviour that can't be held
        /// like a big item, unless placed on a surface for items, or for a compass locked to the course.
        /// </summary>
        public bool IsRotating => IsRotatedWith(isController: false) || IsRotatedWith(isController: true);

        /// <summary>
        /// Gets whether the held item gets no other input than its rotation: <see cref="IsRotating"/> with the rotation
        /// modifier key held.
        /// </summary>
        public bool BlocksOtherInput => IsRotating && ModInput.IsRotationModifierKeyHeld();

        private bool IsHoldingRotatableItem =>
            currentItem != null
            && currentItem.held != null
            && !HeldItemVisibility.IsHidden(currentItem)
            && (FurniturePlacement.IsPlacing(currentItem)
                || !PickupableItemUtils.HasCustomOnScroll(currentItem)
                || ExtendedHold.IsHeldLikeBig(currentItem)
                || ExtendedHold.CanHoldLikeBig(currentItem));

        /// <summary>
        /// Returns whether the player rotates the held item with a device now (<see cref="IsRotating"/>): the
        /// controller's right stick, or the mouse while <paramref name="isController"/> is false.
        /// </summary>
        private bool IsRotatedWith(bool isController)
        {
            return IsRotationKeyHeld(currentItem, isController)
                && IsHoldingRotatableItem
                && TakesRotation(currentItem, isController)
                && !CompassAlignment.IsLockedToCourse(currentItem);
        }

        /// <summary>
        /// Returns whether the player holds a key that rotates <paramref name="item"/> with the mouse, or a button that
        /// rotates it with the right stick while <paramref name="isController"/>: the Rotation Modifier Key, or the
        /// Secondary Rotation Key on its own, unless Secondary Rotation with Modifier Key is on for the keyboard, while
        /// <see cref="ModInput.RotatesOnSecondaryAxis"/> or <see cref="WallAttachmentAdjustment.TakesTiltInput"/>.
        /// </summary>
        private static bool IsRotationKeyHeld(PickupableItem item, bool isController)
        {
            return ModInput.IsRotationModifierKeyHeld(isController)
                || (ModInput.IsSecondaryRotationKeyHeld(isController)
                    && (isController || !ModConfig.SecondaryRotationWithModifierKey.Value)
                    && (ModInput.RotatesOnSecondaryAxis(item) || WallAttachmentAdjustment.TakesTiltInput(item)));
        }

        /// <summary>
        /// Returns whether the mouse, or the right stick while <paramref name="isController"/>, turns the held
        /// <paramref name="item"/> where it is now with a rotation key held, unless its rules pause it or say it uses
        /// the keys: always on a surface for items it is placed on or shown at (<see cref="IsAtSurface"/>); on its wall
        /// while <see cref="WallPlacement.TurnsOnWall"/>, while <see cref="WallPlacement.RollsForHanging"/> or
        /// <see cref="WallAttachmentAdjustment.TakesTiltInput"/>; in the hand while <see cref="RotatesInHand"/>, or for
        /// an item being hung while <see cref="WallAttachmentRoll.IsActive"/>.
        /// </summary>
        private static bool TakesRotation(PickupableItem item, bool isController)
        {
            return CanRotate(item, isController)
                && (IsAtSurface(item)
                    || !WallPlacement.TurnsOnWall(item)
                    || WallPlacement.RollsForHanging(item)
                    || WallAttachmentAdjustment.TakesTiltInput(item));
        }

        /// <summary>
        /// Returns whether some rotation key lets the player turn the held <paramref name="item"/> where it is now with
        /// the mouse, or with the controller's right stick while <paramref name="isController"/>.
        /// </summary>
        public static bool CanRotate(PickupableItem item, bool isController)
        {
            if (ItemRuleBook.IsPaused(item) || ItemRuleBook.Says(item, rules => rules.UsesKeys))
                return false;

            if (IsAtSurface(item))
                return true;

            if (WallPlacement.TurnsOnWall(item))
                return WallPlacement.RollsForHanging(item) || WallPlacement.TiltsForHanging(item);

            return RotatesInHand(item, isController)
                || (WallAttachmentRoll.IsActive && WallPlacement.IsBeingHung(item));
        }

        /// <summary>
        /// Returns whether the mouse, or the controller's right stick while <paramref name="isController"/>, rotates
        /// <paramref name="item"/> in the hand: Mouse Rotation Control, or Right Stick Rotation, is on, the item's rules
        /// allow it, and they don't leave its pose to the item.
        /// </summary>
        public static bool RotatesInHand(PickupableItem item, bool isController)
        {
            bool isOn = isController ? ControllerControls.IsOn : ModConfig.MouseRotationEnabled.Value;
            return isOn
                && ItemRuleBook.Allows(item, rules => rules.MouseRotation)
                && !ItemRuleBook.Says(item, rules => rules.OwnsPose);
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
            axisSnapping.Reset();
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
            NoteInputDevice();
            try
            {
                ResetOrRotate();
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.Core, error);
            }
        }

        private static void NoteInputDevice()
        {
            try
            {
                LastInputDevice.Update();
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.ControllerSupport, error);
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
                && (IsHoldingRotatableItem || CompassAlignment.IsLockedToCourse(currentItem))
                && ResetsHeldItem())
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

            Vector2 input = ReadInput();
            if (Mathf.Abs(input.x) < MinAppliedInput && Mathf.Abs(input.y) < MinAppliedInput)
                return;

            if (ItemRuleBook.HandlesRotation(currentItem, input))
                return;

            if (FurniturePlacement.IsPlacing(currentItem))
            {
                TurnOnSurface(currentItem, input.x, input.y);
                DeftHandsApi.RaiseRotated(currentItem);
            }
            else if (ToolAtFurniture.CanStartPlacing(currentItem))
            {
                ToolAtFurniture.StartPlacingAsShown(currentItem);
            }
            else if (!rotatesOnSurface)
            {
                if (!KeepsInHand(currentItem) && ExtendedHold.GetInstance().TryHoldLikeBig(currentItem))
                    FurniturePlacement.GetInstance().ForgetRotation();

                RotateHeldItem(input.x, input.y);
                DeftHandsApi.RaiseRotated(currentItem);
            }
        }

        /// <summary>
        /// Returns whether the current stroke leaves the small <paramref name="item"/> in the hand: the item
        /// <see cref="DecidesInHand"/> and the stroke's direction is undecided or up/down.
        /// </summary>
        private bool KeepsInHand(PickupableItem item)
        {
            return DecidesInHand(item)
                && (axisSnapping.Axis == AxisSnapping.StrokeAxis.Undecided
                    || axisSnapping.Axis == AxisSnapping.StrokeAxis.Vertical);
        }

        /// <summary>
        /// Returns whether the stroke decides if the small <paramref name="item"/> stays in the hand: the item isn't
        /// held like a big item yet but can be, and it <see cref="PickupableItemUtils.TiltsInHand"/>.
        /// </summary>
        private static bool DecidesInHand(PickupableItem item)
        {
            return !ExtendedHold.IsHeldLikeBig(item)
                && ExtendedHold.CanHoldLikeBig(item)
                && PickupableItemUtils.TiltsInHand(item);
        }

        /// <summary>
        /// Returns whether the rules of <paramref name="item"/> leave the reset key to Deft Hands: they allow resetting
        /// and say neither that the item uses the keys nor that it sets its own pose.
        /// </summary>
        public static bool AllowsReset(PickupableItem item)
        {
            return ItemRuleBook.AllowsInput(item, rules => rules.Reset)
                && !ItemRuleBook.Says(item, rules => rules.OwnsPose);
        }

        /// <summary>
        /// Returns whether the reset key resets the held item: <see cref="AllowsReset"/>, and none of the reset
        /// handlers of its rules reset it instead.
        /// </summary>
        private bool ResetsHeldItem()
        {
            return AllowsReset(currentItem) && !ItemRuleBook.Says(currentItem, rules => rules.HandleReset);
        }

        /// <summary>
        /// Returns the degrees the player turns the held item by in this frame, left/right and up/down: with the
        /// controller's stick while it is pushed and the controller's button rotates the item, or else with the mouse
        /// where it can rotate the item, at the sensitivity of the device, as <see cref="AxisSnapping"/> lets it
        /// through, smoothed according to the item's weight when rotation inertia is enabled.
        /// </summary>
        private Vector2 ReadInput()
        {
            Vector2 movement = IsRotatedWith(isController: true) ? ControllerControls.StickMovement : Vector2.zero;
            float degreesPerMovement = ControllerControls.DegreesPerMovement;
            if (movement == Vector2.zero && CanRotate(currentItem, isController: false))
            {
                movement = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
                degreesPerMovement = ModConfig.RotationSensitivity.Value;
            }

            Vector2 snapped = axisSnapping.Filter(movement, DecidesInHand(currentItem));
            return inertia.Apply(snapped * degreesPerMovement, currentItem);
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
        public static bool IsAtSurface(PickupableItem item)
        {
            return FurniturePlacement.IsPlacing(item) || ToolAtFurniture.CanStartPlacing(item);
        }

        private void EndRotation()
        {
            wasRotating = false;
            inertia.Reset();
            axisSnapping.Reset();
            if (WallAttachmentRoll.IsScrolled)
                return;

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
            DeftHandsApi.RaiseResetStarted(currentItem);
        }

        /// <summary>
        /// Applies this frame's input, in degrees, to the held item's rotation, as to a big item for an item held like
        /// one, on the axes its rules and Lock Tilt allow; Lock Tilt applies to a small item in the hand only while
        /// <see cref="ExtendedHold.IsEnabled"/>, and only an item that <see cref="PickupableItemUtils.TiltsInHand"/>
        /// tilts there, through <see cref="HeldItemTilt"/>.
        /// Horizontal movement on the roll axis also rolls wall-attachable small items for attaching; while
        /// <see cref="RotatesInHand"/> is false, that roll is all the input does. While
        /// <see cref="WallPlacement.TurnsOnWall"/>, the input tilts the item to its surface while
        /// <see cref="WallAttachmentAdjustment.TakesTiltInput"/>, and otherwise only horizontal movement rolls it
        /// around its surface's normal while <see cref="WallPlacement.RollsForHanging"/>.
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
                if (WallPlacement.RollsForHanging(currentItem))
                    TurnAroundSurfaceAxis(horizontalInput);
                return;
            }

            Camera mainCamera = Camera.main;
            if (mainCamera == null)
                return;

            bool turnsInHand = RotatesInHand(currentItem, IsRotatedWith(isController: true));
            float tiltInput = turnsInHand && ItemRuleBook.Allows(currentItem, rules => rules.Tilt)
                ? ModInput.ApplyInversion(verticalInput, ModConfig.InvertVertical)
                : 0f;
            bool turnsInsteadOfRolling = turnsInHand && ModInput.TurnsInsteadOfRolls(currentItem);
            float sideInput = !turnsInHand || TakesSideInput(currentItem, turnsInsteadOfRolling) ? horizontalInput : 0f;

            if (WallAttachmentRoll.IsActive && !currentItem.big)
            {
                float roll = -ModInput.ApplyInversion(horizontalInput, ModConfig.InvertRoll);
                WallAttachmentRoll.AddRollInput(roll * GetSmallItemSpeed());
            }

            if (ExtendedHold.IsHeldLikeBig(currentItem))
            {
                BigItemRotation.Rotate(currentItem, mainCamera, sideInput, tiltInput, turnsInsteadOfRolling);
            }
            else if (PickupableItemUtils.TiltsInHand(currentItem)
                && (!ExtendedHold.IsEnabled || !ModInput.IsTiltLocked(currentItem)))
            {
                HeldItemTilt.Add(currentItem, tiltInput * GetSmallItemSpeed());
            }
        }

        /// <summary>
        /// Returns the speed, relative to big items, at which the device that rotates the held small item now tilts it
        /// in the hand and rolls it for hanging.
        /// </summary>
        private float GetSmallItemSpeed()
        {
            if (!IsRotatedWith(isController: true))
                return SmallItemMouseSpeed;

            return MugPose.IsMugOrBucket(currentItem) ? MugStickSpeed : 1f;
        }

        /// <summary>
        /// Returns whether the rules of <paramref name="item"/> let horizontal movement drive the axis it drives now:
        /// the turn while <paramref name="turns"/>, the roll otherwise.
        /// </summary>
        private static bool TakesSideInput(PickupableItem item, bool turns)
        {
            return turns
                ? ItemRuleBook.Allows(item, rules => rules.Turn)
                : ItemRuleBook.Allows(item, rules => rules.Roll);
        }

        /// <summary>
        /// Tilts the held item being hung to its surface: <paramref name="horizontalInput"/> degrees around the axis
        /// running up the surface, <paramref name="verticalInput"/> degrees around the axis running across it.
        /// </summary>
        private static void TiltToSurface(float horizontalInput, float verticalInput)
        {
            WallAttachmentAdjustment.AddTilt(
                -ModInput.ApplyInversion(horizontalInput, ModConfig.InvertHangingTurn),
                ModInput.ApplyInversion(verticalInput, ModConfig.InvertVertical));
        }

        /// <summary>
        /// Rolls the held item being hung around its surface's normal by <paramref name="horizontalInput"/> degrees, a
        /// small item at <see cref="GetSmallItemSpeed"/>.
        /// </summary>
        private void TurnAroundSurfaceAxis(float horizontalInput)
        {
            float speed = currentItem.big ? 1f : GetSmallItemSpeed();
            float roll = -ModInput.ApplyInversion(horizontalInput, ModConfig.InvertRoll);
            WallAttachmentAdjustment.AddRoll(roll * speed);
        }

        /// <summary>
        /// Turns <paramref name="item"/>, placed on a surface for items, by this frame's input, in degrees, the way a
        /// big item turns, around axes level with the surface, on the axes its rules allow.
        /// </summary>
        private static void TurnOnSurface(PickupableItem item, float horizontalInput, float verticalInput)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
                return;

            FurniturePlacement placement = FurniturePlacement.GetInstance();
            Vector3 up = placement.SurfaceUp;
            Vector3 tiltAxis = placement.GetTiltAxis(mainCamera.transform);
            Vector3 rollAxis = Vector3.Cross(tiltAxis, up);
            float turnAngle = ModInput.ApplyInversion(horizontalInput, ModConfig.InvertTurn);
            float rollAngle = -ModInput.ApplyInversion(horizontalInput, ModConfig.InvertRoll);
            bool turns = ModInput.TurnsInsteadOfRolls(item);
            Quaternion turn = !TakesSideInput(item, turns)
                ? Quaternion.identity
                : turns
                    ? Quaternion.AngleAxis(turnAngle, up)
                    : Quaternion.AngleAxis(rollAngle, rollAxis);
            if (!ModInput.IsTiltLocked(item) && ItemRuleBook.Allows(item, rules => rules.Tilt))
            {
                float tilt = ModInput.ApplyInversion(verticalInput, ModConfig.InvertVertical);
                turn = Quaternion.AngleAxis(tilt, tiltAxis) * turn;
            }

            placement.Turn(turn);
        }
    }
}
