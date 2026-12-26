using BepInEx.Configuration;
using DeftHands.Api;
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

        public static bool IsRotationModifierKeyHeld()
        {
            return IsMainKeyHeld(ModConfig.RotationModifierKey);
        }

        /// <summary>
        /// Returns whether the Rotation Modifier Key is held with no other keyboard or mouse key than the bindings of
        /// the game's pickup input, and the Left Ctrl Windows sends with AltGr while the modifier key is Right Alt.
        /// </summary>
        public static bool IsOnlyRotationModifierKeyHeldWithPickup()
        {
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
        /// on, with the Rotation Modifier Key held while <see cref="PushPullNeedsModifierKey"/>.
        /// </summary>
        public static bool IsPushPullScrollActive()
        {
            return ModConfig.PushPullEnabled && (!PushPullNeedsModifierKey || IsRotationModifierKeyHeld());
        }

        /// <summary>
        /// Returns whether the player holds a key that rotates <paramref name="item"/> with the mouse: the Rotation
        /// Modifier Key, or the Secondary Rotation Key on its own while <see cref="RotatesOnSecondaryAxis"/> and
        /// Secondary Rotation with Modifier Key is off.
        /// </summary>
        public static bool IsRotationKeyHeld(PickupableItem item)
        {
            return IsRotationModifierKeyHeld()
                || (!ModConfig.SecondaryRotationWithModifierKey.Value && RotatesOnSecondaryAxis(item));
        }

        public static bool IsSecondaryRotationKeyHeld()
        {
            return IsMainKeyHeld(ModConfig.SecondaryRotationKey);
        }

        /// <summary>
        /// Returns whether the Secondary Rotation Key is also one of the keys the player set for the game's
        /// <paramref name="input"/>.
        /// </summary>
        public static bool SharesSecondaryRotationKey(InputName input)
        {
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
        /// when Reset Orientation with Modifier Key is on.
        /// </summary>
        public static bool IsResetOrientationPressed()
        {
            return Input.GetKeyDown(ModConfig.ResetOrientationKey.Value.MainKey)
                && (!ModConfig.ResetOrientationWithModifierKey.Value || IsRotationModifierKeyHeld());
        }

        private static bool IsMainKeyHeld(ConfigEntry<KeyboardShortcut> shortcut)
        {
            return Input.GetKey(shortcut.Value.MainKey);
        }
    }
}
