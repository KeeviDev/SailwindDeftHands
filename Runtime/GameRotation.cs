using DeftHands.Api;
using DeftHands.Compat;
using DeftHands.Configuration;
using DeftHands.Patches;
using DeftHands.Utils;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Tells where the game's own rotation of the held item with the scroll wheel works, turns an item placed on a
    /// surface for items with it, and moves it to level axes for an item held like a big item.
    /// </summary>
    internal static class GameRotation
    {
        /// <summary>Degrees the game turns a held item by per unit of scroll input with its rotate key held.</summary>
        private const float TurnPerInput = 4f;

        /// <summary>Degrees the game tilts a held item by per unit of scroll input.</summary>
        private const float TiltPerInput = 3f;

        /// <summary>
        /// Degrees NANDTweaks rolls a held big item by per unit of scroll input with its rotate key held.
        /// </summary>
        private const float RollPerInput = 4f;

        /// <summary>
        /// Gets whether the game's rotate key is kept for the game's scroll-wheel rotation: on the surface for items
        /// the held item is placed on while Legacy Rotation Control is on, and anywhere else while
        /// <see cref="WorksInHand"/> for the held item.
        /// </summary>
        public static bool KeepsRotateKey =>
            FurniturePlacement.IsPlacingHeldItem
                ? ModConfig.LegacyRotationEnabled.Value
                : WorksInHand(HeldItemTracker.CurrentItem);

        /// <summary>
        /// Returns whether the game's scroll-wheel rotation works for <paramref name="item"/> in the hand: Legacy
        /// Rotation Control is on, or the mouse doesn't rotate the item there
        /// (<see cref="RotationHandler.RotatesInHand"/>).
        /// </summary>
        private static bool WorksInHand(PickupableItem item)
        {
            return ModConfig.LegacyRotationEnabled.Value || !RotationHandler.RotatesInHand(item);
        }

        /// <summary>
        /// Returns whether the game's scroll-wheel rotation turns the held <paramref name="item"/> in the hand:
        /// <see cref="WorksInHand"/>, and the item is neither placed on a surface for items nor
        /// <see cref="WallPlacement.TurnsOnWall"/>.
        /// </summary>
        public static bool TurnsInHand(PickupableItem item)
        {
            return WorksInHand(item) && !FurniturePlacement.IsPlacing(item) && !WallPlacement.TurnsOnWall(item);
        }

        /// <summary>
        /// Returns whether the scroll wheel turns the held <paramref name="item"/> in the hand now: the game's rotate
        /// key is held, <see cref="TurnsInHand"/>, the item is no compass locked to the course, and its rules neither
        /// leave the scroll wheel to it nor say it uses the keys.
        /// </summary>
        public static bool TurnsOnScroll(PickupableItem item)
        {
            return item != null
                && GameInput.GetKey(InputName.RotateH)
                && TurnsInHand(item)
                && !CompassAlignment.IsLockedToCourse(item)
                && !HeldItemScroll.LeavesScrollToItem(item)
                && !ItemRuleBook.Says(item, rules => rules.UsesKeys);
        }

        /// <summary>
        /// Forgets the rotation the held <paramref name="item"/> had on the last surface for items while it is held
        /// like a big item, so that the next surface takes its rotation in the hand. Must be called when the game
        /// rotates the item in the hand.
        /// </summary>
        public static void ForgetSurfaceRotation(PickupableItem item)
        {
            if (ExtendedHold.IsHeldLikeBig(item))
                FurniturePlacement.GetInstance().ForgetRotation();
        }

        /// <summary>
        /// Returns whether the game's scroll-wheel rotation turns the held <paramref name="item"/> placed on a surface
        /// for items: Legacy Rotation Control is on.
        /// </summary>
        public static bool TurnsOnFurniture(PickupableItem item)
        {
            return ModConfig.LegacyRotationEnabled.Value && FurniturePlacement.IsPlacing(item);
        }

        /// <summary>
        /// Turns the item placed on a surface for items around the surface's up by scroll <paramref name="input"/>
        /// given with the game's rotate key held.
        /// </summary>
        public static void TurnOnFurniture(float input)
        {
            FurniturePlacement placement = FurniturePlacement.GetInstance();
            placement.Turn(Quaternion.AngleAxis(input * TurnPerInput, placement.SurfaceUp));
        }

        /// <summary>
        /// Tilts the item placed on a surface for items around the level axis across the player's view by scroll
        /// <paramref name="input"/>.
        /// </summary>
        public static void TiltOnFurniture(float input)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
                return;

            FurniturePlacement placement = FurniturePlacement.GetInstance();
            placement.Turn(Quaternion.AngleAxis(input * TiltPerInput, placement.GetTiltAxis(mainCamera.transform)));
        }

        /// <summary>
        /// Rotates the held <paramref name="item"/> around a level axis by the scroll <paramref name="input"/> its
        /// holder read, in place of the game's turn with its rotate key held or the roll with NANDTweaks' rotate key
        /// held, and returns whether it did: only while <see cref="UsesLevelAxes"/> and the item keeps that rotation
        /// level.
        /// </summary>
        public static bool TryRotateLevel(PickupableItem item, float input)
        {
            if (!UsesLevelAxes(item))
                return false;

            if (GameInput.GetKey(InputName.RotateH))
                return BigItemRotation.TryTurnLevel(item, input * TurnPerInput);

            return RollsWithNandTweaks(item) && BigItemRotation.TryRollLevel(item, input * RollPerInput);
        }

        /// <summary>
        /// Moves the tilt the game's scroll just gave the held <paramref name="item"/> through its heldRotationOffset
        /// to a level axis, and returns whether it did: only while <see cref="UsesLevelAxes"/> and the item keeps
        /// tilting level.
        /// </summary>
        /// <param name="offsetBefore">The item's heldRotationOffset before the scroll.</param>
        public static bool TryMoveTiltToLevel(PickupableItem item, float offsetBefore)
        {
            if (!UsesLevelAxes(item))
                return false;

            float offsetAfter = item.heldRotationOffset;
            item.heldRotationOffset = offsetBefore;
            if (BigItemRotation.TryTiltLevel(item, offsetAfter - offsetBefore))
                return true;

            item.heldRotationOffset = offsetAfter;
            return false;
        }

        /// <summary>
        /// Returns whether the scroll wheel rotates <paramref name="item"/> around the axes mouse rotation uses: Keep
        /// Legacy Rotation Level is on and runs, the item is held like a big item and not placed on a surface for items,
        /// and its rules leave neither the scroll wheel nor its pose to it.
        /// </summary>
        private static bool UsesLevelAxes(PickupableItem item)
        {
            return FeatureGuard.IsOn(ModConfig.KeepLegacyRotationLevel)
                && item != null
                && item.held != null
                && ExtendedHold.IsHeldLikeBig(item)
                && !FurniturePlacement.IsPlacing(item)
                && !HeldItemScroll.LeavesScrollToItem(item)
                && !ItemRuleBook.Says(item, rules => rules.OwnsPose);
        }

        /// <summary>
        /// Returns whether NANDTweaks rolls the held <paramref name="item"/> with the scroll wheel right now: its
        /// rotate key is held, and the item is big and has no scroll behaviour of its own.
        /// </summary>
        private static bool RollsWithNandTweaks(PickupableItem item)
        {
            return item.big && NandTweaksCompat.IsRotateKeyPressed() && !PickupableItemUtils.OverridesOnScroll(item);
        }
    }
}
