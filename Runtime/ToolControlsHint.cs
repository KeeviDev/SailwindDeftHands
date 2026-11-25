using DeftHands.Utils;
using HarmonyLib;
using System;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Matches the controls text to what a held tool does: the pickup key's "place item" line shows for a tool aimed
    /// at a surface it works on exactly when a click places it there, and a hatchet aimed at an item it can chop gets
    /// a "chop" line on the use key where the game shows none.
    /// </summary>
    internal static class ToolControlsHint
    {
        private const string PlaceLine = "place item";

        private const string ChopLine = "chop";

        private static readonly AccessTools.FieldRef<LookUI, TextMesh> PickupKeyText =
            ReflectionUtils.FindFieldRef<LookUI, TextMesh>("textLicon");

        private static readonly AccessTools.FieldRef<LookUI, TextMesh> UseKeyText =
            ReflectionUtils.FindFieldRef<LookUI, TextMesh>("textRIcon");

        /// <summary>
        /// Matches <paramref name="controlsText"/> of <paramref name="lookUI"/> to the tool <paramref name="pointer"/>
        /// holds while it looks at <paramref name="button"/>, showing or hiding the keys to match: adds the place line
        /// to an empty pickup key line when <see cref="ToolAtFurniture.IsPlacedOnClick"/>, takes the game's place line
        /// out when the tool <see cref="ToolAtFurniture.IsAimedAtWork"/> without that, and adds the chop line to an
        /// empty use key line for a bought hatchet aimed at what it <see cref="ToolAtFurniture.CanWorkOn"/>.
        /// </summary>
        public static void MatchLookText(
            LookUI lookUI,
            TextMesh controlsText,
            GoPointer pointer,
            GoPointerButton button)
        {
            if (!Settings.controlsTextEnabled || controlsText == null || pointer == null)
                return;

            PickupableItem tool = pointer.GetHeldItem();
            MatchPlaceLine(lookUI, controlsText, tool);
            if (IsChoppingTarget(tool, button))
                AddChopLine(lookUI, controlsText);
        }

        private static void MatchPlaceLine(LookUI lookUI, TextMesh controlsText, PickupableItem tool)
        {
            if (PickupKeyText == null || !ToolAtFurniture.IsAimedAtWork(tool))
                return;

            string text = controlsText.text;
            bool isPlacedOnClick = ToolAtFurniture.IsPlacedOnClick(tool);
            if (isPlacedOnClick && text.StartsWith("\n", StringComparison.Ordinal))
            {
                controlsText.text = PlaceLine + text;
                PickupKeyText(lookUI).gameObject.SetActive(true);
            }
            else if (!isPlacedOnClick && text.StartsWith(PlaceLine + "\n", StringComparison.Ordinal))
            {
                controlsText.text = text.Substring(PlaceLine.Length);
                PickupKeyText(lookUI).gameObject.SetActive(false);
            }
        }

        private static bool IsChoppingTarget(PickupableItem tool, GoPointerButton button)
        {
            return tool is ShipItemAxe hatchet
                && hatchet.sold
                && ToolAtFurniture.CanWorkOn(hatchet, button);
        }

        /// <summary>
        /// Puts the chop line on the use key line of <paramref name="controlsText"/> and shows the use key, when that
        /// line is empty.
        /// </summary>
        private static void AddChopLine(LookUI lookUI, TextMesh controlsText)
        {
            string text = controlsText.text;
            if (UseKeyText == null || !(text.Length == 0 || text.EndsWith("\n", StringComparison.Ordinal)))
                return;

            controlsText.text = (text.Length == 0 ? "\n" : text) + ChopLine;
            UseKeyText(lookUI).gameObject.SetActive(true);
        }
    }
}
