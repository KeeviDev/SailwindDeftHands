using DeftHands.Runtime;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace DeftHands.Patches
{
    /// <summary>
    /// Makes the per-frame code of every game item that reads its own Euler angles, such as the code that keeps mugs,
    /// pots, pipes and compasses level in the hand, read them through <see cref="HeldItemHeading"/>.
    /// </summary>
    [HarmonyPatch]
    public static class HeldItemHeadingPatch
    {
        private static readonly MethodInfo GetTransform =
            AccessTools.PropertyGetter(typeof(Component), nameof(Component.transform));

        private static readonly MethodInfo GetEulerAngles =
            AccessTools.PropertyGetter(typeof(Transform), nameof(Transform.eulerAngles));

        private static readonly MethodInfo ReadEulerAngles =
            AccessTools.Method(typeof(HeldItemHeading), nameof(HeldItemHeading.ReadEulerAngles));

        /// <summary>
        /// Returns the ExtraLateUpdate overrides of the game's items that read their own Euler angles.
        /// </summary>
        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (Type type in AccessTools.GetTypesFromAssembly(typeof(PickupableItem).Assembly))
            {
                if (!typeof(PickupableItem).IsAssignableFrom(type))
                    continue;

                MethodInfo method = AccessTools.DeclaredMethod(type, nameof(PickupableItem.ExtraLateUpdate));
                if (method != null && method.GetMethodBody() != null && ReadsOwnEulerAngles(method))
                    yield return method;
            }
        }

        /// <summary>
        /// Replaces each read of the item's own Euler angles with <see cref="HeldItemHeading.ReadEulerAngles"/>.
        /// </summary>
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            for (int index = 2; index < codes.Count; index++)
            {
                if (!IsOwnEulerAnglesRead(codes, index))
                    continue;

                codes[index - 1].opcode = OpCodes.Nop;
                codes[index - 1].operand = null;
                codes[index].opcode = OpCodes.Call;
                codes[index].operand = ReadEulerAngles;
            }

            return codes;
        }

        private static bool ReadsOwnEulerAngles(MethodInfo method)
        {
            List<CodeInstruction> codes = PatchProcessor.GetOriginalInstructions(method);
            for (int index = 2; index < codes.Count; index++)
            {
                if (IsOwnEulerAnglesRead(codes, index))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Returns whether the instruction at <paramref name="index"/> reads the Euler angles of the transform of the
        /// item whose method <paramref name="codes"/> belong to.
        /// </summary>
        private static bool IsOwnEulerAnglesRead(List<CodeInstruction> codes, int index)
        {
            return codes[index].Calls(GetEulerAngles)
                && codes[index - 1].Calls(GetTransform)
                && codes[index - 2].IsLdarg(0);
        }
    }
}
