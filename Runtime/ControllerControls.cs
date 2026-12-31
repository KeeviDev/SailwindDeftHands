using DeftHands.Configuration;
using DeftHands.Patches;
using DeftHands.Utils;
using System;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Tells what the controller does with the held item. While Right Stick Rotation is on, the modifier and
    /// secondary rotation buttons let the right stick rotate it as the keys they stand for let the mouse, and both held
    /// together let the stick push and pull it or set how deep it hangs. While it is off, the game's scroll buttons
    /// rotate the item, and the modifier button alone lets the stick move it. The reset button with the modifier button
    /// resets it. A button the game scrolls with keeps scrolling an item that uses it, except while the stick moves it.
    /// </summary>
    internal static class ControllerControls
    {
        /// <summary>What the right stick does while the buttons that let it move the held item are held.</summary>
        public enum StickMove
        {
            None,
            PushPull,
            Depth
        }

        /// <summary>
        /// Seconds after the first rotation button in which the second still counts as pressed together with it.
        /// </summary>
        private const float PairTime = 0.1f;

        /// <summary>
        /// Most seconds the camera ignores the right stick after it moved the held item.
        /// </summary>
        private const float CameraReturnTime = 0.25f;

        /// <summary>
        /// Degrees per second a big item turns at with the stick pushed all the way, per unit of Controller Rotation
        /// Sensitivity.
        /// </summary>
        private const float TurnRatePerSensitivity = 90f;

        /// <summary>
        /// Mouse movement, in the game's mouse axis units, a second of the stick pushed all the way counts as.
        /// </summary>
        private const float MovementPerSecond = 720f;

        /// <summary>The dead zone the game applies to each axis of the stick.</summary>
        private const float GameDeadZone = 0.19f;

        private static int refreshedFrame = -1;

        private static bool isModifierDown;

        private static bool isSecondaryDown;

        private static bool areBothDown;

        /// <summary>Whether the buttons that let the right stick move the held item are held.</summary>
        private static bool areMoveButtonsDown;

        private static bool isResetDown;

        private static bool isResetPressed;

        /// <summary>Whether the game reads the reset button as up until it is released.</summary>
        private static bool isResetTaken;

        private static StickMove stickMove;

        /// <summary>The held item <see cref="stickMove"/> was chosen for.</summary>
        private static PickupableItem movedItem;

        /// <summary>Time.unscaledTime the first rotation button went down, while either is held.</summary>
        private static float firstDownTime;

        /// <summary>
        /// Whether the rotation buttons rotated or moved the held item since the first of them went down.
        /// </summary>
        private static bool haveHandledItem;

        private static float lastStickUseTime = float.NegativeInfinity;

        /// <summary>
        /// Gets whether Right Stick Rotation is on and Deft Hands reads the controller
        /// (<see cref="ControllerInput.IsEnabled"/>).
        /// </summary>
        public static bool IsOn => ModConfig.RightStickRotation.Value && ControllerInput.IsEnabled;

        /// <summary>
        /// Gets whether the modifier button is held to rotate the held item; false while Right Stick Rotation is
        /// off, the button is the scroll wheel of the item or both rotation buttons move it.
        /// </summary>
        public static bool IsModifierHeld
        {
            get
            {
                Refresh();
                return IsOn && isModifierDown && IsRotationButton(ControllerBindings.Modifier);
            }
        }

        /// <summary>
        /// Gets whether the secondary rotation button is held to rotate the held item; false while the button is the
        /// scroll wheel of the item or both rotation buttons move it.
        /// </summary>
        public static bool IsSecondaryHeld
        {
            get
            {
                Refresh();
                return isSecondaryDown && IsRotationButton(ControllerBindings.Secondary);
            }
        }

        /// <summary>
        /// Gets whether the modifier button is held without the secondary rotation button, for a press of the pickup
        /// button.
        /// </summary>
        public static bool IsClickModifierHeld
        {
            get
            {
                Refresh();
                return isModifierDown && !areBothDown;
            }
        }

        /// <summary>
        /// Gets whether the reset button went down this frame with the modifier button held.
        /// </summary>
        public static bool IsResetPressed
        {
            get
            {
                Refresh();
                return isResetPressed;
            }
        }

        /// <summary>
        /// Gets what the right stick does with the held item while both rotation buttons are held, or the modifier
        /// button while Right Stick Rotation is off, as chosen when the last of them went down.
        /// </summary>
        public static StickMove Move
        {
            get
            {
                Refresh();
                return stickMove;
            }
        }

        /// <summary>
        /// Gets the right stick's push with fine control near the middle, up to 1 to the right and up.
        /// </summary>
        public static Vector2 Stick
        {
            get
            {
                Vector2 stick = ControllerInput.RightStick;
                float push = Mathf.Min(stick.magnitude, 1f);
                return RestoreDirection(stick) * (push * push);
            }
        }

        /// <summary>
        /// Returns the direction the stick is really pushed in when the game reads it as <paramref name="stick"/>, with
        /// what its dead zone leaves of each axis stretched to the whole range.
        /// </summary>
        private static Vector2 RestoreDirection(Vector2 stick)
        {
            return new Vector2(Unstretch(stick.x), Unstretch(stick.y)).normalized;
        }

        private static float Unstretch(float axis)
        {
            return axis == 0f ? 0f : Mathf.Sign(axis) * Mathf.Lerp(GameDeadZone, 1f, Mathf.Abs(axis));
        }

        /// <summary>
        /// Gets the right stick's movement in this frame as mouse movement, in the game's mouse axis units; none while
        /// Right Stick Rotation is off.
        /// </summary>
        public static Vector2 StickMovement => IsOn ? Stick * (MovementPerSecond * Time.deltaTime) : Vector2.zero;

        /// <summary>Gets the degrees a big item turns per unit of <see cref="StickMovement"/>.</summary>
        public static float DegreesPerMovement =>
            ModConfig.ControllerRotationSensitivity.Value * TurnRatePerSensitivity / MovementPerSecond;

        /// <summary>
        /// Returns whether the press of the controller button <paramref name="input"/> is bound to resets the held item,
        /// so the game must not take it.
        /// </summary>
        public static bool TakesPress(InputName input)
        {
            Refresh();
            return isResetTaken && ControllerInput.IsBoundTo(input, ControllerBindings.Reset);
        }

        /// <summary>
        /// Returns whether the controller doesn't scroll the held <paramref name="item"/> in this frame: its scroll
        /// buttons rotate or move the item, did so since they went down, or may still be pressed together to move it.
        /// </summary>
        public static bool TakesControllerScroll(PickupableItem item)
        {
            Refresh();
            if (!IsOn || !AreScrollButtonsSet)
                return false;

            return RotatesWithScrollButtons(item)
                || haveHandledItem
                || (IsEitherDown && Time.unscaledTime - firstDownTime < PairTime && GetMove(item) != StickMove.None);
        }

        /// <summary>
        /// Returns whether the controller's buttons rotate the held <paramref name="item"/>: it
        /// <see cref="RotatesWithScrollButtons"/>, or neither rotation button is one the game scrolls with; while
        /// Right Stick Rotation is off, the item doesn't use the scroll wheel itself.
        /// </summary>
        public static bool HasRotationButton(PickupableItem item)
        {
            return IsOn ? !AreScrollButtonsSet || RotatesWithScrollButtons(item) : !UsesScroll(item);
        }

        /// <summary>
        /// Returns whether a rotation button the game scrolls with rotates the held <paramref name="item"/> rather than
        /// scrolls it: the item can be rotated where it is and doesn't use the scroll wheel itself.
        /// </summary>
        private static bool RotatesWithScrollButtons(PickupableItem item)
        {
            return item != null
                && !HeldItemVisibility.IsHidden(item)
                && !UsesScroll(item)
                && RotationHandler.CanRotate(item, isController: true);
        }

        /// <summary>
        /// Returns whether the camera must ignore the right stick: while the stick rotates or moves the held item, and
        /// then until it is back in the middle, for <see cref="CameraReturnTime"/> seconds at most.
        /// </summary>
        public static bool TakesStickFromCamera()
        {
            if (Move != StickMove.None
                || ((IsModifierHeld || IsSecondaryHeld) && RotationHandler.GetInstance().IsRotating))
            {
                lastStickUseTime = Time.unscaledTime;
                return true;
            }

            if (Time.unscaledTime - lastStickUseTime >= CameraReturnTime)
                return false;

            if (ControllerInput.RightStick != Vector2.zero)
                return true;

            lastStickUseTime = float.NegativeInfinity;
            return false;
        }

        /// <summary>Gets whether a rotation button is one the game scrolls with.</summary>
        private static bool AreScrollButtonsSet =>
            ControllerInput.IsScrollButton(ControllerBindings.Modifier)
            || ControllerInput.IsScrollButton(ControllerBindings.Secondary);

        private static bool IsEitherDown => isModifierDown || isSecondaryDown;

        private static bool IsRotationButton(ControllerButton button)
        {
            return stickMove == StickMove.None
                && (!ControllerInput.IsScrollButton(button) || RotatesWithScrollButtons(HeldItemTracker.CurrentItem));
        }

        /// <summary>
        /// Returns whether the scroll wheel belongs to <paramref name="item"/> as it is held now: its rules leave it to
        /// the item, or the item reacts to it itself and isn't held like a big item.
        /// </summary>
        private static bool UsesScroll(PickupableItem item)
        {
            return HeldItemScroll.LeavesScrollToItem(item)
                || (PickupableItemUtils.HasCustomOnScroll(item) && !ExtendedHold.IsHeldLikeBig(item));
        }

        /// <summary>
        /// Reads the buttons once a frame. They read as up in cursor menus and in the boat camera, where the game uses
        /// the triggers and the right stick itself.
        /// </summary>
        private static void Refresh()
        {
            if (refreshedFrame == Time.frameCount)
                return;

            refreshedFrame = Time.frameCount;
            try
            {
                ReadButtons(HeldItemTracker.CurrentItem);
            }
            catch (Exception error)
            {
                isModifierDown = isSecondaryDown = areBothDown = areMoveButtonsDown = false;
                isResetPressed = isResetTaken = false;
                haveHandledItem = false;
                stickMove = StickMove.None;
                FeatureGuard.ReportError(FeatureGuard.ControllerSupport, error);
            }
        }

        private static void ReadButtons(PickupableItem heldItem)
        {
            ControllerButton modifier = ControllerBindings.Modifier;
            ControllerButton secondary = ControllerBindings.Secondary;
            bool readsButtons = !GameState.inCursorMenu && !BoatCamera.on;
            bool wasEitherDown = IsEitherDown;
            bool wereMoveButtonsDown = areMoveButtonsDown;
            isModifierDown = readsButtons && ControllerInput.IsHeld(modifier);
            isSecondaryDown = readsButtons && ControllerInput.IsHeld(secondary);
            areBothDown = isModifierDown && isSecondaryDown && modifier != secondary;
            areMoveButtonsDown = IsOn ? areBothDown : isModifierDown;
            if (IsEitherDown && !wasEitherDown)
                firstDownTime = Time.unscaledTime;

            if (!areMoveButtonsDown)
                stickMove = StickMove.None;
            else if (!wereMoveButtonsDown || heldItem != movedItem)
                stickMove = GetMove(heldItem);

            movedItem = heldItem;
            haveHandledItem = IsEitherDown
                && (haveHandledItem || stickMove != StickMove.None || RotatesWithScrollButtons(heldItem));
            ReadResetButton(heldItem);
        }

        /// <summary>
        /// Returns what the right stick would do with the held <paramref name="item"/> with the buttons that let it
        /// move the item held: set how deep it hangs while it is being hung, or else push and pull it, as the scroll
        /// wheel does.
        /// </summary>
        private static StickMove GetMove(PickupableItem item)
        {
            if (item == null || HeldItemVisibility.IsHidden(item) || HeldItemScroll.LeavesScrollToItem(item))
                return StickMove.None;

            if (WallAttachmentAdjustment.CanSetDepth(item))
                return StickMove.Depth;

            bool canPushPull = ModConfig.PushPullEnabled
                && PushPullHandler.CanMove(item)
                && (!UsesScroll(item) || ExtendedHold.CanHoldLikeBig(item));
            return canPushPull ? StickMove.PushPull : StickMove.None;
        }

        /// <summary>
        /// Notes a press of the reset button with the modifier button held and takes the button from the game until it
        /// is released, also when the modifier button goes down after it.
        /// </summary>
        private static void ReadResetButton(PickupableItem heldItem)
        {
            bool wasDown = isResetDown;
            isResetDown = ControllerInput.IsHeld(ControllerBindings.Reset);
            isResetPressed = false;
            if (!isResetDown && !wasDown)
                isResetTaken = false;

            if (!isResetDown || isResetTaken || !isModifierDown || !TakesReset(heldItem))
                return;

            isResetTaken = true;
            isResetPressed = !wasDown;
            CancelThrow(heldItem.held);
        }

        private static bool TakesReset(PickupableItem item)
        {
            return item != null && item.held != null && RotationHandler.AllowsReset(item);
        }

        private static void CancelThrow(GoPointer holder)
        {
            if (GoPointerFields.CurrentThrowPower != null)
                GoPointerFields.CurrentThrowPower(holder) = 0f;
        }
    }
}
