using DeftHands.Utils;
using UnityEngine;

namespace DeftHands.Configuration
{
    /// <summary>
    /// Holds the symbols of the PlayStation face buttons in their colours, as rich text for the game's hints and for
    /// Configuration Manager.
    /// </summary>
    internal static class PlayStationSymbols
    {
        /// <summary>The font the hints and Configuration Manager draw the symbols in.</summary>
        private const string FontName = "Arial";

        /// <summary>The font size of the game's hints.</summary>
        private const int HintFontSize = 60;

        /// <summary>The font size of Configuration Manager's buttons.</summary>
        private const int SettingsFontSize = 13;

        /// <summary>
        /// Height of the square in Configuration Manager relative to the other symbols; its lists cut off a taller one.
        /// </summary>
        private const float SettingsSquareHeight = 0.75f;

        /// <summary>The Cyrillic letter Ha, a cross as tall as a capital letter.</summary>
        private const char CrossCharacter = '\u0425';

        /// <summary>The Cyrillic letter O, a circle as tall as a capital letter.</summary>
        private const char CircleCharacter = '\u041e';

        /// <summary>The Greek letter Delta, a triangle as tall as a capital letter.</summary>
        private const char TriangleCharacter = '\u0394';

        /// <summary>The white square, smaller than a capital letter.</summary>
        private const char SquareCharacter = '\u25a1';

        private static readonly float SquareScale = MeasureSquareScale();

        public static readonly string Cross = RichText.InColor(CrossCharacter.ToString(), "7cb2e8");

        public static readonly string Circle = RichText.InColor(CircleCharacter.ToString(), "ff6666");

        public static readonly string Triangle = RichText.InColor(TriangleCharacter.ToString(), "40e2a0");

        /// <summary>The square as tall as the other symbols in the hints.</summary>
        public static readonly string HintSquare = MakeSquare(HintFontSize, 1f);

        /// <summary>The square for Configuration Manager.</summary>
        public static readonly string SettingsSquare = MakeSquare(SettingsFontSize, SettingsSquareHeight);

        /// <summary>
        /// Returns the square <paramref name="relativeHeight"/> times as tall as the cross is at
        /// <paramref name="fontSize"/>.
        /// </summary>
        private static string MakeSquare(int fontSize, float relativeHeight)
        {
            int squareFontSize = Mathf.RoundToInt(fontSize * SquareScale * relativeHeight);
            return RichText.InColor(RichText.InSize(SquareCharacter.ToString(), squareFontSize), "ff69f8");
        }

        /// <summary>
        /// Returns how many times larger the square's font size must be for it to be as tall as the cross, or 1 when
        /// the font can't be measured.
        /// </summary>
        private static float MeasureSquareScale()
        {
            Font font = Font.CreateDynamicFontFromOSFont(FontName, HintFontSize);
            if (font == null)
                return 1f;

            font.RequestCharactersInTexture(new string(new[] { CrossCharacter, SquareCharacter }), HintFontSize);
            bool isMeasured = font.GetCharacterInfo(CrossCharacter, out CharacterInfo cross, HintFontSize)
                & font.GetCharacterInfo(SquareCharacter, out CharacterInfo square, HintFontSize);
            Object.Destroy(font);
            return isMeasured && cross.glyphHeight > 0 && square.glyphHeight > 0
                ? (float)cross.glyphHeight / square.glyphHeight
                : 1f;
        }
    }
}
