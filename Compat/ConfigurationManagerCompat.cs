using BepInEx;
using BepInEx.Bootstrap;
using System;

namespace DeftHands.Compat
{
    /// <summary>
    /// Updates Configuration Manager's window when that plugin is installed.
    /// </summary>
    internal static class ConfigurationManagerCompat
    {
        private const string PluginGuid = "com.bepis.bepinex.configurationmanager";

        private const string RebuildMethodName = "BuildSettingList";

        /// <summary>
        /// Makes Configuration Manager build its list of settings again, so that the lists of values in it show the
        /// names the values have now.
        /// </summary>
        public static void RebuildSettingList()
        {
            if (!Chainloader.PluginInfos.TryGetValue(PluginGuid, out PluginInfo plugin) || plugin.Instance == null)
                return;

            plugin.Instance.GetType()
                .GetMethod(RebuildMethodName, Type.EmptyTypes)
                ?.Invoke(plugin.Instance, null);
        }
    }
}
