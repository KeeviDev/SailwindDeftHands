using BepInEx.Configuration;
using DeftHands.Configuration;
using DeftHands.Utils;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Adds the keys that rotate, push, pull and reset the held item to the game's controls text, for the way the item
    /// is held or placed.
    /// </summary>
    internal static class RotationControlsHint
    {
        private enum HintKind
        {
            Rotating,
            Placing,
            ReturningToHand,
            CourseLocked,
            Leveling,
            OnSurface,
            TurnedOnSurface
        }

        private static readonly Dictionary<HintKind, string> Hints = new Dictionary<HintKind, string>();

        /// <summary>
        /// Rebuilds the hint after any setting in <paramref name="config"/> changes.
        /// </summary>
        public static void WatchSettings(ConfigFile config)
        {
            config.SettingChanged += (sender, args) => Hints.Clear();
        }

        /// <summary>
        /// Adds the hint for <paramref name="item"/> above the text in <paramref name="controlsText"/>, unless the
        /// game's controls text is off or the item is being rotated or draws nothing. Each line names keys whose
        /// setting is on.
        /// </summary>
        public static void AddTo(TextMesh controlsText, PickupableItem item)
        {
            if (controlsText == null || !ShowsHintFor(item))
                return;

            AddAbove(controlsText, GetHint(GetKind(item)));
        }

        /// <summary>
        /// Adds the hint for the held <paramref name="item"/> placed on a surface for items above the text in
        /// <paramref name="controlsText"/>, unless the game's controls text is off, or the item is being rotated or is
        /// a compass locked to the course.
        /// </summary>
        public static void AddOnSurfaceTo(TextMesh controlsText, PickupableItem item)
        {
            if (controlsText == null
                || !Settings.controlsTextEnabled
                || !FurniturePlacement.IsPlacing(item)
                || RotationHandler.GetInstance().IsRotating
                || CompassAlignment.IsLockedToCourse(item))
                return;

            HintKind kind = FurniturePlacement.GetInstance().IsTurned ? HintKind.TurnedOnSurface : HintKind.OnSurface;
            AddAbove(controlsText, GetHint(kind));
        }

        private static void AddAbove(TextMesh controlsText, string hint)
        {
            if (hint.Length == 0)
                return;

            string text = controlsText.text;
            controlsText.text = text.Length == 0 ? hint : hint + "\n" + text;
        }

        private static bool ShowsHintFor(PickupableItem item)
        {
            if (!Settings.controlsTextEnabled
                || item == null
                || RotationHandler.GetInstance().IsRotating
                || HeldItemVisibility.IsHidden(item))
                return false;

            return ExtendedHold.IsHeldLikeBig(item) || ShowsPlacingHint(item) || IsTiltedQuadrant(item);
        }

        /// <summary>
        /// Returns whether <paramref name="item"/> gets the hint for an item being hung: it
        /// <see cref="WallPlacement.TurnsOnWall"/>, or it is held in the hand, not like a big item, and
        /// <see cref="WallPlacement.IsBeingHung"/> with Wall Attachment Rotation or Depth on.
        /// </summary>
        private static bool ShowsPlacingHint(PickupableItem item)
        {
            return WallPlacement.TurnsOnWall(item)
                || (!ExtendedHold.IsHeldLikeBig(item)
                    && WallPlacement.IsBeingHung(item)
                    && (ModConfig.WallAttachmentRotationEnabled.Value || ModConfig.WallAttachmentDepth.Value));
        }

        private static bool IsTiltedQuadrant(PickupableItem item)
        {
            return item is ShipItemQuadrant
                && !Mathf.Approximately(item.heldRotationOffset, PickupableItemUtils.GetPrefabHeldRotationOffset(item));
        }

        private static HintKind GetKind(PickupableItem item)
        {
            if (ShowsPlacingHint(item))
                return HintKind.Placing;

            if (!ExtendedHold.IsHeldLikeBig(item))
                return HintKind.Leveling;

            if (item.big)
                return HintKind.Rotating;

            return CompassAlignment.IsLockedToCourse(item) ? HintKind.CourseLocked : HintKind.ReturningToHand;
        }

        private static string GetHint(HintKind kind)
        {
            if (!Hints.TryGetValue(kind, out string hint))
            {
                hint = Build(kind);
                Hints[kind] = hint;
            }

            return hint;
        }

        private static string Build(HintKind kind)
        {
            if (kind == HintKind.Leveling)
                return BuildResetLine("level");

            if (kind == HintKind.Placing)
                return BuildPlacingHint();

            if (kind == HintKind.Rotating)
                return BuildBigItemHint();

            var lines = new List<string>();
            if (kind != HintKind.CourseLocked
                && (kind != HintKind.ReturningToHand || ModConfig.MouseRotationEnabled.Value))
                lines.Add(BuildRotationLine());

            if (kind == HintKind.TurnedOnSurface)
                lines.Add(BuildResetLine("reset"));
            else if (kind != HintKind.OnSurface)
                lines.Add(BuildResetLine("back to hand"));

            return JoinLines(lines);
        }

        private static string BuildBigItemHint()
        {
            var lines = new List<string>();
            if (ModConfig.MouseRotationEnabled.Value)
            {
                bool turns = ModConfig.SwitchTurnRollAxes.Value;
                bool locksTiltWithoutSecondary = ModConfig.LockTilt.Value == TiltLock.WithoutAxisSwap;
                lines.Add(BuildLine(RotationKeyName, locksTiltWithoutSecondary ? SideAxisName(turns) : "rotate"));
                lines.Add(BuildLine(SecondaryRotationKeys, locksTiltWithoutSecondary ? "rotate" : SideAxisName(!turns)));
            }

            if (ModConfig.PushPullEnabled)
                lines.Add(BuildLine(Combine(ModInput.PushPullNeedsModifierKey, "Scroll"), "push / pull"));

            lines.Add(BuildResetLine("reset"));
            return JoinLines(lines);
        }

        /// <summary>
        /// Returns the lines naming the keys that roll, tilt, set the depth of and reset an item being hung.
        /// </summary>
        private static string BuildPlacingHint()
        {
            var lines = new List<string>();
            bool tilts = FeatureGuard.IsOn(ModConfig.EasyWallHanging) && ModConfig.WallAttachmentTilt.Value;
            if (ModConfig.WallAttachmentRotationEnabled.Value)
            {
                bool rollsOnPrimaryKey = tilts || RotationKeyName.Length > 0;
                lines.Add(BuildLine(rollsOnPrimaryKey ? RotationKeyName : SecondaryRotationKeys, "roll"));
            }

            if (tilts)
                lines.Add(BuildLine(SecondaryRotationKeys, "tilt"));

            if (ModConfig.WallAttachmentDepth.Value)
                lines.Add(BuildLine(Combine(true, "Scroll"), "depth"));

            lines.Add(BuildResetLine("reset"));
            return JoinLines(lines);
        }

        /// <summary>
        /// Returns one line naming the keys that rotate a small item held like a big item: the rotation modifier key
        /// and the secondary rotation key, the latter in brackets when it works only together with the former.
        /// </summary>
        private static string BuildRotationLine()
        {
            string secondaryKey = NameOrEmpty(ModConfig.SecondaryRotationKey);
            if (ModConfig.SecondaryRotationWithModifierKey.Value
                && RotationKeyName.Length > 0
                && secondaryKey.Length > 0)
                return BuildLine(RotationKeyName + " (+" + secondaryKey + ")", "rotate");

            var usableKeys = new[] { RotationKeyName, SecondaryRotationKeys }.Where(keys => keys.Length > 0);
            return BuildLine(string.Join(" / ", usableKeys), "rotate");
        }

        private static string JoinLines(List<string> lines)
        {
            return string.Join("\n", lines.Where(line => line.Length > 0));
        }

        /// <summary>
        /// Returns a line naming the keys that reset the held item's orientation and <paramref name="action"/>, or an
        /// empty string when those keys can't be pressed.
        /// </summary>
        private static string BuildResetLine(string action)
        {
            string resetKey = NameOrEmpty(ModConfig.ResetOrientationKey);
            return BuildLine(Combine(ModConfig.ResetOrientationWithModifierKey.Value, resetKey), action);
        }

        /// <summary>
        /// Returns the line for <paramref name="keys"/> and <paramref name="action"/>, or an empty string when
        /// <paramref name="keys"/> is empty.
        /// </summary>
        private static string BuildLine(string keys, string action)
        {
            return keys.Length == 0 ? "" : keys + " " + action;
        }

        /// <summary>Gets the rotation modifier key's name, or an empty string when none is set.</summary>
        private static string ModifierKeyName => NameOrEmpty(ModConfig.RotationModifierKey);

        /// <summary>
        /// Gets the key that rotates an item on its primary axis, or an empty string when none is set or the rotation
        /// modifier key is also the secondary rotation key.
        /// </summary>
        private static string RotationKeyName =>
            ModifierKeyName == NameOrEmpty(ModConfig.SecondaryRotationKey) ? "" : ModifierKeyName;

        /// <summary>
        /// Gets the keys that rotate an item on its secondary axis, or an empty string when they can't be pressed.
        /// </summary>
        private static string SecondaryRotationKeys =>
            Combine(ModConfig.SecondaryRotationWithModifierKey.Value, NameOrEmpty(ModConfig.SecondaryRotationKey));

        /// <summary>
        /// Returns <paramref name="key"/>, after the rotation modifier key while <paramref name="needsModifierKey"/>
        /// and the two differ, or an empty string when a needed key isn't set.
        /// </summary>
        private static string Combine(bool needsModifierKey, string key)
        {
            if (!needsModifierKey || key.Length == 0 || key == ModifierKeyName)
                return key;

            return ModifierKeyName.Length == 0 ? "" : ModifierKeyName + " + " + key;
        }

        private static string NameOrEmpty(ConfigEntry<KeyboardShortcut> shortcut)
        {
            KeyCode key = shortcut.Value.MainKey;
            return key == KeyCode.None ? "" : NameOf(key);
        }

        private static string SideAxisName(bool turns)
        {
            return turns ? "turn" : "roll";
        }

        /// <summary>Returns the short name the hints give <paramref name="key"/>.</summary>
        public static string NameOf(KeyCode key)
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
