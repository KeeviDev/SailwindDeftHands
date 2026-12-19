using DeftHands.Configuration;
using System;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Shows the line for placing the held item with the rotation modifier key held on a surface for items whose own
    /// use of the item the game's pickup key line names, such as filling it (<see cref="ModifierClickLine"/>).
    /// </summary>
    internal static class ModifierPlaceHint
    {
        private const string PlaceLine = "place item";

        /// <summary>
        /// The pickup key line the game shows over items whatever the player holds; a click with a held item there
        /// places it.
        /// </summary>
        private const string PickupLine = "pick up";

        /// <summary>
        /// Adds the line for placing the item <paramref name="pointer"/> holds above the pickup key line in
        /// <paramref name="controlsText"/> of <paramref name="lookUI"/>, when the item
        /// <see cref="FurniturePlacement.PlacesOnModifierClick"/> and that line names a use of the held item, such as
        /// filling it, rather than placing or picking up.
        /// </summary>
        public static void AddToLookText(LookUI lookUI, TextMesh controlsText, GoPointer pointer)
        {
            PickupableItem heldItem = pointer != null ? pointer.GetHeldItem() : null;
            if (controlsText == null
                || heldItem == null
                || !FeatureGuard.IsRunning(ModConfig.NeatItemPlacement)
                || !NamesUseOfHeldItem(ModifierClickLine.GetPickupKeyLine(controlsText.text))
                || !FurniturePlacement.PlacesOnModifierClick(heldItem))
                return;

            ModifierClickLine.TryAdd(lookUI, controlsText, PlaceLine);
        }

        private static bool NamesUseOfHeldItem(string pickupKeyLine)
        {
            return pickupKeyLine.Length > 0
                && !string.Equals(pickupKeyLine, PlaceLine, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(pickupKeyLine, PickupLine, StringComparison.OrdinalIgnoreCase);
        }
    }
}
