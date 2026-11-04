using BepInEx.Configuration;
using DeftHands.Configuration;
using System.Collections.Generic;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Shows the controls hint next to a carried big item: the rotation modifier key, the key combination that
    /// swaps to the other axis and the scroll wheel's push and pull, added to the game's controls text for the held
    /// item. While <see cref="WallPlacement.LocksRotationAxis"/>, the modifier key only rolls the item.
    /// </summary>
    internal static class RotationControlsHint
    {
        private static string hint;

        private static string placingHint;

        /// <summary>
        /// Rebuilds the hint after any setting in <paramref name="config"/> changes.
        /// </summary>
        public static void WatchSettings(ConfigFile config)
        {
            config.SettingChanged += (sender, args) =>
            {
                hint = null;
                placingHint = null;
            };
        }

        /// <summary>
        /// Adds the hint for <paramref name="item"/> after the text in <paramref name="controlsText"/>, unless the
        /// game's controls text is off, the item isn't big or the item is being rotated. Each line names keys whose
        /// setting is on.
        /// </summary>
        public static void AddTo(TextMesh controlsText, PickupableItem item)
        {
            if (controlsText == null || !ShowsHintFor(item))
                return;

            string itemHint = WallPlacement.LocksRotationAxis(item)
                ? placingHint ?? (placingHint = Build(true))
                : hint ?? (hint = Build(false));
            if (itemHint.Length == 0)
                return;

            string text = controlsText.text;
            controlsText.text = text.Length == 0 ? itemHint : text + "\n" + itemHint;
        }

        private static bool ShowsHintFor(PickupableItem item)
        {
            return Settings.controlsTextEnabled
                && item != null
                && item.big
                && !RotationHandler.GetInstance().IsRotating;
        }

        private static string Build(bool placing)
        {
            KeyCode modifierKey = ModConfig.RotationModifierKey.Value.MainKey;
            if (modifierKey == KeyCode.None)
                return "";

            var lines = new List<string>();
            if (placing)
                lines.Add(NameOf(modifierKey) + " roll");
            else if (ModConfig.MouseRotationEnabled.Value)
                lines.Add(BuildRotationLines(modifierKey));

            if (ModConfig.PushPullEnabled)
            {
                string scroll = ModInput.PushPullNeedsModifierKey ? NameOf(modifierKey) + " + Scroll" : "Scroll";
                lines.Add(scroll + " push / pull");
            }

            KeyCode resetKey = ModConfig.ResetOrientationKey.Value.MainKey;
            if (resetKey != KeyCode.None)
                lines.Add((ModConfig.ResetOrientationWithModifierKey.Value ? NameOf(modifierKey) + " + " : "")
                    + NameOf(resetKey) + " reset");

            return string.Join("\n", lines);
        }

        private static string BuildRotationLines(KeyCode modifierKey)
        {
            KeyCode swapKey = ModConfig.AxisSwapKey.Value.MainKey;
            bool switchesTurnAndRoll = ModConfig.SwitchTurnRollAxes.Value;
            bool locksTiltWithoutSwap = ModConfig.LockTilt.Value == TiltLock.WithoutAxisSwap;

            string action = locksTiltWithoutSwap ? SideAxisName(switchesTurnAndRoll) : "rotate";
            string text = NameOf(modifierKey) + " " + action;
            if (swapKey != KeyCode.None)
                text += "\n" + NameOf(modifierKey) + " + " + NameOf(swapKey) + " "
                    + (locksTiltWithoutSwap ? "rotate" : SideAxisName(!switchesTurnAndRoll));

            return text;
        }

        private static string SideAxisName(bool turns)
        {
            return turns ? "turn" : "roll";
        }

        private static string NameOf(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Mouse0: return "LMB";
                case KeyCode.Mouse1: return "RMB";
                case KeyCode.Mouse2: return "MMB";
                case KeyCode.LeftAlt: return "LAlt";
                case KeyCode.RightAlt: return "RAlt";
                case KeyCode.LeftControl: return "LCtrl";
                case KeyCode.RightControl: return "RCtrl";
                case KeyCode.LeftShift: return "LShift";
                case KeyCode.RightShift: return "RShift";
                default: return key.ToString();
            }
        }
    }
}
