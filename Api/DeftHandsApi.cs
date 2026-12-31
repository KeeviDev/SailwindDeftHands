using DeftHands.Configuration;
using DeftHands.Patches;
using DeftHands.Runtime;
using System;
using UnityEngine;

namespace DeftHands.Api
{
    /// <summary>
    /// Lets other mods adapt Deft Hands to their items: rules that turn features or parts of them off, also on the fly,
    /// queries and events about the held item, and calls that read and write its rotation, depth and other state.
    /// Every member must be called on Unity's main thread.
    /// </summary>
    public static class DeftHandsApi
    {
        /// <summary>
        /// Gets the version of the installed Deft Hands API. It grows when members are added or change their meaning.
        /// </summary>
        public static int ApiVersion => 2;

        /// <summary>Occurs when Deft Hands starts tracking an item the player picked up.</summary>
        public static event Action<PickupableItem> PickedUp;

        /// <summary>Occurs when Deft Hands stops tracking the item the player held.</summary>
        public static event Action<PickupableItem> LetGo;

        /// <summary>
        /// Occurs every frame Deft Hands rotates the held item with the mouse or the controller's right stick.
        /// </summary>
        public static event Action<PickupableItem> Rotated;

        /// <summary>Occurs when the reset key starts resetting the held item.</summary>
        public static event Action<PickupableItem> ResetStarted;

        /// <summary>Occurs when a small item starts being held like a big item.</summary>
        public static event Action<PickupableItem> EnteredExtendedHold;

        /// <summary>Occurs when a small item held like a big item goes back into the hand or is let go.</summary>
        public static event Action<PickupableItem> LeftExtendedHold;

        /// <summary>Occurs when Deft Hands puts the item let go down on a table or other furniture.</summary>
        public static event Action<PickupableItem> Placed;

        /// <summary>Occurs when the item let go hangs on a wall, ceiling or floor.</summary>
        public static event Action<PickupableItem> Hung;

        /// <summary>
        /// Applies <paramref name="rules"/> to every item <paramref name="appliesTo"/> returns true for. Deft Hands
        /// asks <paramref name="appliesTo"/> once for each item until rules are added or removed, so the item's
        /// changing state belongs in the rules themselves. If several sets of rules apply to one item, a feature is off
        /// if any of them turns it off, and for a value the rules added first win.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="appliesTo"/> or <paramref name="rules"/> is
        /// null.</exception>
        /// <exception cref="ArgumentException"><paramref name="rules"/> gives both
        /// <see cref="ItemRules.Heaviness"/> and <see cref="ItemRules.Mass"/>.</exception>
        public static void AddRules(Func<PickupableItem, bool> appliesTo, ItemRules rules)
        {
            if (appliesTo == null)
                throw new ArgumentNullException(nameof(appliesTo));
            if (rules == null)
                throw new ArgumentNullException(nameof(rules));
            if (rules.Heaviness != null && rules.Mass != null)
                throw new ArgumentException("Give either Heaviness or Mass, not both.", nameof(rules));

            ItemRuleBook.Add(appliesTo, rules);
        }

        /// <summary>Removes every registration of <paramref name="rules"/>.</summary>
        public static void RemoveRules(ItemRules rules)
        {
            ItemRuleBook.Remove(rules);
        }

        /// <summary>Gets the item the player holds as Deft Hands tracks it, or null.</summary>
        public static PickupableItem HeldItem => HeldItemTracker.CurrentItem;

        /// <summary>
        /// Gets whether the player is rotating the held item with the mouse or the controller's right stick.
        /// </summary>
        public static bool IsRotating => RotationHandler.GetInstance().IsRotating;

        /// <summary>Gets whether the held item is still easing into the pose the reset key gave it.</summary>
        public static bool IsResetting => RotationHandler.GetInstance().IsResetting;

        /// <summary>
        /// Gets the up direction items are kept level to: the deck's on a boat, the world's elsewhere.
        /// </summary>
        public static Vector3 LevelUp => RotationFrame.Up;

        /// <summary>
        /// Returns whether <paramref name="feature"/> works for <paramref name="item"/>, as the player's settings and
        /// the rules of every mod decide it right now.
        /// </summary>
        public static bool IsFeatureOn(PickupableItem item, Feature feature)
        {
            if (item == null || !FeatureGuard.IsRunning(FeatureGuard.Core))
                return false;

            bool hangs = item is ShipItem shipItem && shipItem.wallAttachment;
            switch (feature)
            {
                case Feature.MouseRotation:
                    return RotationHandler.RotatesInHand(item, isController: false);
                case Feature.Stabilization:
                    return BigItemFacing.IsEnabled() && ItemRuleBook.Allows(item, rules => rules.Stabilization);
                case Feature.PushPull:
                    return ModConfig.PushPullEnabled && ItemRuleBook.AllowsInput(item, rules => rules.PushPull);
                case Feature.ExtendedRotation:
                    return ExtendedHold.IsEnabled && !item.big && !hangs && ExtendedHold.AllowedByRules(item);
                case Feature.NeatPlacement:
                    return FeatureGuard.IsOn(ModConfig.NeatItemPlacement)
                        && item is ShipItem placedItem
                        && SurfaceAim.CanBePutOnSurfacesForItems(placedItem)
                        && ItemRuleBook.Allows(item, rules => rules.NeatPlacement);
                case Feature.CourseAlignment:
                    return FeatureGuard.IsOn(ModConfig.CompassCourseAlignment)
                        && CompassAlignment.IsCompass(item)
                        && ItemRuleBook.Allows(item, rules => rules.CourseAlignment);
                case Feature.EasyWallHanging:
                    return hangs && WallPlacement.AimsForHanging(item);
                case Feature.WallRoll:
                    return hangs && WallPlacement.RollsForHanging(item);
                case Feature.WallTilt:
                    return hangs && WallPlacement.AimsForHanging(item) && WallPlacement.TiltsForHanging(item);
                case Feature.WallDepth:
                    return hangs && WallPlacement.SetsHangingDepth(item);
                case Feature.Reset:
                    return ModInput.HasReset && RotationHandler.AllowsReset(item);
                case Feature.StickRotation:
                    return RotationHandler.RotatesInHand(item, isController: true)
                        && ControllerControls.HasRotationButton(item);
                default:
                    return false;
            }
        }

        /// <summary>
        /// Returns whether <paramref name="item"/> is big, held or not, or is the small item held like a big item.
        /// </summary>
        public static bool IsHeldLikeBig(PickupableItem item)
        {
            return item != null && ExtendedHold.IsHeldLikeBig(item);
        }

        /// <summary>
        /// Returns whether the held <paramref name="item"/> is placed on the furniture it is aimed at.
        /// </summary>
        public static bool IsPlacing(PickupableItem item)
        {
            return item != null && FurniturePlacement.IsPlacing(item);
        }

        /// <summary>
        /// Returns whether the held <paramref name="item"/> is aimed at a wall, ceiling or floor to hang.
        /// </summary>
        public static bool IsHanging(PickupableItem item)
        {
            return item != null && WallPlacement.IsBeingHung(item);
        }

        /// <summary>
        /// Makes Deft Hands track the held <paramref name="item"/> afresh, as when it was picked up: it measures the
        /// item again and starts its roll for hanging over. Call it after your mod changes the held item's size, meshes
        /// or wallAttachment.
        /// </summary>
        /// <param name="keepHungPose">Whether an item just taken off a wall keeps the rotation and depth it hung
        /// with.</param>
        /// <returns>False when the player doesn't hold the item.</returns>
        public static bool HandBack(PickupableItem item, bool keepHungPose)
        {
            if (item == null || item.held == null || item.held.GetHeldItem() != item)
                return false;

            HeldItemTracker.SetCurrentItem(item, keepHungPose);
            return true;
        }

        /// <summary>
        /// Starts holding the held small <paramref name="item"/> like a big item, and returns whether it is held so.
        /// </summary>
        public static bool HoldLikeBig(PickupableItem item)
        {
            return item != null && ExtendedHold.GetInstance().TryHoldLikeBig(item);
        }

        /// <summary>Eases the small <paramref name="item"/> held like a big item back into the hand.</summary>
        public static void ReturnToHand(PickupableItem item)
        {
            if (item != null)
                ExtendedHold.GetInstance().ReturnToHand(item);
        }

        /// <summary>Returns the rotation of the held <paramref name="item"/> relative to its holder.</summary>
        public static Quaternion GetRotationInHand(PickupableItem item)
        {
            if (item == null || item.held == null)
                return Quaternion.identity;

            return Quaternion.Inverse(item.held.transform.rotation) * item.transform.rotation;
        }

        /// <summary>
        /// Gives the held <paramref name="item"/> held like a big item <paramref name="rotation"/> relative to its
        /// holder, and returns false, changing nothing, for an item held otherwise; such an item only tilts
        /// (<see cref="SetTilt"/>).
        /// </summary>
        public static bool SetRotationInHand(PickupableItem item, Quaternion rotation)
        {
            if (item == null || item.held == null || !ExtendedHold.IsHeldLikeBig(item)
                || GoPointerFields.BigItemLocalRot == null)
                return false;

            GoPointerFields.BigItemLocalRot(item.held) = rotation;
            item.heldRotationOffset = 0f;
            item.transform.rotation = item.held.transform.rotation * rotation;
            return true;
        }

        /// <summary>Returns the tilt, in degrees, of the small <paramref name="item"/> in the usual hold.</summary>
        public static float GetTilt(PickupableItem item)
        {
            return item != null ? item.heldRotationOffset : 0f;
        }

        /// <summary>
        /// Sets the tilt, in degrees, of the held small <paramref name="item"/> in the usual hold, and returns false,
        /// changing nothing, for an item not held or held like a big item.
        /// </summary>
        public static bool SetTilt(PickupableItem item, float degrees)
        {
            if (item == null || item.held == null || ExtendedHold.IsHeldLikeBig(item))
                return false;

            item.heldRotationOffset = degrees;
            return true;
        }

        /// <summary>
        /// Returns how far in front of its holder the held <paramref name="item"/> is kept, in metres, or its hold
        /// distance when it isn't held.
        /// </summary>
        public static float GetHoldDepth(PickupableItem item)
        {
            if (item == null)
                return 0f;

            return HoldDepth.TryGetPivotDepth(item, out float depth) ? depth : item.holdDistance;
        }

        /// <summary>
        /// Keeps the held <paramref name="item"/> <paramref name="metres"/> in front of its holder, and returns whether
        /// it could.
        /// </summary>
        public static bool SetHoldDepth(PickupableItem item, float metres)
        {
            if (item == null || item.held == null)
                return false;

            if (!ExtendedHold.IsHeldLikeBig(item))
            {
                item.holdDistance = metres;
                return true;
            }

            if (GoPointerFields.BigItemLocalPos == null || GoPointerFields.DecolLocalPos == null)
                return false;

            GoPointerFields.BigItemLocalPos(item.held).z = metres;
            GoPointerFields.DecolLocalPos(item.held).z = metres;
            return true;
        }

        /// <summary>
        /// Gets the roll, in degrees from upright, the held small <paramref name="item"/> is hung with, and returns
        /// whether Deft Hands tracks its roll.
        /// </summary>
        public static bool TryGetHangingRoll(PickupableItem item, out float degrees)
        {
            degrees = 0f;
            if (item == null || item != HeldItemTracker.CurrentItem || item.big)
                return false;

            degrees = WallAttachmentRoll.Roll;
            return true;
        }

        /// <summary>
        /// Sets the roll, in degrees from upright, the held small <paramref name="item"/> is hung with, and returns
        /// whether Deft Hands tracks its roll.
        /// </summary>
        public static bool SetHangingRoll(PickupableItem item, float degrees)
        {
            if (item == null || item != HeldItemTracker.CurrentItem || item.big)
                return false;

            WallAttachmentRoll.Roll = degrees;
            return true;
        }

        /// <summary>
        /// Gets the rotation, relative to its surface, and the depth into it, in metres, the held
        /// <paramref name="item"/> aimed at a wall hangs with, and returns whether Deft Hands tracks them.
        /// </summary>
        public static bool TryGetHangingPose(PickupableItem item, out Quaternion rotationOnSurface, out float depth)
        {
            rotationOnSurface = Quaternion.identity;
            depth = 0f;
            if (!WallAttachmentAdjustment.IsTracking(item as ShipItem))
                return false;

            rotationOnSurface = WallAttachmentAdjustment.Orientation;
            depth = WallAttachmentAdjustment.Depth;
            return true;
        }

        /// <summary>
        /// Sets the rotation, relative to its surface, and the depth into it, in metres, the held
        /// <paramref name="item"/> aimed at a wall hangs with, and returns whether Deft Hands tracks them.
        /// </summary>
        public static bool SetHangingPose(PickupableItem item, Quaternion rotationOnSurface, float depth)
        {
            if (!WallAttachmentAdjustment.IsTracking(item as ShipItem))
                return false;

            WallAttachmentAdjustment.RestorePose(rotationOnSurface, depth);
            return true;
        }

        /// <summary>
        /// Stops placing the held <paramref name="item"/> the player started placing on furniture with a click, so it
        /// stays in the hand until the next click (<see cref="ItemRules.ClickToPlace"/>). Returns whether it was being
        /// placed so.
        /// </summary>
        public static bool StopPlacing(PickupableItem item)
        {
            if (!(item is ShipItem tool) || !ToolAtFurniture.IsInPlaceMode(tool))
                return false;

            ToolAtFurniture.StopPlacing(tool);
            return true;
        }

        /// <summary>
        /// Gets the rotation of the held <paramref name="item"/> placed on furniture, relative to the surface's frame
        /// facing the player, and returns whether it is placed.
        /// </summary>
        public static bool TryGetPlacementRotation(PickupableItem item, out Quaternion rotationOnSurface)
        {
            rotationOnSurface = Quaternion.identity;
            if (!IsPlacing(item))
                return false;

            rotationOnSurface = FurniturePlacement.GetInstance().RotationOnSurface;
            return true;
        }

        /// <summary>
        /// Sets the rotation of the held <paramref name="item"/> placed on furniture, relative to the surface's frame
        /// facing the player, and returns whether it is placed.
        /// </summary>
        public static bool SetPlacementRotation(PickupableItem item, Quaternion rotationOnSurface)
        {
            if (!IsPlacing(item))
                return false;

            FurniturePlacement.GetInstance().SetRotationOnSurface(rotationOnSurface);
            return true;
        }

        /// <summary>Returns whether <paramref name="item"/> is the compass locked to the course.</summary>
        public static bool IsCourseLocked(PickupableItem item)
        {
            return CompassAlignment.IsLockedToCourse(item);
        }

        /// <summary>
        /// Locks the held compass <paramref name="item"/> to the course or unlocks it, and returns whether it is in the
        /// state asked for.
        /// </summary>
        public static bool SetCourseLocked(PickupableItem item, bool locked)
        {
            if (!locked)
            {
                CompassAlignment.Unlock(item);
                return true;
            }

            return CompassAlignment.IsLockedToCourse(item) || CompassAlignment.TryLockToCourse(item);
        }

        /// <summary>
        /// Returns the short name Deft Hands' hints give <paramref name="key"/>, such as "LAlt" or "RMB".
        /// </summary>
        public static string KeyName(KeyCode key)
        {
            return RotationControlsHint.NameOf(key);
        }

        internal static void RaisePickedUp(PickupableItem item) => Raise(PickedUp, item);

        internal static void RaiseLetGo(PickupableItem item) => Raise(LetGo, item);

        internal static void RaiseRotated(PickupableItem item) => Raise(Rotated, item);

        internal static void RaiseResetStarted(PickupableItem item) => Raise(ResetStarted, item);

        internal static void RaiseEnteredExtendedHold(PickupableItem item) => Raise(EnteredExtendedHold, item);

        internal static void RaiseLeftExtendedHold(PickupableItem item) => Raise(LeftExtendedHold, item);

        internal static void RaisePlaced(PickupableItem item) => Raise(Placed, item);

        internal static void RaiseHung(PickupableItem item) => Raise(Hung, item);

        /// <summary>
        /// Calls each handler of <paramref name="handlers"/> with <paramref name="item"/>, logging any failure.
        /// </summary>
        private static void Raise(Action<PickupableItem> handlers, PickupableItem item)
        {
            if (handlers == null || item == null)
                return;

            foreach (Action<PickupableItem> handler in handlers.GetInvocationList())
            {
                try
                {
                    handler(item);
                }
                catch (Exception error)
                {
                    Plugin.Log.LogError("A Deft Hands event handler of another mod failed: " + error);
                }
            }
        }
    }
}
