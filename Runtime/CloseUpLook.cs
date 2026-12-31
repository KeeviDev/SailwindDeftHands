using DeftHands.Api;
using HarmonyLib;
using System;
using System.Reflection;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Hides the hints of the item looked at while the player is close to them: all of them for a wall-attachable item,
    /// and only the controls for any other item.
    /// </summary>
    internal static class CloseUpLook
    {
        /// <summary>Distance, in metres, from the player to the hints of an item below which they hide.</summary>
        private const float HidingDistance = 0.7f;

        /// <summary>
        /// Sets how much farther, in metres, than <see cref="HidingDistance"/> hidden hints have to be to show again.
        /// </summary>
        private const float ReturnMargin = 0.02f;

        private static readonly Action<LookUI> HideKeyIcons = FindHideKeyIcons();

        private static ShipItem itemWithHiddenHints;

        /// <summary>
        /// Hides the hints <paramref name="lookUI"/> shows for the item <paramref name="button"/> when
        /// <paramref name="pointer"/> holds nothing, the item's rules allow it, and they are closer to the pointer than
        /// <see cref="HidingDistance"/>, or, once hidden, no more than <see cref="ReturnMargin"/> beyond it.
        /// </summary>
        public static void HideCloseHints(
            LookUI lookUI,
            TextMesh controlsText,
            GoPointer pointer,
            GoPointerButton button)
        {
            var item = button as ShipItem;
            if (!AreHintsClose(lookUI, pointer, item))
            {
                itemWithHiddenHints = null;
                return;
            }

            itemWithHiddenHints = item;
            if (item.wallAttachment)
                lookUI.ClearText();
            else
                HideControls(lookUI, controlsText);
        }

        /// <summary>Forgets the item whose hints are hidden.</summary>
        public static void ForgetHiddenHints()
        {
            itemWithHiddenHints = null;
        }

        private static bool AreHintsClose(LookUI lookUI, GoPointer pointer, ShipItem item)
        {
            return item != null
                && pointer != null
                && pointer.GetHeldItem() == null
                && ItemRuleBook.Allows(item, rules => rules.HidesCloseHints)
                && Vector3.Distance(pointer.transform.position, lookUI.transform.position) < GetHidingDistance(item);
        }

        private static float GetHidingDistance(ShipItem item)
        {
            return item == itemWithHiddenHints ? HidingDistance + ReturnMargin : HidingDistance;
        }

        private static void HideControls(LookUI lookUI, TextMesh controlsText)
        {
            if (controlsText == null || HideKeyIcons == null)
                return;

            controlsText.text = "";
            HideKeyIcons(lookUI);
        }

        private static Action<LookUI> FindHideKeyIcons()
        {
            MethodInfo hideIcons = AccessTools.Method(typeof(LookUI), "HideIcons");
            if (hideIcons != null)
                return AccessTools.MethodDelegate<Action<LookUI>>(hideIcons);

            Plugin.Log.LogWarning(
                "Could not find the key icons of the controls text - the game may have updated. " +
                "Only items that attach to walls will hide their hints up close.");
            return null;
        }
    }
}
