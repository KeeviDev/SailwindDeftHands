using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Rates how heavy a held item feels for Weight Simulation, from its ShipItem.mass.
    /// </summary>
    internal static class ItemWeight
    {
        /// <summary>
        /// Maps ShipItem.mass to a 0..1 heaviness factor: no effect at or below
        /// <see cref="WeightEffectThreshold"/>, full effect at or above
        /// <see cref="WeightEffectCap"/>, with <see cref="WeightCurvePower"/> shaping the ramp.
        /// </summary>
        private const float WeightEffectThreshold = 0f;
        private const float WeightEffectCap = 900f;
        private const float WeightCurvePower = 0.4f;

        /// <summary>
        /// Returns how heavy <paramref name="item"/> feels, from 0 (weightless) to 1 (full preset strength). Items
        /// that aren't a ShipItem are treated as weightless.
        /// </summary>
        public static float GetHeaviness(PickupableItem item)
        {
            if (!(item is ShipItem shipItem))
                return 0f;

            float t = Mathf.InverseLerp(WeightEffectThreshold, WeightEffectCap, shipItem.mass);
            return Mathf.Pow(t, WeightCurvePower);
        }
    }
}
