using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace DeftHands.Api
{
    /// <summary>
    /// Keeps the rules other mods registered and answers, for an item, what they say about it. Each item is matched
    /// against the registrations once, until rules are added or removed.
    /// </summary>
    internal static class ItemRuleBook
    {
        private sealed class Registration
        {
            public Registration(Func<PickupableItem, bool> appliesTo, ItemRules rules)
            {
                AppliesTo = appliesTo;
                Rules = rules;
            }

            public Func<PickupableItem, bool> AppliesTo { get; }

            public ItemRules Rules { get; }
        }

        private static readonly ItemRules[] NoRules = new ItemRules[0];

        private static readonly List<Registration> Registrations = new List<Registration>();

        private static readonly HashSet<string> ReportedErrors = new HashSet<string>();

        /// <summary>Smallest squared length of a normal an attachment aim may give.</summary>
        private const float MinNormalSqrMagnitude = 1e-6f;

        private static ConditionalWeakTable<PickupableItem, ItemRules[]> matches =
            new ConditionalWeakTable<PickupableItem, ItemRules[]>();

        public static void Add(Func<PickupableItem, bool> appliesTo, ItemRules rules)
        {
            Registrations.Add(new Registration(appliesTo, rules));
            matches = new ConditionalWeakTable<PickupableItem, ItemRules[]>();
        }

        /// <summary>Removes every registration of <paramref name="rules"/>.</summary>
        public static void Remove(ItemRules rules)
        {
            Registrations.RemoveAll(registration => registration.Rules == rules);
            matches = new ConditionalWeakTable<PickupableItem, ItemRules[]>();
        }

        /// <summary>Returns whether a registered rule pauses Deft Hands for <paramref name="item"/>.</summary>
        public static bool IsPaused(PickupableItem item)
        {
            return Says(item, rules => rules.IsPaused);
        }

        /// <summary>
        /// Returns whether a feature works for <paramref name="item"/>: it isn't paused and none of its rules returns
        /// false from the rule <paramref name="select"/> picks.
        /// </summary>
        public static bool Allows(PickupableItem item, Func<ItemRules, Func<PickupableItem, bool>> select)
        {
            ItemRules[] matched = RulesFor(item);
            if (matched.Length == 0)
                return true;

            foreach (ItemRules rules in matched)
            {
                if (Ask(rules, rules.IsPaused, item, false) || !Ask(rules, select(rules), item, true))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Returns whether a feature driven by Deft Hands' keys works for <paramref name="item"/>: it
        /// <see cref="Allows"/> and no rule says the item uses the keys right now.
        /// </summary>
        public static bool AllowsInput(PickupableItem item, Func<ItemRules, Func<PickupableItem, bool>> select)
        {
            return Allows(item, select) && !Says(item, rules => rules.UsesKeys);
        }

        /// <summary>
        /// Returns whether any of the rules of <paramref name="item"/> returns true from the rule
        /// <paramref name="select"/> picks.
        /// </summary>
        public static bool Says(PickupableItem item, Func<ItemRules, Func<PickupableItem, bool>> select)
        {
            foreach (ItemRules rules in RulesFor(item))
            {
                if (Ask(rules, select(rules), item, false))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Gets the value the first of the rules of <paramref name="item"/> that sets the rule
        /// <paramref name="select"/> picks gives, and returns whether one does.
        /// </summary>
        public static bool TryGet<T>(
            PickupableItem item, Func<ItemRules, Func<PickupableItem, T>> select, out T value)
        {
            return TryGetUsable(item, select, null, out value);
        }

        /// <summary>
        /// Gets the number the first of the rules of <paramref name="item"/> that sets the rule
        /// <paramref name="select"/> picks gives, and returns whether one does; NaN counts as not set.
        /// </summary>
        public static bool TryGet(
            PickupableItem item, Func<ItemRules, Func<PickupableItem, float>> select, out float value)
        {
            return TryGetUsable(item, select, number => !float.IsNaN(number), out value);
        }

        /// <summary>
        /// Gets the rotation the first of the rules of <paramref name="item"/> that sets the rule
        /// <paramref name="select"/> picks gives, normalized, and returns whether one does; a rotation far from unit
        /// length, such as all zeros, counts as not set.
        /// </summary>
        public static bool TryGet(
            PickupableItem item, Func<ItemRules, Func<PickupableItem, Quaternion>> select, out Quaternion value)
        {
            if (!TryGetUsable(item, select, IsUsableRotation, out value))
                return false;

            value = Quaternion.Normalize(value);
            return true;
        }

        /// <summary>
        /// Returns the value the rules of <paramref name="item"/> give for the rule <paramref name="select"/> picks,
        /// or <paramref name="fallback"/> when none sets it.
        /// </summary>
        public static T Get<T>(PickupableItem item, Func<ItemRules, Func<PickupableItem, T>> select, T fallback)
        {
            return TryGet(item, select, out T value) ? value : fallback;
        }

        /// <summary>
        /// Returns the number the rules of <paramref name="item"/> give for the rule <paramref name="select"/> picks,
        /// or <paramref name="fallback"/> when none sets it to a number.
        /// </summary>
        public static float Get(
            PickupableItem item, Func<ItemRules, Func<PickupableItem, float>> select, float fallback)
        {
            return TryGet(item, select, out float value) ? value : fallback;
        }

        /// <summary>
        /// Returns the rotation the rules of <paramref name="item"/> give for the rule <paramref name="select"/> picks,
        /// or <paramref name="fallback"/> when none sets a usable one.
        /// </summary>
        public static Quaternion Get(
            PickupableItem item, Func<ItemRules, Func<PickupableItem, Quaternion>> select, Quaternion fallback)
        {
            return TryGet(item, select, out Quaternion value) ? value : fallback;
        }

        /// <summary>
        /// Returns whether a rule of <paramref name="item"/> gives where it attaches in place of Deft Hands' aim.
        /// </summary>
        public static bool SetsAim(PickupableItem item)
        {
            return Find(item, rules => rules.Aim) != null;
        }

        /// <summary>
        /// Gets the point and normal, in the visible world, the first attachment aim of the rules of
        /// <paramref name="item"/> gives, and returns false when it attaches nowhere, gives a point or normal that
        /// can't be used, or none of the rules aims it.
        /// </summary>
        public static bool TryAim(ShipItem item, out Vector3 point, out Vector3 normal)
        {
            point = default;
            normal = default;
            foreach (ItemRules rules in RulesFor(item))
            {
                if (rules.Aim == null)
                    continue;

                try
                {
                    return rules.Aim(item, out point, out normal) && IsUsableAim(point, normal);
                }
                catch (Exception error)
                {
                    Report(rules, error);
                    return false;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns whether <paramref name="collider"/> counts as a surface <paramref name="item"/> can hang on: none of
        /// its rules says it doesn't.
        /// </summary>
        public static bool CountsAsHangSurface(PickupableItem item, Collider collider)
        {
            foreach (ItemRules rules in RulesFor(item))
            {
                if (rules.HangSurface == null)
                    continue;

                try
                {
                    if (!rules.HangSurface(item, collider))
                        return false;
                }
                catch (Exception error)
                {
                    Report(rules, error);
                }
            }

            return true;
        }

        /// <summary>
        /// Returns the first of the rules of <paramref name="item"/> that sets the delegate <paramref name="select"/>
        /// picks, or null when none does.
        /// </summary>
        public static TDelegate Find<TDelegate>(PickupableItem item, Func<ItemRules, TDelegate> select)
            where TDelegate : class
        {
            foreach (ItemRules rules in RulesFor(item))
            {
                TDelegate rule = select(rules);
                if (rule != null)
                    return rule;
            }

            return null;
        }

        /// <summary>
        /// Gives this frame's rotation <paramref name="input"/> to the rotation handlers of the rules of
        /// <paramref name="item"/>, and returns whether one of them used it.
        /// </summary>
        /// <param name="input">Degrees left/right and up/down.</param>
        public static bool HandlesRotation(PickupableItem item, Vector2 input)
        {
            foreach (ItemRules rules in RulesFor(item))
            {
                if (rules.HandleRotation == null)
                    continue;

                try
                {
                    if (rules.HandleRotation(item, input))
                        return true;
                }
                catch (Exception error)
                {
                    Report(rules, error);
                }
            }

            return false;
        }

        /// <summary>
        /// Logs <paramref name="error"/> thrown by a rule of <paramref name="rules"/>, once for each error.
        /// </summary>
        public static void Report(ItemRules rules, Exception error)
        {
            string key = rules.GetHashCode() + error.GetType().FullName + error.Message;
            if (ReportedErrors.Add(key))
                Plugin.Log.LogError("A Deft Hands item rule of another mod failed; Deft Hands uses its usual behaviour "
                    + "for it instead: " + error);
        }

        /// <summary>
        /// Gets the value the first of the rules of <paramref name="item"/> that sets the rule
        /// <paramref name="select"/> picks gives, when <paramref name="isUsable"/> accepts it or is null, and returns
        /// whether one does. A rule that gives a value <paramref name="isUsable"/> rejects is reported once and
        /// skipped.
        /// </summary>
        private static bool TryGetUsable<T>(
            PickupableItem item,
            Func<ItemRules, Func<PickupableItem, T>> select,
            Func<T, bool> isUsable,
            out T value)
        {
            foreach (ItemRules rules in RulesFor(item))
            {
                Func<PickupableItem, T> rule = select(rules);
                if (rule == null)
                    continue;

                try
                {
                    value = rule(item);
                    if (isUsable == null || isUsable(value))
                        return true;

                    ReportUnusable(rules, value);
                }
                catch (Exception error)
                {
                    Report(rules, error);
                }
            }

            value = default;
            return false;
        }

        private static bool IsUsableRotation(Quaternion rotation)
        {
            float squaredLength = Quaternion.Dot(rotation, rotation);
            return squaredLength > 0.5f && squaredLength < 1.5f;
        }

        private static bool IsUsableAim(Vector3 point, Vector3 normal)
        {
            float pointSum = point.x + point.y + point.z;
            return !float.IsNaN(pointSum)
                && !float.IsInfinity(pointSum)
                && normal.sqrMagnitude > MinNormalSqrMagnitude
                && !float.IsInfinity(normal.sqrMagnitude);
        }

        /// <summary>
        /// Logs, once for each rule set and value, that a rule of <paramref name="rules"/> gave
        /// <paramref name="value"/>, which can't be used.
        /// </summary>
        private static void ReportUnusable<T>(ItemRules rules, T value)
        {
            string key = rules.GetHashCode() + "unusable" + value;
            if (ReportedErrors.Add(key))
                Plugin.Log.LogError("A Deft Hands item rule of another mod gave " + value + ", which can't be used; "
                    + "Deft Hands uses its usual behaviour for it instead.");
        }

        private static bool Ask(ItemRules rules, Func<PickupableItem, bool> rule, PickupableItem item, bool fallback)
        {
            if (rule == null)
                return fallback;

            try
            {
                return rule(item);
            }
            catch (Exception error)
            {
                Report(rules, error);
                return fallback;
            }
        }

        private static ItemRules[] RulesFor(PickupableItem item)
        {
            if (Registrations.Count == 0 || item == null)
                return NoRules;

            if (!matches.TryGetValue(item, out ItemRules[] matched))
            {
                matched = Match(item);
                matches.Add(item, matched);
            }

            return matched;
        }

        private static ItemRules[] Match(PickupableItem item)
        {
            var matched = new List<ItemRules>();
            foreach (Registration registration in Registrations)
            {
                try
                {
                    if (registration.AppliesTo(item))
                        matched.Add(registration.Rules);
                }
                catch (Exception error)
                {
                    Report(registration.Rules, error);
                }
            }

            return matched.Count == 0 ? NoRules : matched.ToArray();
        }
    }
}
