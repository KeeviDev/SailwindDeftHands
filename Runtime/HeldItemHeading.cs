using DeftHands.Api;
using DeftHands.Configuration;
using System;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Reads the Euler angles of a held item for the game's per-frame code that keeps the item level in the hand by
    /// keeping only the heading of those angles.
    /// </summary>
    internal static class HeldItemHeading
    {
        /// <summary>
        /// Returns the Euler angles of <paramref name="item"/>. For a held item tilted past straight up or down, whose
        /// angles Unity reads upside down with the heading turned around, returns the same rotation read with the
        /// heading the item faces, so that keeping only the heading doesn't turn the item around.
        /// </summary>
        public static Vector3 ReadEulerAngles(PickupableItem item)
        {
            Transform transform = item.transform;
            Vector3 angles = transform.eulerAngles;
            try
            {
                if (transform.up.y >= 0f || item.held == null || !FeatureGuard.IsRunning(FeatureGuard.Core)
                    || ItemRuleBook.Says(item, rules => rules.OwnsPose))
                    return angles;
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(FeatureGuard.Core, error);
                return angles;
            }

            return new Vector3(180f - angles.x, angles.y + 180f, angles.z + 180f);
        }
    }
}
