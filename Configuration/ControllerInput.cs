using System;
using UnityEngine;

namespace DeftHands.Configuration
{
    /// <summary>
    /// Reads the player's controller the way the game reads it. Everything reads as at rest while
    /// <see cref="IsEnabled"/> is false.
    /// </summary>
    internal static class ControllerInput
    {
        private const string LeftTriggerAxis = "Oculus_CrossPlatform_PrimaryIndexTrigger";

        private const string RightTriggerAxis = "Oculus_CrossPlatform_SecondaryIndexTrigger";

        /// <summary>Trigger travel beyond which the game takes a trigger for the scroll wheel.</summary>
        private const float MinTriggerTravel = 0.01f;

        /// <summary>
        /// The buttons in the order Unity numbers them, with none for the one the game opens its menu with.
        /// </summary>
        private static readonly ControllerButton[] NumberedButtons =
        {
            ControllerButton.A,
            ControllerButton.B,
            ControllerButton.X,
            ControllerButton.Y,
            ControllerButton.LB,
            ControllerButton.RB,
            ControllerButton.None,
            ControllerButton.Start,
            ControllerButton.LeftStick,
            ControllerButton.RightStick
        };

        /// <summary>
        /// Gets whether Deft Hands reads the controller: "controller enabled" is on in the game's settings, the game
        /// doesn't run in VR, and the controller support runs.
        /// </summary>
        public static bool IsEnabled =>
            GameInput.controllerEnabled
            && !Settings.VRLookEnabled
            && FeatureGuard.IsRunning(FeatureGuard.ControllerSupport);

        /// <summary>Gets how far the right stick is pushed, up to 1 to the right and up.</summary>
        public static Vector2 RightStick => new Vector2(
            ReadAxis(() => GameInput.GetSecondaryHorizontal()),
            ReadAxis(() => GameInput.GetSecondaryVertical()));

        /// <summary>Gets how far the left stick is pushed, up to 1 to the right and up.</summary>
        public static Vector2 LeftStick => new Vector2(
            ReadAxis(() => GameInput.GetPrimaryHorizontal()),
            ReadAxis(() => GameInput.GetPrimaryVertical()));

        /// <summary>
        /// Gets the button the game scrolls down with now: the one set in its controller bindings, or the left trigger
        /// while none is.
        /// </summary>
        public static ControllerButton ScrollDownButton =>
            GetBoundButtonOr(InputName.ScrollDown, ControllerButton.LT);

        /// <summary>
        /// Gets the button the game scrolls up with now: the one set in its controller bindings, or the right trigger
        /// while none is.
        /// </summary>
        public static ControllerButton ScrollUpButton => GetBoundButtonOr(InputName.ScrollUp, ControllerButton.RT);

        /// <summary>
        /// Gets whether the game's scroll input comes from the controller in this frame rather than from the scroll
        /// wheel or the scroll keys.
        /// </summary>
        public static bool IsScrollFromController =>
            (IsHeld(ScrollDownButton) || IsHeld(ScrollUpButton))
            && !Input.GetKey(GameInput.GetKeyCode(InputName.ScrollUp, input2: false, controller: false))
            && !Input.GetKey(GameInput.GetKeyCode(InputName.ScrollDown, input2: false, controller: false));

        public static bool IsHeld(ControllerButton button)
        {
            switch (button)
            {
                case ControllerButton.LT: return ReadAxis(() => Input.GetAxis(LeftTriggerAxis)) > MinTriggerTravel;
                case ControllerButton.RT: return ReadAxis(() => Input.GetAxis(RightTriggerAxis)) > MinTriggerTravel;
                default: return IsEnabled && Input.GetKey(GetKeyCode(button));
            }
        }

        /// <summary>
        /// Returns the axis value <paramref name="read"/> returns, or 0 while <see cref="IsEnabled"/> is false or when
        /// reading fails, which counts as an error of the controller support.
        /// </summary>
        private static float ReadAxis(Func<float> read)
        {
            if (!IsEnabled)
                return 0f;

            try
            {
                return read();
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.ControllerSupport, error);
                return 0f;
            }
        }

        /// <summary>
        /// Returns whether the game reads <paramref name="button"/> as its scroll wheel.
        /// </summary>
        public static bool IsScrollButton(ControllerButton button)
        {
            return button == ScrollDownButton || button == ScrollUpButton;
        }

        /// <summary>
        /// Returns whether <paramref name="input"/> is set to <paramref name="button"/> in the game's controller
        /// bindings.
        /// </summary>
        public static bool IsBoundTo(InputName input, ControllerButton button)
        {
            return button != ControllerButton.None && GetBoundButton(input) == button;
        }

        /// <summary>
        /// Returns the button <paramref name="input"/> is set to in the game's controller bindings now, or
        /// <see cref="ControllerButton.None"/> when it has none.
        /// </summary>
        public static ControllerButton GetBoundButton(InputName input)
        {
            KeyCode key = GameInput.GetControllerKeyCode(input);
            int number = key - (key < KeyCode.Joystick1Button0 ? KeyCode.JoystickButton0 : KeyCode.Joystick1Button0);
            return number >= 0 && number < NumberedButtons.Length ? NumberedButtons[number] : ControllerButton.None;
        }

        private static ControllerButton GetBoundButtonOr(InputName input, ControllerButton unbound)
        {
            ControllerButton button = GetBoundButton(input);
            return button == ControllerButton.None ? unbound : button;
        }

        /// <summary>
        /// Returns the key code of <paramref name="button"/>, or <see cref="KeyCode.None"/> for a trigger or none.
        /// </summary>
        private static KeyCode GetKeyCode(ControllerButton button)
        {
            int number = Array.IndexOf(NumberedButtons, button);
            return button == ControllerButton.None || number < 0
                ? KeyCode.None
                : KeyCode.JoystickButton0 + number;
        }
    }
}
