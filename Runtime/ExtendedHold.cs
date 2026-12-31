using DeftHands.Api;
using DeftHands.Configuration;
using DeftHands.Utils;
using System;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Holds a small item the way the game holds big items once the player rotates, pushes or pulls it, until it is
    /// left alone for <see cref="IdleTime"/> seconds (unless Keep Extended State is on), used, or aimed at furniture
    /// the game places it on itself; an item held close up no farther than its initial hold distance is never left
    /// alone. While it is held this way, it keeps the rotation its holder gives it, whatever its own per-frame code
    /// does to it.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class ExtendedHold : MonoBehaviour
    {
        /// <summary>
        /// Seconds without rotating, pushing or pulling after which the item goes back into the hand.
        /// </summary>
        private const float IdleTime = 5f;

        private static ExtendedHold instance;

        /// <summary>The small items put down in the world while held like a big item.</summary>
        private readonly PutDownMemory putDowns = new PutDownMemory();

        private PickupableItem currentItem;

        private bool isExtended;

        /// <summary>The item's heldRotationOffset from before it was held like a big item.</summary>
        private float savedHeldRotationOffset;

        /// <summary>Time.time of the last rotation, push or pull of the item while held like a big item.</summary>
        private float lastActivityTime;

        /// <summary>
        /// The rotation the holder gave the item held like a big item, in the frame <see cref="placedFrame"/>.
        /// </summary>
        private Quaternion placedRotation;

        private int placedFrame = -1;

        /// <summary>Whether the game's rotate key was held in the last frame with the same item.</summary>
        private bool wasRotateKeyHeld;

        /// <summary>
        /// Whether the game's rotate key, while held, was pressed with the item at a surface for items
        /// (<see cref="RotationHandler.IsAtSurface"/>).
        /// </summary>
        private bool turnsAtSurface;

        /// <summary>
        /// Gets whether GoPointer.LateUpdate places the small item held like a big item as a big item.
        /// </summary>
        public static bool IsPlacementPatched { get; internal set; }

        public static ExtendedHold GetInstance()
        {
            if (instance == null)
                instance = PersistentObject.Create<ExtendedHold>();

            return instance;
        }

        /// <summary>
        /// Returns whether <paramref name="item"/> is big or is the small item held like a big item.
        /// </summary>
        public static bool IsHeldLikeBig(PickupableItem item)
        {
            return item.big || (instance != null && instance.isExtended && instance.currentItem == item);
        }

        /// <summary>
        /// Gets whether small items can be held like big items: Extended Small Items Rotation is on and runs.
        /// </summary>
        public static bool IsEnabled => FeatureGuard.IsOn(ModConfig.ExtendedSmallItemsRotation);

        /// <summary>
        /// Stops the holder's updates and ends holding the current item like a big item: it eases back into the hand,
        /// or is put down as let go when nothing holds it any more.
        /// </summary>
        public static void Disable()
        {
            if (instance == null)
                return;

            instance.enabled = false;
            if (!instance.isExtended)
                return;

            if (instance.currentItem != null && instance.currentItem.held != null)
                instance.EaseBackIntoHand();
            else
                instance.PutDown();
        }

        /// <summary>Forgets which small items were put down while held like a big item.</summary>
        public static void ForgetPutDowns()
        {
            if (instance != null)
                instance.putDowns.ForgetAll();
        }

        /// <summary>
        /// Returns whether the held small <paramref name="item"/> can be held like a big item: <see cref="IsEnabled"/>,
        /// its rules allow it and don't leave its pose to the item, and the item doesn't attach to walls, draws
        /// something, isn't drawn on a table or other surface for items, and doesn't start being placed there when
        /// turned (<see cref="ToolAtFurniture.CanStartPlacing"/>).
        /// </summary>
        public static bool CanHoldLikeBig(PickupableItem item)
        {
            return IsEnabled
                && IsPlacementPatched
                && GoPointerFields.BigItemLocalPos != null
                && GoPointerFields.DecolLocalPos != null
                && GoPointerFields.BigItemLocalRot != null
                && GoPointerFields.TimerAfterPickup != null
                && item is ShipItem shipItem
                && !shipItem.big
                && !shipItem.wallAttachment
                && shipItem.held != null
                && !HeldItemVisibility.IsHidden(shipItem)
                && !SurfaceAim.IsAimedAtSurfaceForItems(shipItem)
                && !ToolAtFurniture.CanStartPlacing(shipItem)
                && AllowedByRules(shipItem);
        }

        /// <summary>
        /// Returns whether the rules of <paramref name="item"/> let it be held like a big item: they allow it and
        /// don't leave its pose to the item.
        /// </summary>
        public static bool AllowedByRules(PickupableItem item)
        {
            return ItemRuleBook.Allows(item, rules => rules.ExtendedRotation)
                && !ItemRuleBook.Says(item, rules => rules.OwnsPose);
        }

        /// <summary>
        /// Registers the currently held item. A previous item held like a big item gets its own tilt back and, when put
        /// down in the world, is remembered. The new item is held like a big item where it is if it was put down that
        /// way within <see cref="PutDownMemory.ResumeTime"/> seconds, or if it was picked up by pointing at it with the
        /// rotation modifier key held.
        /// </summary>
        /// <param name="item">The item now held, or null if nothing is held.</param>
        public void SetCurrentItem(PickupableItem item)
        {
            if (ReferenceEquals(item, currentItem))
                return;

            if (isExtended)
                PutDown();

            currentItem = item;
            isExtended = false;
            wasRotateKeyHeld = false;
            if (item == null)
                return;

            bool resumes = putDowns.WasPutDownRecently(item);
            if ((resumes || IsPickedUpWithModifierKey(item)) && CanHoldLikeBig(item))
                Begin();
        }

        /// <summary>
        /// Holds <paramref name="item"/>, the currently held item, like a big item if it can be, and returns whether it
        /// is held like a big item.
        /// </summary>
        public bool TryHoldLikeBig(PickupableItem item)
        {
            if (item == null)
                return false;

            if (IsHeldLikeBig(item))
                return true;

            if (item != currentItem || !CanHoldLikeBig(item))
                return false;

            Begin();
            return true;
        }

        /// <summary>
        /// Restarts the time after which <paramref name="item"/> goes back into the hand, when it is the small item
        /// held like a big item.
        /// </summary>
        public void NoteActivity(PickupableItem item)
        {
            if (isExtended && item != null && item == currentItem)
                RestartIdleTime();
        }

        /// <summary>
        /// Eases <paramref name="item"/> back into the hand, with the tilt it had before, when it is the small item
        /// held like a big item.
        /// </summary>
        public void ReturnToHand(PickupableItem item)
        {
            if (isExtended && item != null && item == currentItem)
                EaseBackIntoHand();
        }

        /// <summary>
        /// Remembers the rotation <paramref name="holder"/> gave the small item held like a big item this frame, unless
        /// <see cref="FurniturePlacement"/> places it on a surface. Must be called after the holder places the item for
        /// the frame.
        /// </summary>
        public static void RememberPlacedRotation(GoPointer holder)
        {
            if (instance == null || !instance.isExtended || holder.GetHeldItem() != instance.currentItem
                || FurniturePlacement.IsPlacing(instance.currentItem))
                return;

            instance.placedRotation = instance.currentItem.transform.rotation;
            instance.placedFrame = Time.frameCount;
        }

        private void Update()
        {
            try
            {
                NoteRotateKey();
                HoldTurnedItem();
                KeepOrEndHold();
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(ModConfig.ExtendedSmallItemsRotation, error);
            }
        }

        private void NoteRotateKey()
        {
            bool isHeld = GameInput.GetKey(InputName.RotateH);
            if (isHeld && !wasRotateKeyHeld)
                turnsAtSurface = RotationHandler.IsAtSurface(currentItem);

            wasRotateKeyHeld = isHeld;
        }

        /// <summary>
        /// Starts holding the current item like a big item when this frame's scroll turns it in the hand
        /// (<see cref="GameRotation.TurnsOnScroll"/>), unless the rotate key was pressed at a surface for items.
        /// </summary>
        private void HoldTurnedItem()
        {
            if (!isExtended
                && !turnsAtSurface
                && GameRotation.TurnsOnScroll(currentItem)
                && GameInput.GetScrollAxis() != 0f
                && !RotationHandler.GetInstance().IsResetting)
                TryHoldLikeBig(currentItem);
        }

        /// <summary>
        /// Ends holding the item like a big item once it is let go, can no longer be held that way, its rules no longer
        /// allow it, or, unless Keep Extended State is on, it was left alone for the idle time its rules give or
        /// <see cref="IdleTime"/> seconds, counted from the last frame an item held close up was no farther than its
        /// initial hold distance.
        /// </summary>
        private void KeepOrEndHold()
        {
            if (!isExtended)
                return;

            if (currentItem == null || currentItem.held == null)
            {
                PutDown();
                return;
            }

            if (!IsEnabled || HeldItemVisibility.IsHidden(currentItem)
                || IsAimedAtFurnitureWithoutNeatPlacement(currentItem)
                || !AllowedByRules(currentItem))
            {
                EaseBackIntoHand();
                return;
            }

            bool isActive = RotationHandler.GetInstance().IsRotating
                || IsRotationKeyHeld(currentItem)
                || PushPullHandler.GetInstance().IsMoving
                || CompassAlignment.IsLockedToCourse(currentItem)
                || CloseUpHold.IsWithinInitialDistance(currentItem);
            if (FurniturePlacement.IsPlacing(currentItem))
            {
                lastActivityTime = isActive ? Time.time : lastActivityTime + Time.deltaTime;
                return;
            }

            if (isActive)
                RestartIdleTime();

            float idleTime = ItemRuleBook.Get(currentItem, rules => rules.IdleReturnTime, IdleTime);
            if (!ModConfig.KeepExtendedState.Value && Time.time - lastActivityTime >= idleTime)
                EaseBackIntoHand();
        }

        /// <summary>
        /// Returns whether the player holds the rotation modifier key, or the game's rotate key while
        /// <see cref="GameRotation.TurnsOnScroll"/>, and the rules of <paramref name="item"/> don't say it uses the
        /// keys.
        /// </summary>
        private static bool IsRotationKeyHeld(PickupableItem item)
        {
            return GameRotation.TurnsOnScroll(item)
                || (ModInput.IsRotationModifierKeyHeld() && !ItemRuleBook.Says(item, rules => rules.UsesKeys));
        }

        /// <summary>
        /// Returns whether the held <paramref name="item"/> is aimed at a table or other surface for items while Neat
        /// Item Placement is off, turned off by errors or doesn't place it there by the rules
        /// (<see cref="FurniturePlacement.PlacesOnSurfaceAimedAt"/>), so the game shows it there as soon as it is held
        /// as a small item.
        /// </summary>
        private static bool IsAimedAtFurnitureWithoutNeatPlacement(PickupableItem item)
        {
            return (!FeatureGuard.IsOn(ModConfig.NeatItemPlacement)
                    || !FurniturePlacement.PlacesOnSurfaceAimedAt(item as ShipItem))
                && SurfaceAim.IsAimedAtSurfaceForItems(item as ShipItem);
        }

        private void RestartIdleTime()
        {
            lastActivityTime = Time.time;
        }

        private void LateUpdate()
        {
            try
            {
                if (isExtended && currentItem != null && placedFrame == Time.frameCount)
                    currentItem.transform.rotation = placedRotation;
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(ModConfig.ExtendedSmallItemsRotation, error);
            }
        }

        /// <summary>
        /// Returns whether the held <paramref name="item"/>, just picked up, was picked up by pointing at it with the
        /// rotation modifier key held, and its rules let that keep its pose.
        /// </summary>
        public static bool IsPickedUpWithModifierKey(PickupableItem item)
        {
            return ModInput.IsClickModifierHeld()
                && ItemRuleBook.AllowsInput(item, rules => rules.PickupInPlace)
                && item.held != null
                && GoPointerFields.PointedAtButton != null
                && GoPointerFields.PointedAtButton(item.held) == item;
        }

        /// <summary>
        /// Starts holding the current item like a big item where it is now.
        /// </summary>
        private void Begin()
        {
            GoPointer holder = currentItem.held;
            Transform hand = holder.transform;
            Transform item = currentItem.transform;
            Vector3 positionInHand = hand.InverseTransformPoint(item.position);
            GoPointerFields.BigItemLocalPos(holder) = positionInHand;
            GoPointerFields.DecolLocalPos(holder) = positionInHand;
            GoPointerFields.BigItemLocalRot(holder) = Quaternion.Inverse(hand.rotation) * item.rotation;

            savedHeldRotationOffset = currentItem.heldRotationOffset;
            currentItem.heldRotationOffset = 0f;
            isExtended = true;
            RestartIdleTime();
            DeftHandsApi.RaiseEnteredExtendedHold(currentItem);
        }

        /// <summary>
        /// Stops holding the current item like a big item, drops any push or pull still easing it, and lets its holder
        /// ease it back into the hand.
        /// </summary>
        private void EaseBackIntoHand()
        {
            isExtended = false;
            PushPullHandler.GetInstance().Stop();
            currentItem.heldRotationOffset = savedHeldRotationOffset;
            GoPointerFields.TimerAfterPickup(currentItem.held) = 0f;
            DeftHandsApi.RaiseLeftExtendedHold(currentItem);
        }

        /// <summary>
        /// Stops holding the current item, which was just let go, like a big item, and remembers it when it stays in
        /// the world.
        /// </summary>
        private void PutDown()
        {
            isExtended = false;
            if (currentItem == null)
                return;

            currentItem.heldRotationOffset = savedHeldRotationOffset;
            if (IsInWorld(currentItem))
                putDowns.Remember(currentItem);

            DeftHandsApi.RaiseLeftExtendedHold(currentItem);
        }

        /// <summary>
        /// Returns whether <paramref name="item"/>, just let go, lies in the world rather than in an inventory slot, a
        /// crate or a cargo hold.
        /// </summary>
        private static bool IsInWorld(PickupableItem item)
        {
            if (item is ShipItem shipItem && shipItem.GetCurrentInventorySlot() > -1)
                return false;

            return item.gameObject.activeInHierarchy && (item.transform.localScale - Vector3.one).sqrMagnitude < 1e-4f;
        }
    }
}
