using BepInEx.Configuration;
using DeftHands.Api;
using DeftHands.Runtime;
using System;
using System.Linq;
using UnityEngine;

namespace DeftHands.Configuration
{
    /// <summary>
    /// Reads the mod's configurable keys and the settings that shape mouse movement. Only each shortcut's main key
    /// counts, whatever other keys are held with it.
    /// </summary>
    internal static class ModInput
    {
        /// <summary>
        /// The keyboard and mouse keys, without the lock keys, which read as held while they are toggled on.
        /// </summary>
        private static readonly KeyCode[] KeyboardAndMouseKeys = ((KeyCode[])Enum.GetValues(typeof(KeyCode)))
            .Where(key => key != KeyCode.None
                && key < KeyCode.JoystickButton0
                && key != KeyCode.CapsLock
                && key != KeyCode.Numlock
                && key != KeyCode.ScrollLock)
            .Distinct()
            .ToArray();

        /// <summary>
        /// Gets whether the Rotation Modifier Key or the controller's modifier button is set.
        /// </summary>
        public static bool HasRotationModifier =>
            ModConfig.RotationModifierKey.Value.MainKey != KeyCode.None
            || (ControllerInput.IsEnabled && ControllerBindings.Modifier != ControllerButton.None);

        /// <summary>
        /// Gets whether the player can reset the held item: the Reset Orientation Key is set, or the controller was
        /// used last (<see cref="LastInputDevice.IsController"/>) and both of its buttons that reset the item are set.
        /// </summary>
        public static bool HasReset =>
            ModConfig.ResetOrientationKey.Value.MainKey != KeyCode.None
            || (LastInputDevice.IsController
                && ControllerBindings.Modifier != ControllerButton.None
                && ControllerBindings.Reset != ControllerButton.None);

        /// <summary>
        /// Returns whether the Rotation Modifier Key is held, or the controller's modifier button to rotate the held
        /// item (<see cref="ControllerControls.IsModifierHeld"/>).
        /// </summary>
        public static bool IsRotationModifierKeyHeld()
        {
            return IsRotationModifierKeyHeld(isController: false) || IsRotationModifierKeyHeld(isController: true);
        }

        /// <summary>
        /// Returns whether the controller's modifier button is held to rotate the held item, or the Rotation Modifier
        /// Key while <paramref name="isController"/> is false.
        /// </summary>
        public static bool IsRotationModifierKeyHeld(bool isController)
        {
            return isController ? ControllerControls.IsModifierHeld : IsMainKeyHeld(ModConfig.RotationModifierKey);
        }

        /// <summary>
        /// Returns whether the Rotation Modifier Key or the controller's modifier button is held for a click.
        /// </summary>
        public static bool IsClickModifierHeld()
        {
            return IsMainKeyHeld(ModConfig.RotationModifierKey) || ControllerControls.IsClickModifierHeld;
        }

        /// <summary>
        /// Returns whether the controller's modifier button is held for a click, or the Rotation Modifier Key is held
        /// with no other keyboard or mouse key than the bindings of the game's pickup input, and the Left Ctrl Windows
        /// sends with AltGr while the modifier key is Right Alt.
        /// </summary>
        public static bool IsOnlyRotationModifierKeyHeldWithPickup()
        {
            if (ControllerControls.IsClickModifierHeld)
                return true;

            KeyCode modifierKey = ModConfig.RotationModifierKey.Value.MainKey;
            if (modifierKey == KeyCode.None || !Input.GetKey(modifierKey))
                return false;

            KeyCode pickupKey = GameInput.GetKeyCode(InputName.PickUp, input2: false, controller: false);
            KeyCode pickupKey2 = GameInput.GetKeyCode(InputName.PickUp, input2: true, controller: false);
            KeyCode pickupButton = GameInput.GetKeyCode(InputName.PickUp, input2: false, controller: true);
            bool isAltGrModifier = modifierKey == KeyCode.RightAlt || modifierKey == KeyCode.AltGr;
            foreach (KeyCode key in KeyboardAndMouseKeys)
            {
                bool isAllowed = key == modifierKey
                    || key == pickupKey
                    || key == pickupKey2
                    || key == pickupButton
                    || (isAltGrModifier && IsSentWithAltGr(key));
                if (!isAllowed && Input.GetKey(key))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Returns whether Windows reports <paramref name="key"/> held while the AltGr key is pressed: Right Alt, AltGr
        /// and the Left Ctrl sent with them.
        /// </summary>
        private static bool IsSentWithAltGr(KeyCode key)
        {
            return key == KeyCode.RightAlt || key == KeyCode.AltGr || key == KeyCode.LeftControl;
        }

        /// <summary>
        /// Gets whether the scroll wheel pushes and pulls the held item only while the Rotation Modifier Key is held:
        /// Push/Pull Control is set to scroll with the modifier key only, or Mouse Rotation Control is off
        /// and Legacy Rotation Control is on.
        /// </summary>
        public static bool PushPullNeedsModifierKey =>
            ModConfig.PushPullControl.Value == PushPullMode.ScrollWithModifierKeyOnly
            || (!ModConfig.MouseRotationEnabled.Value && ModConfig.LegacyRotationEnabled.Value);

        /// <summary>
        /// Returns whether the scroll wheel pushes and pulls the held item right now: Push/Pull Control is
        /// on, with the Rotation Modifier Key held while <see cref="PushPullNeedsModifierKey"/>. The controller's
        /// scroll buttons never do.
        /// </summary>
        public static bool IsPushPullScrollActive()
        {
            return ModConfig.PushPullEnabled
                && !ControllerInput.IsScrollFromController
                && (!PushPullNeedsModifierKey || IsRotationModifierKeyHeld());
        }

        /// <summary>
        /// Returns whether the scroll wheel, and not the controller, scrolls with the Rotation Modifier Key held.
        /// </summary>
        public static bool IsModifierScroll()
        {
            return !ControllerInput.IsScrollFromController && IsRotationModifierKeyHeld();
        }

        /// <summary>
        /// Returns whether the Secondary Rotation Key is held, or the controller's secondary rotation button to rotate
        /// the held item (<see cref="ControllerControls.IsSecondaryHeld"/>).
        /// </summary>
        public static bool IsSecondaryRotationKeyHeld()
        {
            return IsSecondaryRotationKeyHeld(isController: false) || IsSecondaryRotationKeyHeld(isController: true);
        }

        /// <summary>
        /// Returns whether the controller's secondary rotation button is held to rotate the held item, or the Secondary
        /// Rotation Key while <paramref name="isController"/> is false.
        /// </summary>
        public static bool IsSecondaryRotationKeyHeld(bool isController)
        {
            return isController ? ControllerControls.IsSecondaryHeld : IsMainKeyHeld(ModConfig.SecondaryRotationKey);
        }

        /// <summary>
        /// Returns whether the Secondary Rotation Key is also one of the keys the player set for the game's
        /// <paramref name="input"/>, or the controller's secondary rotation button is held and also the button set for
        /// it.
        /// </summary>
        public static bool SharesSecondaryRotationKey(InputName input)
        {
            if (ControllerControls.IsSecondaryHeld
                && ControllerInput.IsBoundTo(input, ControllerBindings.Secondary))
                return true;

            KeyCode secondaryKey = ModConfig.SecondaryRotationKey.Value.MainKey;
            return secondaryKey == GameInput.GetKeyCode(input, input2: false, controller: false)
                || secondaryKey == GameInput.GetKeyCode(input, input2: true, controller: false);
        }

        /// <summary>
        /// Returns whether the Secondary Rotation Key is held and rotates <paramref name="item"/> on its secondary axis,
        /// as the item's rules allow.
        /// </summary>
        public static bool RotatesOnSecondaryAxis(PickupableItem item)
        {
            return IsSecondaryRotationKeyHeld() && ItemRuleBook.Allows(item, rules => rules.AxisSwap);
        }

        /// <summary>
        /// Returns whether horizontal movement currently turns <paramref name="item"/> around the up axis instead of
        /// rolling it: Switch Turn/Roll Axes, or the side axis its rules give, flipped while
        /// <see cref="RotatesOnSecondaryAxis"/>.
        /// </summary>
        public static bool TurnsInsteadOfRolls(PickupableItem item)
        {
            bool turns = ItemRuleBook.TryGet(item, rules => rules.SideAxis, out RotationAxis axis)
                ? axis == RotationAxis.Turn
                : ModConfig.SwitchTurnRollAxes.Value;
            return turns ^ RotatesOnSecondaryAxis(item);
        }

        /// <summary>
        /// Returns whether vertical movement currently leaves <paramref name="item"/> at its tilt: Lock Tilt is On
        /// Secondary Rotation and <see cref="RotatesOnSecondaryAxis"/>, or Without Secondary Rotation and not.
        /// </summary>
        public static bool IsTiltLocked(PickupableItem item)
        {
            switch (ModConfig.LockTilt.Value)
            {
                case TiltLock.WithoutAxisSwap: return !RotatesOnSecondaryAxis(item);
                case TiltLock.OnAxisSwap: return RotatesOnSecondaryAxis(item);
                default: return false;
            }
        }

        /// <summary>
        /// Returns <paramref name="input"/>, reversed while <paramref name="invert"/> is on.
        /// </summary>
        public static float ApplyInversion(float input, ConfigEntry<bool> invert)
        {
            return invert.Value ? -input : input;
        }

        /// <summary>
        /// Returns whether the Reset Orientation Key went down this frame, together with the Rotation Modifier Key
        /// when Reset Orientation with Modifier Key is on, or the controller reset the held item
        /// (<see cref="ControllerControls.IsResetPressed"/>).
        /// </summary>
        public static bool IsResetOrientationPressed()
        {
            return ControllerControls.IsResetPressed
                || (Input.GetKeyDown(ModConfig.ResetOrientationKey.Value.MainKey)
                    && (!ModConfig.ResetOrientationWithModifierKey.Value || IsRotationModifierKeyHeld()));
        }

        private static bool IsMainKeyHeld(ConfigEntry<KeyboardShortcut> shortcut)
        {
            return Input.GetKey(shortcut.Value.MainKey);
        }
    }
}
