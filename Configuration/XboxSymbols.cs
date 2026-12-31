using DeftHands.Utils;

namespace DeftHands.Configuration
{
    /// <summary>
    /// Holds the letters of the Xbox face buttons in their colours, as rich text for the game's hints and for
    /// Configuration Manager.
    /// </summary>
    internal static class XboxSymbols
    {
        public static readonly string A = RichText.InColor("A", "6fcf4f");

        public static readonly string B = RichText.InColor("B", "ff5a50");

        public static readonly string X = RichText.InColor("X", "4da6ff");

        public static readonly string Y = RichText.InColor("Y", "ffd800");
    }
}
