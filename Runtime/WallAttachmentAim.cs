using DeftHands.Api;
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
        /// <see cref="WallPlacement.AimsForHanging"/>, it hits nothing while the holder points at a button; otherwise
        /// the point and normal the item's rules aim it at count as the hit when they give them, and the ray is the
        /// holder's <see cref="LineOfSight"/> in attachment space when they don't, reaching the wall reach its rules or
        /// <see cref="ModConfig.WallAttachmentReach"/> give beyond the item's <see cref="HoldDepth"/>, passing through
        /// the item itself, trigger colliders and colliders its rules don't count as surfaces, and hitting only
        /// <see cref="GameLayers.HangingSurfaces"/>. Otherwise it is <paramref name="itemRay"/>, cast up to
        /// <paramref name="maxDistance"/>.
        /// </summary>
        public static bool Raycast(Ray itemRay, out RaycastHit hit, float maxDistance, ShipItem item)
        {
            if (item.held == null || !WallPlacement.AimsForHanging(item))
                return Physics.Raycast(itemRay, out hit, maxDistance);

            if (PointsAtButton(item.held))
            {
                hit = default;
                return false;
            }

            Ray sight = LineOfSight(item.held);
            Vector3 origin = AttachmentSpace.ToAttachmentSpace(item, sight.origin);
            if (ItemRuleBook.SetsAim(item))
                return TryAimByRules(item, origin, out hit);

            Vector3 direction = AttachmentSpace.ToAttachmentSpace(item, item.held.transform.rotation) * Vector3.forward;
            float reach = HoldDepth.Of(item) + ItemRuleBook.Get(
                item, rules => rules.WallReach, ModConfig.WallAttachmentReach.Value);
            return RaycastPastItem(new Ray(origin, direction), reach, item, out hit);
        }

        /// <summary>
        /// Gets the hit, in attachment space, at the point and normal the rules of <paramref name="item"/> aim it at,
        /// with its distance from <paramref name="origin"/>, and returns whether they gave them.
        /// </summary>
        private static bool TryAimByRules(ShipItem item, Vector3 origin, out RaycastHit hit)
        {
            hit = default;
            if (!ItemRuleBook.TryAim(item, out Vector3 point, out Vector3 normal))
                return false;

            Vector3 pointInAttachmentSpace = AttachmentSpace.ToAttachmentSpace(item, point);
            hit.point = pointInAttachmentSpace;
            hit.normal = AttachmentSpace.ToAttachmentSpace(item, Quaternion.FromToRotation(Vector3.up, normal))
                * Vector3.up;
            hit.distance = Vector3.Distance(origin, pointInAttachmentSpace);
            return true;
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
                if (OwnParts.Contains(Hits[i].transform) || !ItemRuleBook.CountsAsHangSurface(item, Hits[i].collider))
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
