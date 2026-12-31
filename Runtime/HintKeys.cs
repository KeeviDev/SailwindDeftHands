using BepInEx.Configuration;
using DeftHands.Configuration;
using System.Linq;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Holds the names of the keys or controller buttons of each of Deft Hands' controls, as the hints show them. A
    /// control that can't be used has an empty name.
    /// </summary>
    internal sealed class HintKeys
    {
        private const string Scroll = "Scroll";

        /// <summary>What the hints call moving the controller's right stick up or down.</summary>
        private const string RightStick = "RS\u2195";

        /// <summary>
        /// Gets the name of what is held with a click on the device the player used last, or an empty string for none.
        /// </summary>
        public static string ClickModifier
        {
            get
            {
                return LastInputDevice.IsController
                    ? ControllerNames.InHints(ControllerBindings.Modifier)
                    : NameOrEmpty(ModConfig.RotationModifierKey);
            }
        }

        /// <summary>
        /// Gets what rotates an item on its primary axis; empty when it is also what rotates it on the secondary one.
        /// </summary>
        public string PrimaryRotation { get; private set; } = "";

        /// <summary>Gets what rotates an item on its secondary axis.</summary>
        public string SecondaryRotation { get; private set; } = "";

        /// <summary>Gets what rotates an item on either axis.</summary>
        public string Rotation { get; private set; } = "";

        /// <summary>
        /// Gets the scroll buttons that tilt an item, or roll one being hung, while the game's own controls rotate it;
        /// empty while the mod's do.
        /// </summary>
        public string GameTilt { get; private set; } = "";

        /// <summary>
        /// Gets the buttons that turn an item, or roll one being hung from the hand, while the game's own controls
        /// rotate it; empty while the mod's do.
        /// </summary>
        public string GameTurn { get; private set; } = "";

        /// <summary>Gets what pushes and pulls an item.</summary>
        public string PushPull { get; private set; } = "";

        /// <summary>Gets what sets how deep an item hangs.</summary>
        public string Depth { get; private set; } = "";

        /// <summary>Gets what resets an item.</summary>
        public string Reset { get; private set; } = "";

        /// <summary>Returns the names for the device the player used last.</summary>
        public static HintKeys ForLastDevice()
        {
            if (!LastInputDevice.IsController)
                return ForKeyboardAndMouse();

            return ControllerControls.IsOn ? ForController() : ForGameControls();
        }

        private static HintKeys ForKeyboardAndMouse()
        {
            string modifier = NameOrEmpty(ModConfig.RotationModifierKey);
            string secondary = NameOrEmpty(ModConfig.SecondaryRotationKey);
            string primary = modifier == secondary ? "" : modifier;
            bool needsModifier = ModConfig.SecondaryRotationWithModifierKey.Value;
            string secondaryKeys = Combine(modifier, secondary, needsModifier);
            return new HintKeys
            {
                PrimaryRotation = primary,
                SecondaryRotation = secondaryKeys,
                Rotation = needsModifier && primary.Length > 0 && secondary.Length > 0
                    ? primary + " (+" + secondary + ")"
                    : JoinAlternatives(primary, secondaryKeys),
                PushPull = Combine(modifier, Scroll, ModInput.PushPullNeedsModifierKey),
                Depth = Combine(modifier, Scroll, true),
                Reset = Combine(
                    modifier,
                    NameOrEmpty(ModConfig.ResetOrientationKey),
                    ModConfig.ResetOrientationWithModifierKey.Value)
            };
        }

        private static HintKeys ForController()
        {
            string modifier = ControllerNames.InHints(ControllerBindings.Modifier);
            string secondary = ControllerNames.InHints(ControllerBindings.Secondary);
            string primary = modifier == secondary ? "" : modifier;
            string both = primary.Length > 0 && secondary.Length > 0 ? primary + " + " + secondary : "";
            return new HintKeys
            {
                PrimaryRotation = primary,
                SecondaryRotation = secondary,
                Rotation = JoinAlternatives(primary, secondary),
                PushPull = both,
                Depth = both,
                Reset = Combine(modifier, ControllerNames.InHints(ControllerBindings.Reset), true)
            };
        }

        /// <summary>
        /// Returns the names for a controller while the game's own controls rotate the held item.
        /// </summary>
        private static HintKeys ForGameControls()
        {
            string modifier = ControllerNames.InHints(ControllerBindings.Modifier);
            string moveKeys = Combine(modifier, RightStick, true);
            string scrollButtons = JoinAlternatives(
                ControllerNames.InHints(ControllerInput.ScrollDownButton),
                ControllerNames.InHints(ControllerInput.ScrollUpButton));
            return new HintKeys
            {
                Rotation = modifier.Length > 0 && scrollButtons.Length > 0
                    ? "(" + modifier + "+) " + scrollButtons
                    : scrollButtons,
                GameTilt = scrollButtons,
                GameTurn = Combine(modifier, scrollButtons, true),
                PushPull = moveKeys,
                Depth = moveKeys,
                Reset = Combine(modifier, ControllerNames.InHints(ControllerBindings.Reset), true)
            };
        }

        private static string JoinAlternatives(params string[] keys)
        {
            return string.Join("/", keys.Where(key => key.Length > 0));
        }

        /// <summary>
        /// Returns <paramref name="key"/>, after <paramref name="modifier"/> while <paramref name="needsModifier"/> and
        /// the two differ, or an empty string when a needed key isn't set.
        /// </summary>
        private static string Combine(string modifier, string key, bool needsModifier)
        {
            if (!needsModifier || key.Length == 0 || key == modifier)
                return key;

            return modifier.Length == 0 ? "" : modifier + " + " + key;
        }

        private static string NameOrEmpty(ConfigEntry<KeyboardShortcut> shortcut)
        {
            KeyCode key = shortcut.Value.MainKey;
            return key == KeyCode.None ? "" : RotationControlsHint.NameOf(key);
        }
    }
}
