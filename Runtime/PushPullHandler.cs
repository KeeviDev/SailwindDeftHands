using DeftHands.Api;
using DeftHands.Configuration;
using DeftHands.Utils;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Eases the held item to each distance Push/Pull Control requests over the following
    /// frames. Adds each frame's share of the movement to the item's current distance rather than
    /// writing a cached target, since other code can change it between frames.
    /// </summary>
    public class PushPullHandler : MonoBehaviour
    {
        /// <summary>
        /// Approximate time the held item takes to ease to the distance requested by scrolling, in seconds.
        /// </summary>
        private const float SmoothTime = 0.12f;

        /// <summary>Remaining distance below which the rest is applied at once and smoothing stops.</summary>
        private const float SettleThreshold = 0.0005f;

        /// <summary>
        /// Rate at which the game moves a held big item toward where its push away from colliders
        /// points, per second.
        /// </summary>
        private const float GamePushOutRate = 3f;

        /// <summary>Time over which the push-back against pushing or pulling is averaged, in seconds.</summary>
        private const float PushBackAveragingTime = 0.2f;

        /// <summary>
        /// Push-back, in units per second taken off the push or pull, from which the game's push
        /// away from colliders is overridden.
        /// </summary>
        private const float PushOutOverrideStartRate = 0.7f;

        /// <summary>
        /// Push-back, in units per second, below which the override stops.
        /// </summary>
        private const float PushOutOverrideStopRate = 0.45f;

        /// <summary>
        /// Metres per second the controller's stick pushes or pulls the item, pushed all the way.
        /// </summary>
        private const float StickPushSpeed = 3f;

        /// <summary>
        /// Metres per second the controller's stick moves an item being hung into or out from its surface, pushed all
        /// the way.
        /// </summary>
        private const float StickDepthSpeed = 0.4f;

        private const float MinHoldDistance = 0.5f;

        private const float MaxHoldDistance = 2f;
        private const float MinBigItemDistance = 1f;
        private const float MaxBigItemDistance = 3f;


        private static PushPullHandler instance;

        private PickupableItem currentItem;

        /// <summary>Total distance requested by scrolling since smoothing last settled.</summary>
        private float requestedOffset;

        /// <summary>Portion of <see cref="requestedOffset"/> already applied to the held item.</summary>
        private float appliedOffset;

        /// <summary>Mathf.SmoothDamp's own internal velocity state for appliedOffset.</summary>
        private float smoothVelocity;

        /// <summary>
        /// How much of the push or pull the game's push away from colliders tries to take back per
        /// second, averaged over roughly <see cref="PushBackAveragingTime"/>.
        /// </summary>
        private float pushBackRate;

        private bool overridesPushOut;

        /// <summary>Holds the hold distance each item had before a push or pull in the hand first changed it.</summary>
        private readonly Dictionary<PickupableItem, float> handDistancesBeforePush =
            new Dictionary<PickupableItem, float>();

        /// <summary>Gets whether a push or pull is still easing the held item to its new distance.</summary>
        public bool IsMoving => requestedOffset != appliedOffset;

        /// <summary>
        /// Returns the distance a push or pull still has to move the held <paramref name="item"/>, positive farther
        /// away, or 0 when none is easing it.
        /// </summary>
        public float GetPendingOffset(PickupableItem item)
        {
            return item != null && item == currentItem ? requestedOffset - appliedOffset : 0f;
        }

        public static PushPullHandler GetInstance()
        {
            if (instance == null)
                instance = PersistentObject.Create<PushPullHandler>();

            return instance;
        }

        private void Awake()
        {
            ModConfig.ExtendedSmallItemsRotation.SettingChanged += OnExtendedRotationChanged;
        }

        private void OnDestroy()
        {
            ModConfig.ExtendedSmallItemsRotation.SettingChanged -= OnExtendedRotationChanged;
        }

        private void OnExtendedRotationChanged(object sender, EventArgs args)
        {
            if (ModConfig.ExtendedSmallItemsRotation.Value)
                RestoreHandDistances();
        }

        /// <summary>
        /// Gives every item a push or pull moved in the hand back the hold distance it had before, and drops any push
        /// or pull still easing the held item.
        /// </summary>
        private void RestoreHandDistances()
        {
            Stop();
            foreach (KeyValuePair<PickupableItem, float> entry in handDistancesBeforePush)
            {
                if (entry.Key != null)
                    entry.Key.holdDistance = entry.Value;
            }

            handDistancesBeforePush.Clear();
        }

        /// <summary>
        /// Takes this frame's push of the held item away from colliders into account and returns
        /// whether to cancel it: true while a push or pull is in progress and the game has been
        /// pushing back against it hard enough.
        /// </summary>
        /// <param name="collisionChecker">The collision checker the push comes from.</param>
        /// <param name="pushOut">The push as the game computed it, in the checker's local space.</param>
        public bool UpdatePushOutOverride(PickupableItemCollisionChecker collisionChecker, Vector3 pushOut)
        {
            if (currentItem == null || currentItem.colChecker != collisionChecker || currentItem.held == null)
                return false;

            if (requestedOffset == appliedOffset)
            {
                pushBackRate = 0f;
                overridesPushOut = false;
                return false;
            }

            float pushDirection = Mathf.Sign(requestedOffset - appliedOffset);
            Vector3 pushOutInWorld = currentItem.transform.TransformVector(pushOut);
            float alongPush = Vector3.Dot(pushOutInWorld, currentItem.held.transform.forward) * pushDirection;
            float pushBack = Mathf.Max(0f, -alongPush) * GamePushOutRate;
            pushBackRate = Mathf.Lerp(pushBackRate, pushBack, 1f - Mathf.Exp(-Time.deltaTime / PushBackAveragingTime));

            if (pushBackRate >= PushOutOverrideStartRate)
                overridesPushOut = true;
            else if (pushBackRate < PushOutOverrideStopRate)
                overridesPushOut = false;

            return overridesPushOut;
        }

        /// <summary>
        /// Registers the currently held item and discards any movement still in progress.
        /// </summary>
        public void SetCurrentItem(PickupableItem item)
        {
            currentItem = item;
            ResetSmoothing();
        }

        /// <summary>
        /// Drops any push or pull still easing the held item to its new distance.
        /// </summary>
        public void Stop()
        {
            ResetSmoothing();
        }

        /// <summary>
        /// Stops the handler's updates and drops any push or pull still easing the held item.
        /// </summary>
        public static void Disable()
        {
            if (instance == null)
                return;

            instance.enabled = false;
            instance.ResetSmoothing();
        }

        /// <summary>Forgets the hold distances items had before a push or pull in the hand.</summary>
        public static void ForgetHandDistances()
        {
            if (instance != null)
                instance.handDistancesBeforePush.Clear();
        }

        /// <summary>
        /// Returns whether push and pull move the held <paramref name="item"/>: its rules allow it and don't say it
        /// uses the keys, and it is on no surface for items, neither placed there by
        /// <see cref="FurniturePlacement.IsPlacing"/> nor shown there by the game
        /// (<see cref="FurniturePlacement.IsShownByGame"/>).
        /// </summary>
        public static bool CanMove(PickupableItem item)
        {
            return item != null
                && ItemRuleBook.AllowsInput(item, rules => rules.PushPull)
                && !FurniturePlacement.IsPlacing(item)
                && !FurniturePlacement.IsShownByGame(item);
        }

        /// <summary>
        /// Queues a distance change for the held item, eased in over the following frames on
        /// top of any movement still in progress, while <see cref="CanMove"/>.
        /// </summary>
        /// <param name="delta">Distance to add; positive moves the item farther away.</param>
        public void Nudge(float delta)
        {
            if (!CanMove(currentItem))
                return;

            requestedOffset += delta;
        }

        private void Update()
        {
            try
            {
                MoveWithStick();
                EaseHeldItem();
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.Core, error);
            }
        }

        /// <summary>
        /// Pushes or pulls the held item, or moves an item being hung into or out from its surface, by this frame's
        /// up/down push of the controller's right stick, as <see cref="ControllerControls.Move"/> says, unless the item
        /// is easing into the pose of a reset.
        /// </summary>
        private void MoveWithStick()
        {
            ControllerControls.StickMove move = ControllerControls.Move;
            if (move == ControllerControls.StickMove.None || RotationHandler.GetInstance().IsResetting)
                return;

            float push = ControllerControls.Stick.y * Time.deltaTime;
            if (move == ControllerControls.StickMove.PushPull)
                Nudge(push * StickPushSpeed);
            else if (WallAttachmentAdjustment.CanSetDepth(currentItem))
                WallAttachmentAdjustment.AddDepth(push * StickDepthSpeed);
        }

        /// <summary>
        /// Applies this frame's share of the queued movement. Discards whatever remains once a distance limit is
        /// reached or <see cref="CanMove"/> turns false.
        /// </summary>
        private void EaseHeldItem()
        {
            if (currentItem == null || currentItem.held == null)
            {
                SetCurrentItem(null);
                return;
            }

            if (!CanMove(currentItem))
            {
                ResetSmoothing();
                return;
            }

            if (requestedOffset == appliedOffset)
                return;

            float nextOffset = Mathf.Abs(requestedOffset - appliedOffset) < SettleThreshold
                ? requestedOffset
                : Mathf.SmoothDamp(appliedOffset, requestedOffset, ref smoothVelocity, SmoothTime);

            bool isWithinLimits = MoveHeldItem(nextOffset - appliedOffset);
            appliedOffset = nextOffset;

            if (!isWithinLimits || appliedOffset == requestedOffset)
                ResetSmoothing();
        }

        private void ResetSmoothing()
        {
            requestedOffset = 0f;
            appliedOffset = 0f;
            smoothVelocity = 0f;
            pushBackRate = 0f;
            overridesPushOut = false;
        }

        /// <summary>
        /// Moves the held item closer or farther, within the distance limits for its kind of item, holding a small item
        /// like a big item first when it can be.
        /// </summary>
        /// <param name="step">Distance to add; positive moves the item farther away.</param>
        /// <returns>False if a distance limit cut the move short.</returns>
        private bool MoveHeldItem(float step)
        {
            if (GoPointerFields.BigItemLocalPos != null && GoPointerFields.DecolLocalPos != null
                && ExtendedHold.GetInstance().TryHoldLikeBig(currentItem))
                return MoveBigItem(step);

            if (!handDistancesBeforePush.ContainsKey(currentItem))
                handDistancesBeforePush[currentItem] = currentItem.holdDistance;

            float requestedHoldDistance = currentItem.holdDistance + step;
            currentItem.holdDistance = ClampTowardRange(
                currentItem.holdDistance,
                requestedHoldDistance,
                MinDistance(currentItem, MinSmallItemDistance(currentItem)),
                MaxDistance(currentItem, MaxHoldDistance));
            return currentItem.holdDistance == requestedHoldDistance;
        }

        /// <summary>
        /// Moves the actual position of an item held like a big item (the holding GoPointer's decolLocalPos) and brings
        /// its intended position (bigItemLocalPos) to the same depth, within the distance limits for its kind of item.
        /// </summary>
        /// <param name="step">Distance to add to the depth.</param>
        /// <returns>False if a distance limit cut the move short.</returns>
        private bool MoveBigItem(float step)
        {
            ref Vector3 actual = ref GoPointerFields.DecolLocalPos(currentItem.held);
            float requestedDepth = actual.z + step;
            float min = currentItem.big ? MinBigItemDistance : MinSmallItemDistance(currentItem);
            float max = currentItem.big ? MaxBigItemDistance : MaxHoldDistance;
            actual.z = ClampTowardRange(
                actual.z, requestedDepth, MinDistance(currentItem, min), MaxDistance(currentItem, max));
            GoPointerFields.BigItemLocalPos(currentItem.held).z = actual.z;

            return actual.z == requestedDepth;
        }

        /// <summary>
        /// Returns the closest distance, in metres, the small <paramref name="item"/> is pulled to in the hand or held
        /// like a big item: <see cref="CloseUpHold.MinDistance"/> for an item that can be held close up, otherwise
        /// <see cref="MinHoldDistance"/> or the item's initial hold distance, whichever is closer.
        /// </summary>
        private static float MinSmallItemDistance(PickupableItem item)
        {
            if (CloseUpHold.CanHoldCloseUp(item))
                return CloseUpHold.MinDistance;

            return Mathf.Min(MinHoldDistance, PickupableItemUtils.GetInitialHoldDistance(item));
        }

        /// <summary>
        /// Returns the closest distance, in metres, the rules of <paramref name="item"/> let it be pulled to, or
        /// <paramref name="usual"/> when they give none.
        /// </summary>
        private static float MinDistance(PickupableItem item, float usual)
        {
            return ItemRuleBook.Get(item, rules => rules.MinHoldDistance, usual);
        }

        /// <summary>
        /// Returns the farthest distance, in metres, the rules of <paramref name="item"/> let it be pushed to, or
        /// <paramref name="usual"/> when they give none.
        /// </summary>
        private static float MaxDistance(PickupableItem item, float usual)
        {
            return ItemRuleBook.Get(item, rules => rules.MaxHoldDistance, usual);
        }

        /// <summary>
        /// Clamps <paramref name="requested"/> to [<paramref name="min"/>, <paramref name="max"/>]
        /// widened to include <paramref name="current"/>.
        /// </summary>
        private static float ClampTowardRange(float current, float requested, float min, float max)
        {
            return Mathf.Clamp(requested, Mathf.Min(current, min), Mathf.Max(current, max));
        }
    }
}
