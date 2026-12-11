using DeftHands.Api;
using System;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Shows, above the game's pickup line for a wall-attachable item that hangs where it was not hung since the save
    /// loaded, the line for picking it up as it hangs with the rotation modifier key held
    /// (<see cref="ModifierClickLine"/>).
    /// </summary>
    internal static class HungPickupHint
    {
        private const string Line = "pick up as hung";

        private const string PickupLine = "pick up\n";

        /// <summary>
        /// Adds the line for picking up the item <paramref name="button"/> stands for as it hangs above the pickup line
        /// in <paramref name="controlsText"/> of <paramref name="lookUI"/>, with the keys next to it, when
        /// <paramref name="pointer"/> holds nothing, the item <see cref="HungItemPose.HangsSinceLoad"/>, the game shows
        /// its pickup line, <see cref="WallPlacement.AdjustsHangingPose"/>, and the item's rules allow the line and
        /// restoring the hung pose.
        /// </summary>
        public static void AddToLookText(
            LookUI lookUI,
            TextMesh controlsText,
            GoPointer pointer,
            GoPointerButton button)
        {
            if (controlsText == null
                || pointer == null
                || pointer.GetHeldItem() != null
                || !(button is ShipItem hungItem)
                || !WallPlacement.AdjustsHangingPose(hungItem)
                || !ItemRuleBook.Allows(hungItem, rules => rules.HungPickupHint)
                || !ItemRuleBook.Allows(hungItem, rules => rules.RestoreHungPose)
                || !controlsText.text.StartsWith(PickupLine, StringComparison.Ordinal)
                || !HungItemPose.HangsSinceLoad(hungItem))
                return;

            ModifierClickLine.TryAdd(lookUI, controlsText, Line);
        }
    }
}
