using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Keeps the point the player's look ray last hit in the space of the collider it hit, so that the point moves with
    /// that collider between physics steps, and tells whether the held item is aimed at a surface for items.
    /// </summary>
    internal static class SurfaceAim
    {
        private static Transform surface;

        private static Vector3 pointOnSurface;

        private static Vector3 normalOnSurface;

        /// <summary>Gets whether the look ray hit a collider that still exists.</summary>
        public static bool HasHit => surface != null;

        /// <summary>
        /// Returns whether <paramref name="item"/> can be put down on tables and other surfaces for items.
        /// </summary>
        public static bool CanBePutOnSurfacesForItems(ShipItem item) => !item.big;

        /// <summary>
        /// Returns whether the held small <paramref name="item"/> is aimed at a table or other surface for items to be
        /// set down there: its holder points at one, and <see cref="ToolAtFurniture"/> doesn't keep it off the surface.
        /// </summary>
        public static bool IsAimedAtSurfaceForItems(ShipItem item)
        {
            return IsPointedAtSurfaceForItems(item) && !ToolAtFurniture.IsKeptOffSurface(item);
        }

        /// <summary>
        /// Returns whether the holder of the held small <paramref name="item"/> points at a table or other surface for
        /// items.
        /// </summary>
        public static bool IsPointedAtSurfaceForItems(ShipItem item)
        {
            if (item == null
                || item.held == null
                || !CanBePutOnSurfacesForItems(item)
                || GoPointerFields.PointedAtButton == null)
                return false;

            GoPointerButton button = GoPointerFields.PointedAtButton(item.held);
            return button != null && button != item && button.allowPlacingItems;
        }

        /// <summary>
        /// Makes <paramref name="holder"/> point at nothing when the table or other surface for items its held item is
        /// aimed at lies farther along its look ray than <paramref name="reach"/>.
        /// </summary>
        public static void LeaveSurfaceOutOfReach(GoPointer holder, float reach)
        {
            if (!(holder.GetHeldItem() is ShipItem item)
                || !IsAimedAtSurfaceForItems(item)
                || IsWithinReach(holder, reach))
                return;

            GoPointerFields.PointedAtButton(holder).ForceUnlook();
            GoPointerFields.PointedAtButton(holder) = null;
            GoPointerFields.CurrentLookDistance(holder) = 0f;
        }

        /// <summary>
        /// Returns whether what <paramref name="holder"/> points at lies no farther along its look ray than
        /// <paramref name="reach"/>; always true when the game's look distance can't be read.
        /// </summary>
        public static bool IsWithinReach(GoPointer holder, float reach)
        {
            return GoPointerFields.CurrentLookDistance == null
                || GoPointerFields.CurrentLookDistance(holder) <= reach;
        }

        /// <summary>
        /// Records where the look ray of <paramref name="holder"/> hit in the physics step just run, when the holder
        /// cast it in that step. Must be called right after the holder's physics step.
        /// </summary>
        public static void Record(GoPointer holder)
        {
            if (GoPointerFields.Hit == null || !CastsLookRay(holder))
                return;

            RaycastHit hit = GoPointerFields.Hit(holder);
            surface = hit.collider != null ? hit.collider.transform : null;
            if (surface == null)
                return;

            pointOnSurface = surface.InverseTransformPoint(hit.point);
            normalOnSurface = surface.InverseTransformDirection(hit.normal);
        }

        /// <summary>
        /// Returns whether <paramref name="holder"/> casts its look ray, which the crosshair stops doing while a cursor
        /// menu such as the inventory is open.
        /// </summary>
        private static bool CastsLookRay(GoPointer holder)
        {
            return holder.type != GoPointer.PointerType.crosshairMouse || !GameState.inCursorMenu;
        }

        /// <summary>
        /// Gets the point the look ray hit and the surface normal there, in the visible world, and returns whether it
        /// hit a collider that still exists.
        /// </summary>
        public static bool TryGetHit(out Vector3 point, out Vector3 normal)
        {
            if (!HasHit)
            {
                point = default;
                normal = default;
                return false;
            }

            point = surface.TransformPoint(pointOnSurface);
            normal = surface.TransformDirection(normalOnSurface).normalized;
            return true;
        }
    }
}
