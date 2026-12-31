using BepInEx.Configuration;

namespace DeftHands.Configuration
{
    /// <summary>
    /// Tells which controller buttons control the held item now. A setting on <see cref="ControllerButton.Default"/>
    /// follows the game's own controls, also when the player changes them during the game.
    /// </summary>
    internal static class ControllerBindings
    {
        /// <summary>
        /// Gets the modifier button, by default the one the game scrolls down with; while Right Stick Rotation is
        /// off, the one set for the game's "rotate held item".
        /// </summary>
        public static ControllerButton Modifier => ModConfig.RightStickRotation.Value
            ? Resolve(ModConfig.ControllerModifierButton, ControllerInput.ScrollDownButton)
            : ControllerInput.GetBoundButton(InputName.RotateH);

        /// <summary>
        /// Gets the secondary rotation button, by default the one the game scrolls up with, or
        /// <see cref="ControllerButton.None"/> while Right Stick Rotation is off.
        /// </summary>
        public static ControllerButton Secondary => ModConfig.RightStickRotation.Value
            ? Resolve(ModConfig.ControllerSecondaryButton, ControllerInput.ScrollUpButton)
            : ControllerButton.None;

        /// <summary>
        /// Gets the reset button, by default the one the game throws with, or <see cref="ControllerButton.None"/> while
        /// it is also the modifier or the secondary rotation button.
        /// </summary>
        public static ControllerButton Reset
        {
            get
            {
                ControllerButton button = Resolve(
                    ModConfig.ControllerResetButton, ControllerInput.GetBoundButton(InputName.Throw));
                return button == Modifier || button == Secondary ? ControllerButton.None : button;
            }
        }

        private static ControllerButton Resolve(ConfigEntry<ControllerButton> setting, ControllerButton gameButton)
        {
            return setting.Value == ControllerButton.Default ? gameButton : setting.Value;
        }
    }
}
