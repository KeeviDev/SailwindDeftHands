using BepInEx.Configuration;
using DeftHands.Api;
using DeftHands.Configuration;
using DeftHands.Patches;
using DeftHands.Utils;
using System;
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
            RotatingAtWall,
            Placing,
            PlacingFromHand,
            ReturningToHand,
            CourseLocked,
            Leveling,
            OnSurface,
            TurnedOnSurface
        }

        /// <summary>The features that work for the held item, whose keys a hint names.</summary>
        [Flags]
        private enum HintLines
        {
            None = 0,
            Rotation = 1,
            PushPull = 2,
            WallRoll = 4,
            WallTilt = 8,
            WallDepth = 16,
            Reset = 32
        }

        private static readonly Dictionary<HintKind, string> Hints = new Dictionary<HintKind, string>();

        private static bool areForController;

        private static bool arePlayStationNames;

        /// <summary>The controller's buttons <see cref="Hints"/> name.</summary>
        private static ControllerButton namedModifier;
        private static ControllerButton namedSecondary;
        private static ControllerButton namedReset;
        private static ControllerButton namedScrollDown;
        private static ControllerButton namedScrollUp;

        /// <summary>The features <see cref="Hints"/> name the keys of.</summary>
        private static HintLines namedLines;

        /// <summary>
        /// Gets whether the player rotates the held item or moves it with the controller's right stick, so that no
        /// hints show for it.
        /// </summary>
        public static bool IsHeldItemMoved =>
            RotationHandler.GetInstance().IsRotating || ControllerControls.Move != ControllerControls.StickMove.None;

        /// <summary>
        /// Rebuilds the hint after any setting in <paramref name="config"/> changes.
        /// </summary>
        public static void WatchSettings(ConfigFile config)
        {
            config.SettingChanged += (sender, args) => Hints.Clear();
        }

        /// <summary>
        /// Adds the hint for <paramref name="item"/> above the text in <paramref name="controlsText"/>, unless the
        /// game's controls text is off, the item is being rotated or draws nothing, or its rules say it uses the keys.
        /// Each line names the keys of a feature that works for the item (<see cref="GetLines"/>).
        /// </summary>
        public static void AddTo(TextMesh controlsText, PickupableItem item)
        {
            if (controlsText == null || !ShowsHintFor(item))
                return;

            AddAbove(controlsText, GetHint(GetKind(item), item));
        }

        /// <summary>
        /// Adds the hint for the held <paramref name="item"/> placed on a surface for items above the text in
        /// <paramref name="controlsText"/>, unless the game's controls text is off, the item is being rotated or is a
        /// compass locked to the course, or its rules say it uses the keys.
        /// </summary>
        public static void AddOnSurfaceTo(TextMesh controlsText, PickupableItem item)
        {
            if (controlsText == null
                || !Settings.controlsTextEnabled
                || !FurniturePlacement.IsPlacing(item)
                || IsHeldItemMoved
                || !IsRotatedWithLastDevice(item)
                || CompassAlignment.IsLockedToCourse(item)
                || ItemRuleBook.Says(item, rules => rules.UsesKeys))
                return;

            HintKind kind = FurniturePlacement.GetInstance().IsTurned ? HintKind.TurnedOnSurface : HintKind.OnSurface;
            AddAbove(controlsText, GetHint(kind, item));
        }

        /// <summary>
        /// Returns whether the device the player used last rotates the held <paramref name="item"/>: the keyboard and
        /// mouse always, a controller while its rotation buttons don't scroll the item.
        /// </summary>
        private static bool IsRotatedWithLastDevice(PickupableItem item)
        {
            return !LastInputDevice.IsController || ControllerControls.HasRotationButton(item);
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
                || IsHeldItemMoved
                || HeldItemVisibility.IsHidden(item)
                || ItemRuleBook.Says(item, rules => rules.UsesKeys))
                return false;

            return ExtendedHold.IsHeldLikeBig(item) || ShowsPlacingHint(item) || IsTiltedQuadrant(item);
        }

        /// <summary>
        /// Returns whether <paramref name="item"/> gets the hint for an item being hung: it
        /// <see cref="WallPlacement.TurnsOnWall"/>, or it is held in the hand, not like a big item, and
        /// <see cref="WallPlacement.IsBeingHung"/> while <see cref="WallPlacement.RollsForHanging"/> or
        /// <see cref="WallPlacement.SetsHangingDepth"/>.
        /// </summary>
        private static bool ShowsPlacingHint(PickupableItem item)
        {
            return WallPlacement.TurnsOnWall(item)
                || (!ExtendedHold.IsHeldLikeBig(item)
                    && WallPlacement.IsBeingHung(item)
                    && (WallPlacement.RollsForHanging(item) || WallPlacement.SetsHangingDepth(item)));
        }

        /// <summary>
        /// Returns whether the device the player used last rotates <paramref name="item"/> in the hand
        /// (<see cref="RotationHandler.RotatesInHand"/>), the controller also with the game's own controls while Right
        /// Stick Rotation is off.
        /// </summary>
        private static bool IsRotatedInHand(PickupableItem item)
        {
            bool isController = LastInputDevice.IsController;
            return RotationHandler.RotatesInHand(item, isController) || (isController && !ControllerControls.IsOn);
        }

        private static bool IsTiltedQuadrant(PickupableItem item)
        {
            return item is ShipItemQuadrant
                && !Mathf.Approximately(item.heldRotationOffset, PickupableItemUtils.GetPrefabHeldRotationOffset(item));
        }

        private static HintKind GetKind(PickupableItem item)
        {
            if (ShowsPlacingHint(item))
                return WallPlacement.TurnsOnWall(item) ? HintKind.Placing : HintKind.PlacingFromHand;

            if (!ExtendedHold.IsHeldLikeBig(item))
                return HintKind.Leveling;

            if (item.big)
                return IsHungWithController(item) ? HintKind.RotatingAtWall : HintKind.Rotating;

            return CompassAlignment.IsLockedToCourse(item) ? HintKind.CourseLocked : HintKind.ReturningToHand;
        }

        /// <summary>
        /// Returns whether the controller was used last and the held <paramref name="item"/>
        /// <see cref="WallPlacement.IsBeingHung"/>, where the controller's buttons set its depth and roll.
        /// </summary>
        private static bool IsHungWithController(PickupableItem item)
        {
            return LastInputDevice.IsController && WallPlacement.IsBeingHung(item);
        }

        /// <summary>
        /// Returns the hint of <paramref name="kind"/> for the held <paramref name="item"/> and the device the player
        /// used last.
        /// </summary>
        private static string GetHint(HintKind kind, PickupableItem item)
        {
            HintLines lines = GetLines(item);
            ForgetOutdatedHints(lines);
            if (!Hints.TryGetValue(kind, out string hint))
            {
                hint = Build(kind, lines);
                Hints[kind] = hint;
            }

            return hint;
        }

        /// <summary>
        /// Returns the features that work for the held <paramref name="item"/> with the device the player used last, as
        /// the settings and the item's rules decide.
        /// </summary>
        private static HintLines GetLines(PickupableItem item)
        {
            bool isRotated = IsRotatedWithLastDevice(item);
            bool isScrolled = !HeldItemScroll.LeavesScrollToItem(item);
            bool isTiltedOnWall = WallPlacement.AimsForHanging(item) && WallPlacement.TiltsForHanging(item);
            bool isPushed = ModConfig.PushPullEnabled && ItemRuleBook.Allows(item, rules => rules.PushPull);
            return LinesIf(isRotated && IsRotatedInHand(item), HintLines.Rotation)
                | LinesIf(isRotated && WallPlacement.RollsForHanging(item), HintLines.WallRoll)
                | LinesIf(isRotated && isTiltedOnWall, HintLines.WallTilt)
                | LinesIf(isScrolled && WallPlacement.SetsHangingDepth(item), HintLines.WallDepth)
                | LinesIf(isScrolled && isPushed, HintLines.PushPull)
                | LinesIf(RotationHandler.AllowsReset(item), HintLines.Reset);
        }

        private static HintLines LinesIf(bool condition, HintLines lines)
        {
            return condition ? lines : HintLines.None;
        }

        /// <summary>
        /// Clears <see cref="Hints"/> when they name another device, another type of controller, other controller
        /// buttons or other features than <paramref name="lines"/>.
        /// </summary>
        private static void ForgetOutdatedHints(HintLines lines)
        {
            bool isController = LastInputDevice.IsController;
            bool areOutdated = NoteChange(ref areForController, isController)
                | NoteChange(ref arePlayStationNames, isController && ControllerNames.ArePlayStation)
                | NoteChange(ref namedModifier, ControllerBindings.Modifier)
                | NoteChange(ref namedSecondary, ControllerBindings.Secondary)
                | NoteChange(ref namedReset, ControllerBindings.Reset)
                | NoteChange(ref namedScrollDown, ControllerInput.ScrollDownButton)
                | NoteChange(ref namedScrollUp, ControllerInput.ScrollUpButton)
                | NoteChange(ref namedLines, lines);
            if (areOutdated)
                Hints.Clear();
        }

        /// <summary>
        /// Sets <paramref name="noted"/> to <paramref name="current"/>, and returns whether that changed it.
        /// </summary>
        private static bool NoteChange<T>(ref T noted, T current)
        {
            if (EqualityComparer<T>.Default.Equals(noted, current))
                return false;

            noted = current;
            return true;
        }

        /// <summary>
        /// Returns the text of the hint of <paramref name="kind"/> with the lines of the features in
        /// <paramref name="shown"/>.
        /// </summary>
        private static string Build(HintKind kind, HintLines shown)
        {
            HintKeys keys = HintKeys.ForLastDevice();
            if (kind == HintKind.Leveling)
                return Shows(shown, HintLines.Reset) ? BuildLine(keys.Reset, "level") : "";

            if (kind == HintKind.Placing || kind == HintKind.PlacingFromHand)
                return BuildPlacingHint(keys, shown, kind == HintKind.PlacingFromHand);

            if (kind == HintKind.Rotating || kind == HintKind.RotatingAtWall)
                return BuildBigItemHint(keys, shown, kind == HintKind.RotatingAtWall);

            var lines = new List<string>();
            if (kind != HintKind.CourseLocked && (kind != HintKind.ReturningToHand || Shows(shown, HintLines.Rotation)))
                lines.Add(BuildLine(keys.Rotation, "rotate"));

            if (kind != HintKind.OnSurface && Shows(shown, HintLines.Reset))
                lines.Add(BuildLine(keys.Reset, kind == HintKind.TurnedOnSurface ? "reset" : "back to hand"));

            return JoinLines(lines);
        }

        private static bool Shows(HintLines shown, HintLines line)
        {
            return (shown & line) != HintLines.None;
        }

        private static string BuildBigItemHint(HintKeys keys, HintLines shown, bool isAtWall)
        {
            var lines = new List<string>();
            if (Shows(shown, HintLines.Rotation))
            {
                bool rollsAtWall = isAtWall && Shows(shown, HintLines.WallRoll);
                lines.Add(BuildLine(keys.GameTilt, "tilt"));
                lines.Add(BuildLine(keys.GameTurn, rollsAtWall ? "roll" : "turn"));
                bool turns = ModConfig.SwitchTurnRollAxes.Value;
                bool locksTiltWithoutSecondary = ModConfig.LockTilt.Value == TiltLock.WithoutAxisSwap;
                lines.Add(BuildLine(
                    keys.PrimaryRotation, locksTiltWithoutSecondary ? SideAxisName(turns) : "rotate"));
                lines.Add(BuildLine(
                    keys.SecondaryRotation, locksTiltWithoutSecondary ? "rotate" : SideAxisName(!turns)));
            }

            if (isAtWall && Shows(shown, HintLines.WallDepth))
                lines.Add(BuildLine(keys.Depth, "depth"));
            else if (Shows(shown, HintLines.PushPull))
                lines.Add(BuildLine(keys.PushPull, "push/pull"));

            if (Shows(shown, HintLines.Reset))
                lines.Add(BuildLine(keys.Reset, "reset"));

            return JoinLines(lines);
        }

        /// <summary>
        /// Returns the lines naming the keys that roll, tilt, set the depth of and reset an item being hung, for the
        /// features in <paramref name="shown"/>.
        /// </summary>
        private static string BuildPlacingHint(HintKeys keys, HintLines shown, bool isInHand)
        {
            var lines = new List<string>();
            bool tilts = Shows(shown, HintLines.WallTilt);
            if (isInHand && Shows(shown, HintLines.Rotation))
                lines.Add(BuildLine(keys.GameTilt, "tilt"));

            if (Shows(shown, HintLines.WallRoll))
            {
                bool rollsOnPrimaryKey = tilts || keys.PrimaryRotation.Length > 0;
                string rotationKeys = rollsOnPrimaryKey ? keys.PrimaryRotation : keys.SecondaryRotation;
                string rollButtons = isInHand ? keys.GameTurn : keys.GameTilt;
                lines.Add(BuildLine(rollButtons.Length > 0 ? rollButtons : rotationKeys, "roll"));
            }

            if (tilts)
                lines.Add(BuildLine(keys.SecondaryRotation, "tilt"));

            if (Shows(shown, HintLines.WallDepth))
                lines.Add(BuildLine(keys.Depth, "depth"));

            if (Shows(shown, HintLines.Reset))
                lines.Add(BuildLine(keys.Reset, "reset"));

            return JoinLines(lines);
        }

        private static string JoinLines(List<string> lines)
        {
            return string.Join("\n", lines.Where(line => line.Length > 0));
        }

        /// <summary>
        /// Returns the line for <paramref name="keys"/> and <paramref name="action"/>, or an empty string when
        /// <paramref name="keys"/> is empty.
        /// </summary>
        private static string BuildLine(string keys, string action)
        {
            return keys.Length == 0 ? "" : keys + " " + action;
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
