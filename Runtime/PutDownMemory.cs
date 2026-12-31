using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Remembers when items were put down, so that picking one up again within <see cref="ResumeTime"/> seconds, or at
    /// any time while it remembers without a time limit, can resume how it was held.
    /// </summary>
    internal sealed class PutDownMemory
    {
        /// <summary>
        /// Seconds after being put down within which picking an item up again resumes how it was held.
        /// </summary>
        public const float ResumeTime = 20f;

        /// <summary>When each remembered item was put down, by Time.time.</summary>
        private readonly Dictionary<PickupableItem, float> putDownTimes = new Dictionary<PickupableItem, float>();

        private readonly Func<bool> remembersWithoutTimeLimit;

        public PutDownMemory()
            : this(() => false)
        {
        }

        /// <param name="remembersWithoutTimeLimit">Returns whether a put-down is remembered for as long as the item
        /// exists rather than for <see cref="ResumeTime"/> seconds.</param>
        public PutDownMemory(Func<bool> remembersWithoutTimeLimit)
        {
            this.remembersWithoutTimeLimit = remembersWithoutTimeLimit;
        }

        /// <summary>
        /// Remembers that <paramref name="item"/> was put down now.
        /// </summary>
        public void Remember(PickupableItem item)
        {
            ForgetOldPutDowns();
            putDownTimes[item] = Time.time;
        }

        /// <summary>
        /// Returns whether <paramref name="item"/>'s put-down is still remembered, and forgets it.
        /// </summary>
        public bool WasPutDownRecently(PickupableItem item)
        {
            if (!putDownTimes.TryGetValue(item, out float putDownTime))
                return false;

            putDownTimes.Remove(item);
            return IsRemembered(putDownTime);
        }

        public void ForgetAll()
        {
            putDownTimes.Clear();
        }

        private void ForgetOldPutDowns()
        {
            foreach (PickupableItem item in putDownTimes.Keys.ToList())
            {
                if (item == null || !IsRemembered(putDownTimes[item]))
                    putDownTimes.Remove(item);
            }
        }

        private bool IsRemembered(float putDownTime)
        {
            return remembersWithoutTimeLimit() || Time.time - putDownTime <= ResumeTime;
        }
    }
}
