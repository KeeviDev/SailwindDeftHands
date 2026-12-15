using DeftHands.Api;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Rates how heavy a held item feels for Weight Simulation, from its mass with its contents.
    /// </summary>
    internal static class ItemWeight
    {
        /// <summary>
        /// Maps the item's mass to a 0..1 heaviness factor: no effect at or below
        /// <see cref="WeightEffectThreshold"/>, full effect at or above
        /// <see cref="WeightEffectCap"/>, with <see cref="WeightCurvePower"/> shaping the ramp.
        /// </summary>
        private const float WeightEffectThreshold = 0f;
        private const float WeightEffectCap = 900f;
        private const float WeightCurvePower = 0.4f;

        /// <summary>
        /// Returns how heavy <paramref name="item"/> feels, from 0 (weightless) to 1 (full preset strength): as its
        /// rules say, or by the mass its rules give or its own with its contents. Items that aren't a ShipItem and have
        /// no such rules are treated as weightless.
        /// </summary>
        public static float GetHeaviness(PickupableItem item)
        {
            if (ItemRuleBook.TryGet(item, rules => rules.Heaviness, out float heaviness))
                return Mathf.Clamp01(heaviness);

            float ownMass = item is ShipItem shipItem ? GetMassWithContents(shipItem) : 0f;
            float mass = ItemRuleBook.Get(item, rules => rules.Mass, ownMass);
            float t = Mathf.InverseLerp(WeightEffectThreshold, WeightEffectCap, mass);
            return Mathf.Pow(t, WeightCurvePower);
        }

        /// <summary>
        /// Returns the mass the game gives <paramref name="item"/> with what it holds, such as a crate's goods or a
        /// barrel's liquid, or its empty mass while the item has no rigidbody yet.
        /// </summary>
        private static float GetMassWithContents(ShipItem item)
        {
            ItemRigidbody itemBody = item.GetItemRigidbody();
            Rigidbody body = itemBody != null ? itemBody.GetBody() : null;
            return body != null ? body.mass : item.mass;
        }
    }
}
