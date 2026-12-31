namespace DeftHands.Utils
{
    /// <summary>
    /// Wraps text in Unity's rich text tags.
    /// </summary>
    internal static class RichText
    {
        /// <param name="color">The colour as six hexadecimal digits: red, green, blue.</param>
        public static string InColor(string text, string color)
        {
            return "<color=#" + color + ">" + text + "</color>";
        }

        /// <param name="fontSize">The font size, in place of the one the text is drawn at.</param>
        public static string InSize(string text, int fontSize)
        {
            return "<size=" + fontSize + ">" + text + "</size>";
        }
    }
}
