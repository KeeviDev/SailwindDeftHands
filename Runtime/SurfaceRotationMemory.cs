using DeftHands.Api;
using DeftHands.Configuration;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Remembers the rotation an item lay at on a table or other surface for items when it was picked up, relative to
    /// that surface's frame facing the player, so that the surfaces it is aimed at next can start it at the same
    /// rotation relative to theirs. While Keep Placement Rotation is on, it remembers it without a time limit and for
    /// each item, through drops, inventory slots and other held items, and also remembers the rotation an item was put
    /// down at or turned to on a surface.
    /// </summary>
    internal sealed class SurfaceRotationMemory
    {
        /// <summary>
        /// Seconds after an item that isn't flat is picked up from a surface for items during which its rotation there
        /// is remembered.
        /// </summary>
        private const float NonFlatItemMemoryTime = 20f;

        /// <summary>The items <see cref="FurniturePlacement"/> put down.</summary>
        private readonly PutDownMemory placedItems = new PutDownMemory(() => KeepsRotation);

        /// <summary>The rotations remembered for items let go while Keep Placement Rotation was on.</summary>
        private readonly Dictionary<ShipItem, RememberedRotation> itemRotations =
            new Dictionary<ShipItem, RememberedRotation>();

        /// <summary>The items picked up since the save loaded.</summary>
        private readonly HashSet<ShipItem> pickedUpItems = new HashSet<ShipItem>();

        /// <summary>The item the current memory belongs to, or null.</summary>
        private ShipItem heldItem;

        /// <summary>The rotation remembered for <see cref="heldItem"/>, or null.</summary>
        private RememberedRotation current;

        private static bool KeepsRotation => ModConfig.KeepPlacementRotation.Value;

        /// <summary>Returns whether the rules of <paramref name="item"/> allow remembering its rotation.</summary>
        private static bool RemembersFor(ShipItem item)
        {
            return ItemRuleBook.Allows(item, rules => rules.RotationMemory);
        }

        /// <summary>
        /// Remembers that <paramref name="item"/> was just put down on a surface for items by
        /// <see cref="FurniturePlacement"/>, and, while Keep Placement Rotation is on, the rotation it was put down at.
        /// </summary>
        /// <param name="surfaceFrame">The frame of the surface, facing the player, the item was put down in.</param>
        public void NotePlaced(ShipItem item, ItemShape shape, Quaternion surfaceFrame)
        {
            placedItems.Remember(item);
            if (!KeepsRotation || shape == null || !RemembersFor(item))
                return;

            var placed = new RememberedRotation(Quaternion.Inverse(surfaceFrame) * item.transform.rotation, shape);
            if (item == heldItem)
                current = placed;
            else
                itemRotations[item] = placed;
        }

        /// <summary>
        /// Remembers, while Keep Placement Rotation is on, the rotation the held <paramref name="item"/> was given on
        /// the surface it was just aimed away from, as if it had been picked up from there.
        /// </summary>
        /// <param name="rotationOnSurface">The item's rotation relative to the frame of that surface facing the
        /// player.</param>
        public void NoteLeftSurface(ShipItem item, ItemShape shape, Quaternion rotationOnSurface)
        {
            if (!KeepsRotation || shape == null || item != heldItem || !RemembersFor(item))
                return;

            current = new RememberedRotation(rotationOnSurface, shape);
        }

        /// <summary>
        /// Takes over from the previous held item, which keeps its remembered rotation while Keep Placement Rotation is
        /// on, and remembers the rotation <paramref name="item"/>, just picked up, lay at on a table or other surface
        /// for items, when it was put down there within <see cref="PutDownMemory.ResumeTime"/> seconds or picked up
        /// with the rotation modifier key: for <see cref="FurniturePlacement.MemoryTime"/> seconds, or for
        /// <see cref="NonFlatItemMemoryTime"/> seconds and through rotations in the hand when the item isn't
        /// flat. While Keep Placement Rotation is on, both are remembered without a time limit, so is the rotation of
        /// an item that isn't flat and lies there since the save loaded, and an item picked up anywhere else gets back
        /// the rotation remembered for it. Must be called before its physics twin leaves where it lay.
        /// </summary>
        /// <param name="wasHung">Whether the item was taken off a surface it was hung on since the save loaded,
        /// which leaves nothing remembered.</param>
        public void OnPickup(ShipItem item, ItemShape shape, bool wasHung)
        {
            KeepPreviousItemRotation();
            Forget();
            heldItem = item;
            if (item == null)
                return;

            bool isFirstPickup = NotePickedUp(item);
            bool liesSinceLoad = isFirstPickup && KeepsRotation && shape != null && !shape.IsFlat;
            bool wasPlaced = placedItems.WasPutDownRecently(item);
            if (wasHung)
            {
                itemRotations.Remove(item);
                return;
            }

            bool takesItsPose = wasPlaced || liesSinceLoad || ExtendedHold.IsPickedUpWithModifierKey(item);
            bool hasRotation = KeepsRotation && itemRotations.ContainsKey(item);
            if (!takesItsPose && !hasRotation)
                return;

            ItemRigidbody body = item.GetItemRigidbody();
            if (body == null || shape == null)
                return;

            if (PickupSurface.LiesOnSurfaceForItems(item, shape, out Vector3 supportNormal))
            {
                itemRotations.Remove(item);
                if (takesItsPose)
                    current = TakeRotationAtPickup(item, shape, body, supportNormal);
                return;
            }

            if (hasRotation)
            {
                current = itemRotations[item];
                itemRotations.Remove(item);
            }
        }

        /// <summary>
        /// Gets the rotation, relative to the surface's frame facing the player, the held <paramref name="item"/> is to
        /// start a surface at, and returns whether one is remembered.
        /// </summary>
        public bool TryGet(ShipItem item, out Quaternion rotationOnSurface)
        {
            rotationOnSurface = Quaternion.identity;
            if (current == null || item != heldItem || !current.IsKept || !RemembersFor(item))
                return false;

            rotationOnSurface = current.RotationOnSurface;
            return true;
        }

        /// <summary>
        /// Forgets the rotation remembered for the held item.
        /// </summary>
        public void Forget()
        {
            current = null;
        }

        /// <summary>
        /// Forgets the rotation remembered for the held item, unless rotations in the hand leave it remembered.
        /// </summary>
        public void ForgetUnlessKeptInHand()
        {
            if (current != null && !current.KeepsThroughHandRotation)
                Forget();
        }

        /// <summary>
        /// Forgets every item: the held one, the rotations remembered, and which items were put down or picked up.
        /// </summary>
        public void ForgetAll()
        {
            Forget();
            heldItem = null;
            placedItems.ForgetAll();
            itemRotations.Clear();
            pickedUpItems.Clear();
        }

        private void KeepPreviousItemRotation()
        {
            if (heldItem == null || !KeepsRotation)
                return;

            ForgetDestroyedItems();
            if (current != null)
                itemRotations[heldItem] = current;
            else
                itemRotations.Remove(heldItem);
        }

        /// <summary>
        /// Returns the rotation <paramref name="item"/>, just picked up, lay at relative to the frame, facing its
        /// holder, of what it lay on, whose normal is <paramref name="supportNormal"/>.
        /// </summary>
        private static RememberedRotation TakeRotationAtPickup(
            ShipItem item, ItemShape shape, ItemRigidbody body, Vector3 supportNormal)
        {
            bool restsOnFace = FurniturePlacement.RestsOnFace(item, shape.IsFlat, supportNormal);
            Vector3 up = restsOnFace ? supportNormal : AttachmentSpace.UpInWorld(item);
            Quaternion frame = FurniturePlacement.GetFacingFrame(item.held.transform, up);
            Quaternion rotation = AttachmentSpace.ToVisibleWorld(item, body.transform.rotation);
            return new RememberedRotation(Quaternion.Inverse(frame) * rotation, shape);
        }

        /// <summary>
        /// Notes that <paramref name="item"/> was picked up and returns whether it was not picked up before since the
        /// save loaded.
        /// </summary>
        private bool NotePickedUp(ShipItem item)
        {
            pickedUpItems.RemoveWhere(pickedUp => pickedUp == null);
            return pickedUpItems.Add(item);
        }

        private void ForgetDestroyedItems()
        {
            foreach (ShipItem item in itemRotations.Keys.Where(item => item == null).ToList())
                itemRotations.Remove(item);
        }

        /// <summary>
        /// A rotation an item had on a surface for items, relative to that surface's frame facing the player.
        /// </summary>
        private sealed class RememberedRotation
        {
            private readonly float takenTime;

            private readonly float memoryTime;

            public RememberedRotation(Quaternion rotationOnSurface, ItemShape shape)
            {
                RotationOnSurface = rotationOnSurface;
                KeepsThroughHandRotation = !shape.IsFlat;
                takenTime = Time.time;
                memoryTime = KeepsThroughHandRotation ? NonFlatItemMemoryTime : FurniturePlacement.MemoryTime;
            }

            /// <summary>Gets the rotation relative to the surface's frame facing the player.</summary>
            public Quaternion RotationOnSurface { get; }

            /// <summary>Gets whether a rotation in the hand leaves it remembered.</summary>
            public bool KeepsThroughHandRotation { get; }

            /// <summary>Gets whether it is still remembered: within its time, or at any time while Keep Placement
            /// Rotation is on.</summary>
            public bool IsKept => KeepsRotation || Time.time - takenTime <= memoryTime;
        }
    }
}
