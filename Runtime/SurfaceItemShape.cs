using System.Collections.Generic;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Aims a held item at the real shape of the item it is aimed at: the solid colliders of that item's physics twin,
    /// which can differ from the colliders the look ray hits on the item itself.
    /// </summary>
    internal static class SurfaceItemShape
    {
        /// <summary>
        /// Distance, in metres, back along the look ray from the point it hit from which the twin is aimed at.
        /// </summary>
        private const float AimBack = 1.5f;

        private static readonly List<Collider> TwinColliders = new List<Collider>();

        /// <summary>
        /// Aims the look ray of the holder of <paramref name="heldItem"/>, through <paramref name="point"/> where it
        /// hit, at the physics twin of the item it points at, and replaces <paramref name="point"/> and
        /// <paramref name="normal"/>, in the visible world, with where it hits the twin first.
        /// </summary>
        /// <returns>False, leaving both as they are, when the ray misses the twin.</returns>
        public static bool TryAimAtTwin(ShipItem heldItem, ref Vector3 point, ref Vector3 normal)
        {
            ShipItem surfaceItem = GetSurfaceItem(heldItem);
            if (surfaceItem == null || !TryGetTwinColliders(surfaceItem))
                return false;

            Vector3 direction = (point - heldItem.held.transform.position).normalized;
            if (direction == Vector3.zero)
                return false;

            Quaternion toTwin = AttachmentSpace.ToAttachmentSpace(surfaceItem, Quaternion.identity);
            var ray = new Ray(
                AttachmentSpace.ToAttachmentSpace(surfaceItem, point - direction * AimBack),
                toTwin * direction);
            if (!TryRaycastTwin(ray, AimBack * 2f, out RaycastHit hit))
                return false;

            point = AttachmentSpace.ToVisibleWorld(surfaceItem, hit.point);
            normal = (Quaternion.Inverse(toTwin) * hit.normal).normalized;
            return true;
        }

        /// <summary>
        /// Fills <see cref="TwinColliders"/> with the solid colliders of the physics twin of
        /// <paramref name="surfaceItem"/>, and returns whether there are any.
        /// </summary>
        private static bool TryGetTwinColliders(ShipItem surfaceItem)
        {
            TwinColliders.Clear();
            ItemRigidbody twin = surfaceItem.GetItemRigidbody();
            if (twin == null)
                return false;

            twin.GetComponentsInChildren(TwinColliders);
            TwinColliders.RemoveAll(collider => !collider.enabled || collider.isTrigger);
            return TwinColliders.Count > 0;
        }

        private static bool TryRaycastTwin(Ray ray, float maxDistance, out RaycastHit nearest)
        {
            nearest = default;
            bool isHit = false;
            foreach (Collider collider in TwinColliders)
            {
                if (!collider.Raycast(ray, out RaycastHit hit, maxDistance))
                    continue;

                if (!isHit || hit.distance < nearest.distance)
                    nearest = hit;

                isHit = true;
            }

            return isHit;
        }

        private static ShipItem GetSurfaceItem(ShipItem heldItem)
        {
            if (heldItem == null || heldItem.held == null || GoPointerFields.PointedAtButton == null)
                return null;

            GoPointerButton button = GoPointerFields.PointedAtButton(heldItem.held);
            return button != null ? button.GetComponent<ShipItem>() : null;
        }
    }
}
