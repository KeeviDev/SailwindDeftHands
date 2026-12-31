using DeftHands.Configuration;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Tells whether the player last used the controller or the keyboard and mouse, for the controls hints.
    /// </summary>
    internal static class LastInputDevice
    {
        /// <summary>
        /// Change of a stick, from where it was last noted, that counts as using the controller.
        /// </summary>
        private const float MinStickChange = 0.3f;

        /// <summary>
        /// Seconds after the controller was used in which mouse movement doesn't count as using the mouse.
        /// </summary>
        private const float MouseIgnoreTime = 0.5f;

        private static Vector2 notedLeftStick;

        private static Vector2 notedRightStick;

        private static bool wereTriggersHeld;

        private static float lastControllerUseTime = float.NegativeInfinity;

        /// <summary>Gets whether the controller was used last.</summary>
        public static bool IsController { get; private set; }

        /// <summary>
        /// Notes the device used in this frame and makes the game's own hints follow it, while the game reads a
        /// controller. Must be called once a frame.
        /// </summary>
        public static void Update()
        {
            if (!ControllerInput.IsEnabled)
            {
                IsController = false;
                return;
            }

            bool isButtonPressed = IsAnyButtonPressed();
            if (HaveSticksMoved() | HaveTriggersMoved() | isButtonPressed)
            {
                if (!IsController)
                    ControllerNames.Refresh();

                IsController = true;
                lastControllerUseTime = Time.unscaledTime;
            }
            else if (Input.anyKeyDown
                || (HasMouseMoved() && Time.unscaledTime - lastControllerUseTime >= MouseIgnoreTime))
            {
                IsController = false;
            }

            GameState.lookingWithController = IsController;
        }

        private static bool IsAnyButtonPressed()
        {
            if (!Input.anyKeyDown)
                return false;

            for (KeyCode button = KeyCode.JoystickButton0; button <= KeyCode.JoystickButton19; button++)
            {
                if (Input.GetKeyDown(button))
                    return true;
            }

            return false;
        }

        private static bool HaveSticksMoved()
        {
            Vector2 leftStick = ControllerInput.LeftStick;
            Vector2 rightStick = ControllerInput.RightStick;
            if ((leftStick - notedLeftStick).magnitude < MinStickChange
                && (rightStick - notedRightStick).magnitude < MinStickChange)
                return false;

            notedLeftStick = leftStick;
            notedRightStick = rightStick;
            return true;
        }

        private static bool HaveTriggersMoved()
        {
            bool areHeld = ControllerInput.IsHeld(ControllerButton.LT) || ControllerInput.IsHeld(ControllerButton.RT);
            bool haveMoved = areHeld != wereTriggersHeld;
            wereTriggersHeld = areHeld;
            return haveMoved;
        }

        private static bool HasMouseMoved()
        {
            return Input.GetAxis("Mouse X") != 0f
                || Input.GetAxis("Mouse Y") != 0f
                || Input.GetAxis("Mouse ScrollWheel") != 0f;
        }
    }
}
