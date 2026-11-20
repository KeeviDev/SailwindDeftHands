using DeftHands.Configuration;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Finds the spot a held wall-attachable item attaches to along its holder's line of sight instead of the item's
    /// own forward axis, while <see cref="ModConfig.EasyWallHanging"/> is on and runs.
    /// </summary>
    internal static class WallAttachmentAim
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[64];

        private static readonly ItemParts OwnParts = new ItemParts();

        /// <summary>
        /// Returns the line of sight of <paramref name="holder"/>, in the visible world.
        /// </summary>
        public static Ray LineOfSight(GoPointer holder)
        {
            return new Ray(holder.transform.position, holder.transform.forward);
        }

        /// <summary>
        /// Casts the ray that finds where <paramref name="item"/> attaches and returns whether it hit a surface. While
        /// <see cref="ModConfig.EasyWallHanging"/> is on and runs, it hits nothing while the holder points at a button,
        /// and otherwise the ray is the holder's <see cref="LineOfSight"/> in attachment space, reaches
        /// <see cref="ModConfig.WallAttachmentReach"/> beyond the item's <see cref="HoldDepth"/>, passes through the
        /// item itself and trigger colliders and hits only <see cref="GameLayers.HangingSurfaces"/>; otherwise it is
        /// <paramref name="itemRay"/>, cast up to <paramref name="maxDistance"/>.
        /// </summary>
        public static bool Raycast(Ray itemRay, out RaycastHit hit, float maxDistance, ShipItem item)
        {
            if (!FeatureGuard.IsOn(ModConfig.EasyWallHanging) || item.held == null)
                return Physics.Raycast(itemRay, out hit, maxDistance);

            if (PointsAtButton(item.held))
            {
                hit = default;
                return false;
            }

            Ray sight = LineOfSight(item.held);
            Vector3 origin = AttachmentSpace.ToAttachmentSpace(item, sight.origin);
            Vector3 direction = AttachmentSpace.ToAttachmentSpace(item, item.held.transform.rotation) * Vector3.forward;
            float reach = HoldDepth.Of(item) + ModConfig.WallAttachmentReach.Value;
            return RaycastPastItem(new Ray(origin, direction), reach, item, out hit);
        }

        private static bool PointsAtButton(GoPointer holder)
        {
            return GoPointerFields.PointedAtButton != null && GoPointerFields.PointedAtButton(holder) != null;
        }

        private static bool RaycastPastItem(Ray ray, float maxDistance, ShipItem item, out RaycastHit nearest)
        {
            nearest = default;
            bool found = false;
            OwnParts.Collect(item);
            int count = Physics.RaycastNonAlloc(
                ray, Hits, maxDistance, GameLayers.HangingSurfaces, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (OwnParts.Contains(Hits[i].transform))
                    continue;

                if (!found || Hits[i].distance < nearest.distance)
                {
                    nearest = Hits[i];
                    found = true;
                }
            }

            OwnParts.Clear();
            return found;
        }
    }
}
