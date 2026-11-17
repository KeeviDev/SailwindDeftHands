using DeftHands.Runtime;
using HarmonyLib;

namespace DeftHands.Patches
{
    /// <summary>
    /// Forgets how items were hung when a save loads, so items hanging from then on count as hanging since the load.
    /// </summary>
    [HarmonyPatch(typeof(SaveLoadManager), nameof(SaveLoadManager.LoadGame))]
    public static class HungItemMemoryPatch
    {
        [HarmonyPrefix]
        private static void Prefix()
        {
            HungItemPose.ForgetAll();
        }
    }
}
