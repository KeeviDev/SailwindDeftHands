using DeftHands.Configuration;
using DeftHands.Utils;
using System.Collections.Generic;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Resets the held item's orientation and eases the item into its new pose over a short time, longer for heavier
    /// items while Rotation Inertia is on.
    /// </summary>
    internal sealed class OrientationReset
    {
        /// <summary>
        /// Time, in seconds, a reset takes while Rotation Inertia is off, and the least it takes while it is on.
        /// </summary>
        private const float BaseDuration = 0.15f;

        /// <summary>Time, in seconds, the Standard weight preset adds for the heaviest items.</summary>
        private const float StandardWeightDuration = 0.6f;

        /// <summary>Time, in seconds, the Light weight preset adds for the heaviest items.</summary>
        private const float LightWeightDuration = 0.25f;

        /// <summary>Smallest turn, in degrees, the item is eased through rather than given at once.</summary>
        private const float MinEasedAngle = 0.5f;

        /// <summary>Smallest change of a small item's tilt, in degrees, the item is eased through.</summary>
        private const float MinEasedTilt = 0.5f;

        /// <summary>Smallest change of depth into a surface, in metres, the item is eased through.</summary>
        private const float MinEasedDepth = 0.001f;

        private readonly List<Easing> easings = new List<Easing>();

        private PickupableItem item;

        private float duration;

        private float elapsed;

        /// <summary>Gets whether the held item is still easing into the pose the last reset gave it.</summary>
        public bool IsEasing => easings.Count > 0;

        /// <summary>
        /// Resets the orientation of the held <paramref name="heldItem"/> and starts easing it into its new pose. An
        /// item placed on a surface for items turns back to its resting rotation there, facing the player's heading,
        /// and stays held the way it was; in the hand, a big item stands upright in <see cref="RotationFrame"/>,
        /// facing the player's heading, and a small item stops being held like a big item and goes back into the usual
        /// hold, at the tilt it rests at there (<see cref="PickupableItemUtils.GetRestingHeldRotationOffset"/>), while
        /// the rotation remembered for the next surface stays. Any roll, tilt or depth it was given for hanging goes
        /// back to upright, flat and none.
        /// </summary>
        public void Start(PickupableItem heldItem)
        {
            Stop();
            item = heldItem;
            duration = GetDuration(heldItem);
            elapsed = 0f;

            if (FurniturePlacement.IsPlacing(heldItem))
                ResetOnSurface();
            else
                ResetInHand();
        }

        /// <summary>
        /// Resets the orientation of the held big <paramref name="heldItem"/> as <see cref="Start"/> does, and turns the
        /// item to its new pose within the current frame, even after its holder has posed it for the frame.
        /// </summary>
        public void ResetBigItemAtOnce(PickupableItem heldItem)
        {
            Start(heldItem);
            foreach (Easing easing in easings)
                easing.MoveTo(heldItem, 1f);

            Stop();
            BigItemRotation.TurnToHolderPose(heldItem);
        }

        /// <summary>
        /// Moves the held item on toward the pose the last reset gave it, by the time since the last frame. Each part
        /// of the pose stops easing once other code changes it.
        /// </summary>
        public void Update()
        {
            if (!IsEasing)
                return;

            if (item == null || item.held == null)
            {
                Stop();
                return;
            }

            elapsed += Time.deltaTime;
            float progress = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            float share = Mathf.SmoothStep(0f, 1f, progress);
            for (int i = easings.Count - 1; i >= 0; i--)
            {
                if (!easings[i].MoveTo(item, share))
                    easings.RemoveAt(i);
            }

            if (progress >= 1f)
                Stop();
        }

        /// <summary>
        /// Stops easing the held item, leaving it in the pose it has now.
        /// </summary>
        public void Stop()
        {
            easings.Clear();
            item = null;
        }

        /// <summary>
        /// Returns the time, in seconds, a reset of <paramref name="heldItem"/> takes: <see cref="BaseDuration"/>, plus
        /// the weight preset's share by the item's heaviness while Rotation Inertia is on.
        /// </summary>
        private static float GetDuration(PickupableItem heldItem)
        {
            if (!ModConfig.RotationInertiaEnabled.Value)
                return BaseDuration;

            float weightDuration = ModConfig.WeightPreset.Value == RotationWeightPreset.Light
                ? LightWeightDuration
                : StandardWeightDuration;
            return BaseDuration + ItemWeight.GetHeaviness(heldItem) * weightDuration;
        }

        private void ResetOnSurface()
        {
            FurniturePlacement placement = FurniturePlacement.GetInstance();
            Quaternion from = placement.RotationOnSurface;
            if (placement.IsTurned)
                easings.Add(new SurfaceEasing(from));
            else
                placement.TurnTowardRest(from, 1f);
        }

        private void ResetInHand()
        {
            bool isSmallHeldLikeBig = !item.big && ExtendedHold.IsHeldLikeBig(item);
            float tiltBefore = item.heldRotationOffset;
            ExtendedHold.GetInstance().ReturnToHand(item);
            ResetRoll();
            ResetWallAdjustment();
            if (item.big)
            {
                StandUpright();
                return;
            }

            item.heldRotationOffset = PickupableItemUtils.GetRestingHeldRotationOffset(item);
            bool changesPose = isSmallHeldLikeBig || Mathf.Abs(item.heldRotationOffset - tiltBefore) >= MinEasedTilt;
            if (changesPose && GoPointerFields.TimerAfterPickup != null)
                easings.Add(new HandEasing());
        }

        private void ResetRoll()
        {
            WallAttachmentRoll.ReleaseBigItemDeadzone();
            if (Mathf.Abs(WallAttachmentRoll.Roll) >= MinEasedAngle)
                easings.Add(new RollEasing(WallAttachmentRoll.Roll));
            else
                WallAttachmentRoll.Roll = 0f;
        }

        private void ResetWallAdjustment()
        {
            Quaternion orientation = WallAttachmentAdjustment.Orientation;
            float depth = WallAttachmentAdjustment.Depth;
            bool isAdjusted = Quaternion.Angle(orientation, Quaternion.identity) >= MinEasedAngle
                || Mathf.Abs(depth) >= MinEasedDepth;
            if (isAdjusted)
                easings.Add(new WallAdjustmentEasing(orientation, depth));
            else
                WallAttachmentAdjustment.Reset();
        }

        /// <summary>
        /// Starts turning the held big item upright in <see cref="RotationFrame"/>, facing the player's heading, through
        /// the frame its facing is kept in (<see cref="BigItemFacing.GetKeptReference"/>).
        /// </summary>
        private void StandUpright()
        {
            if (GoPointerFields.BigItemLocalRot == null)
            {
                item.heldRotationOffset = 0f;
                return;
            }

            GoPointer holder = item.held;
            BigItemFacing.KeepFacing(holder);
            Quaternion holderRotation = holder.transform.rotation;
            Quaternion tilt = Quaternion.AngleAxis(item.heldRotationOffset, Vector3.right);
            Quaternion shown = holderRotation * tilt * GoPointerFields.BigItemLocalRot(holder);
            Quaternion upright = BigItemRotation.GetUprightRotation(holder);
            item.heldRotationOffset = 0f;

            if (Quaternion.Angle(shown, upright) < MinEasedAngle)
            {
                GoPointerFields.BigItemLocalRot(holder) = Quaternion.Inverse(holderRotation) * upright;
                return;
            }

            Quaternion rotationInHand = Quaternion.Inverse(holderRotation) * shown;
            GoPointerFields.BigItemLocalRot(holder) = rotationInHand;
            Quaternion toReference = Quaternion.Inverse(BigItemFacing.GetKeptReference(holder));
            easings.Add(new BigItemEasing(toReference * shown, toReference * upright, rotationInHand));
        }

        /// <summary>Eases one part of the held item's pose into the pose a reset gave it.</summary>
        private abstract class Easing
        {
            /// <summary>
            /// Moves its part of the pose of <paramref name="heldItem"/> <paramref name="share"/> of the way from where
            /// the reset found it to where the reset puts it, and returns whether it keeps easing: false once other
            /// code has changed that part.
            /// </summary>
            /// <param name="share">0 at the reset, 1 at its end.</param>
            public abstract bool MoveTo(PickupableItem heldItem, float share);
        }

        /// <summary>
        /// Eases a small item into the usual hold through the holder's own pickup ease, over the reset's time. Puts the
        /// item straight into the usual hold in a frame its holder would let it go or charge a throw with it there, so
        /// the holder does that at once.
        /// </summary>
        private sealed class HandEasing : Easing
        {
            /// <summary>The rate, per second, at which the holder raises its pickup timer before using it.</summary>
            private const float GamePickupEaseRate = 4f;

            /// <summary>
            /// Difference from the expected pickup timer above which other code counts as having set it.
            /// </summary>
            private const float TimerTolerance = 0.0001f;

            /// <summary>The share of the way to the usual hold still left after the last frame.</summary>
            private float remainingShare = 1f;

            private float expectedTimer = float.NaN;

            public override bool MoveTo(PickupableItem heldItem, float share)
            {
                ref float timer = ref GoPointerFields.TimerAfterPickup(heldItem.held);
                if (!float.IsNaN(expectedTimer) && Mathf.Abs(timer - expectedTimer) > TimerTolerance)
                    return false;

                if (IsLettingGo(heldItem))
                {
                    timer = 1f;
                    return false;
                }

                float remaining = 1f - share;
                float step = remainingShare > 0f ? 1f - remaining / remainingShare : 1f;
                remainingShare = remaining;
                timer = step - Time.deltaTime * GamePickupEaseRate;
                expectedTimer = step;
                return true;
            }

            /// <summary>
            /// Returns whether the holder of <paramref name="heldItem"/> would let it go or charge a throw with it this
            /// frame if it were in the usual hold: the item is a ship item, the holder points at nothing outside a
            /// cursor menu, and the player holds the key that charges a throw, releases the throw key, or releases the
            /// pick-up key while the item may be dropped where it is.
            /// </summary>
            private static bool IsLettingGo(PickupableItem heldItem)
            {
                GoPointer holder = heldItem.held;
                if (heldItem.GetComponent<ShipItem>() == null || IsPointingAtButton(holder) || IsInCursorMenu(holder))
                    return false;

                if (GameInput.GetKey(InputName.Throw)
                    || (Settings.autoThrow && GameInput.GetKey(InputName.PickUp))
                    || GameInput.GetKeyUp(InputName.Throw))
                    return true;

                PickupableItemCollisionChecker checker = heldItem.colChecker;
                return GameInput.GetKeyUp(InputName.PickUp)
                    && (checker.collisions <= 0 || checker.allowObstructedDropping);
            }

            private static bool IsPointingAtButton(GoPointer holder)
            {
                return GoPointerFields.PointedAtButton != null && GoPointerFields.PointedAtButton(holder) != null;
            }

            private static bool IsInCursorMenu(GoPointer holder)
            {
                return holder.type == GoPointer.PointerType.crosshairMouse && GameState.inCursorMenu;
            }
        }

        /// <summary>
        /// Turns a big item in the hand into a target rotation, both measured in the frame its facing is kept in.
        /// </summary>
        private sealed class BigItemEasing : Easing
        {
            /// <summary>
            /// Turn of the item in the hand, in degrees, above which other code counts as having turned it.
            /// </summary>
            private const float TakeoverAngle = 0.5f;

            private readonly Quaternion from;

            private readonly Quaternion to;

            private Quaternion lastRotationInHand;

            public BigItemEasing(Quaternion from, Quaternion to, Quaternion rotationInHand)
            {
                this.from = from;
                this.to = to;
                lastRotationInHand = rotationInHand;
            }

            public override bool MoveTo(PickupableItem heldItem, float share)
            {
                GoPointer holder = heldItem.held;
                if (Quaternion.Angle(GoPointerFields.BigItemLocalRot(holder), lastRotationInHand) > TakeoverAngle)
                    return false;

                Quaternion rotation = BigItemFacing.GetKeptReference(holder) * Quaternion.Slerp(from, to, share);
                lastRotationInHand = Quaternion.Inverse(holder.transform.rotation) * rotation;
                GoPointerFields.BigItemLocalRot(holder) = lastRotationInHand;
                heldItem.heldRotationOffset = 0f;
                return true;
            }
        }

        /// <summary>Turns an item placed on a surface for items back to its resting rotation there.</summary>
        private sealed class SurfaceEasing : Easing
        {
            private readonly Quaternion from;

            private Quaternion lastRotation;

            public SurfaceEasing(Quaternion from)
            {
                this.from = from;
                lastRotation = from;
            }

            public override bool MoveTo(PickupableItem heldItem, float share)
            {
                FurniturePlacement placement = FurniturePlacement.GetInstance();
                if (!FurniturePlacement.IsPlacing(heldItem) || placement.RotationOnSurface != lastRotation)
                    return false;

                placement.TurnTowardRest(from, share);
                lastRotation = placement.RotationOnSurface;
                return true;
            }
        }

        /// <summary>Rolls a small wall-attachable item back to upright.</summary>
        private sealed class RollEasing : Easing
        {
            private readonly float from;

            private float lastRoll;

            public RollEasing(float from)
            {
                this.from = from;
                lastRoll = from;
            }

            public override bool MoveTo(PickupableItem heldItem, float share)
            {
                if (WallAttachmentRoll.Roll != lastRoll)
                    return false;

                WallAttachmentRoll.Roll = Mathf.Lerp(from, 0f, share);
                lastRoll = WallAttachmentRoll.Roll;
                return true;
            }
        }

        /// <summary>Turns an item on its wall back upright and flat against it, at no depth.</summary>
        private sealed class WallAdjustmentEasing : Easing
        {
            private readonly Quaternion fromOrientation;

            private readonly float fromDepth;

            private Quaternion lastOrientation;

            private float lastDepth;

            public WallAdjustmentEasing(Quaternion fromOrientation, float fromDepth)
            {
                this.fromOrientation = fromOrientation;
                this.fromDepth = fromDepth;
                lastOrientation = fromOrientation;
                lastDepth = fromDepth;
            }

            public override bool MoveTo(PickupableItem heldItem, float share)
            {
                if (WallAttachmentAdjustment.Orientation != lastOrientation
                    || WallAttachmentAdjustment.Depth != lastDepth)
                    return false;

                WallAttachmentAdjustment.RestorePose(
                    Quaternion.Slerp(fromOrientation, Quaternion.identity, share),
                    Mathf.Lerp(fromDepth, 0f, share));
                lastOrientation = WallAttachmentAdjustment.Orientation;
                lastDepth = WallAttachmentAdjustment.Depth;
                return true;
            }
        }
    }
}
