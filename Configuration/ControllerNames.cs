using System;
using System.IO;
using System.Linq;

namespace DeftHands.Configuration
{
    /// <summary>
    /// Gives the controller's buttons the names the hints and the settings show, for the controller Controller Type is
    /// set to.
    /// </summary>
    internal static class ControllerNames
    {
        /// <summary>
        /// The environment variable that holds the path of the file in which Steam lists, for the game it starts, the
        /// controllers it passes on.
        /// </summary>
        private const string SteamControllerListVariable = "SteamVirtualGamepadInfo";

        /// <summary>How the line with the type of a PlayStation controller starts in Steam's list.</summary>
        private const string PlayStationType = "type=ps";

        /// <summary>The line with Sony's vendor id in Steam's list.</summary>
        private const string SonyVendor = "VID=0x054c";

        /// <summary>Whether Steam lists a PlayStation controller, or null until its list is read.</summary>
        private static bool? listsPlayStation;

        /// <summary>Gets whether the buttons go by their PlayStation names.</summary>
        public static bool ArePlayStation
        {
            get
            {
                switch (ModConfig.ControllerType.Value)
                {
                    case ControllerKind.PlayStation: return true;
                    case ControllerKind.Xbox: return false;
                    default: return listsPlayStation ?? (listsPlayStation = ReadSteamList()).Value;
                }
            }
        }

        /// <summary>
        /// Makes <see cref="ControllerKind.Auto"/> read Steam's list again the next time a name is needed.
        /// </summary>
        public static void Refresh()
        {
            listsPlayStation = null;
        }

        /// <summary>
        /// Returns the short name, coloured letter or coloured symbol the hints give <paramref name="button"/>, as rich
        /// text, or an empty string for none.
        /// </summary>
        public static string InHints(ControllerButton button)
        {
            switch (button)
            {
                case ControllerButton.None: return "";
                case ControllerButton.LeftStick: return ArePlayStation ? "L3" : "LS";
                case ControllerButton.RightStick: return ArePlayStation ? "R3" : "RS";
                default: return GetSymbol(button, isInHints: true) ?? InWords(button);
            }
        }

        /// <summary>
        /// Returns the name, coloured letter or coloured symbol Configuration Manager gives <paramref name="button"/>,
        /// as rich text.
        /// </summary>
        public static string InSettings(ControllerButton button)
        {
            return GetSymbol(button, isInHints: false) ?? InWords(button);
        }

        /// <summary>Returns the name of <paramref name="button"/> as plain text.</summary>
        public static string InWords(ControllerButton button)
        {
            return ArePlayStation ? InPlayStationWords(button) : InXboxWords(button);
        }

        /// <summary>
        /// Returns the coloured letter or symbol on the face button <paramref name="button"/>, or null for any other
        /// button.
        /// </summary>
        /// <param name="isInHints">Whether the symbol is for the hints rather than for Configuration Manager.</param>
        private static string GetSymbol(ControllerButton button, bool isInHints)
        {
            switch (button)
            {
                case ControllerButton.A: return ArePlayStation ? PlayStationSymbols.Cross : XboxSymbols.A;
                case ControllerButton.B: return ArePlayStation ? PlayStationSymbols.Circle : XboxSymbols.B;
                case ControllerButton.X: return ArePlayStation ? GetSquare(isInHints) : XboxSymbols.X;
                case ControllerButton.Y: return ArePlayStation ? PlayStationSymbols.Triangle : XboxSymbols.Y;
                default: return null;
            }
        }

        private static string GetSquare(bool isInHints)
        {
            return isInHints ? PlayStationSymbols.HintSquare : PlayStationSymbols.SettingsSquare;
        }

        private static string InXboxWords(ControllerButton button)
        {
            switch (button)
            {
                case ControllerButton.LeftStick: return "Left Stick";
                case ControllerButton.RightStick: return "Right Stick";
                default: return button.ToString();
            }
        }

        private static string InPlayStationWords(ControllerButton button)
        {
            switch (button)
            {
                case ControllerButton.A: return "Cross";
                case ControllerButton.B: return "Circle";
                case ControllerButton.X: return "Square";
                case ControllerButton.Y: return "Triangle";
                case ControllerButton.LB: return "L1";
                case ControllerButton.RB: return "R1";
                case ControllerButton.LT: return "L2";
                case ControllerButton.RT: return "R2";
                case ControllerButton.LeftStick: return "L3";
                case ControllerButton.RightStick: return "R3";
                case ControllerButton.Start: return "Options";
                default: return button.ToString();
            }
        }

        /// <summary>
        /// Returns whether Steam lists a PlayStation controller; false when the game wasn't started by Steam or the
        /// list can't be read.
        /// </summary>
        private static bool ReadSteamList()
        {
            string path = Environment.GetEnvironmentVariable(SteamControllerListVariable);
            if (string.IsNullOrEmpty(path))
                return false;

            try
            {
                return File.ReadLines(path).Any(IsAboutPlayStation);
            }
            catch (Exception error)
            {
                Plugin.Log.LogDebug("Could not read which controllers Steam passes on: " + error.Message);
                return false;
            }
        }

        private static bool IsAboutPlayStation(string line)
        {
            return line.StartsWith(PlayStationType, StringComparison.OrdinalIgnoreCase)
                || line.StartsWith(SonyVendor, StringComparison.OrdinalIgnoreCase);
        }
    }
}
