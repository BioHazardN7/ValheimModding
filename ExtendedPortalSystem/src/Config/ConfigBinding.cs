using BepInEx.Configuration;
using System;
using System.Collections.Generic;
using System.Reflection;
using Jotunn.Extensions;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Binds config entries so that (a) synced ones are server-authoritative (admin only) and
    /// (b) the Configuration Manager lists the entries of a section in the order they were bound,
    /// instead of alphabetically.
    /// </summary>
    internal static class ConfigBinding
    {
        // The next Order number of each section, so that entries show in the Configuration Manager in the order they were bound.
        private static readonly Dictionary<string, int> NextOrder = new Dictionary<string, int>();

        internal static ConfigEntry<T> Bind<T>(ConfigFile config, string section, string key, T value, string description, bool synced,
            Action<ConfigEntryBase> customDrawer = null)
        {
            ConfigurationManagerAttributes attributes = new ConfigurationManagerAttributes
            {
                IsAdminOnly = synced,
                IsAdvanced = false
            };
            SetOrder(attributes, NextOrderFor(section));
            if (customDrawer != null) { SetMember(attributes, "CustomDrawer", customDrawer); }

            return config.Bind(section, key, value, new ConfigDescription(description, null, attributes));
        }

        // Higher Order is listed first by the Configuration Manager.
        private static int NextOrderFor(string section)
        {
            int order = NextOrder.TryGetValue(section, out int current) ? current : 1000;
            NextOrder[section] = order - 1;
            return order;
        }

        // Set through reflection so a Jotunn version without this member still compiles and runs.
        // The member is looked up once; AccessTools is not used because it logs a warning for every miss.
        private static readonly PropertyInfo OrderProperty =
            typeof(ConfigurationManagerAttributes).GetProperty("Order", BindingFlags.Public | BindingFlags.Instance);
        // The Order member of the Configuration Manager attributes when it is a field (see SetOrder).
        private static readonly FieldInfo OrderField =
            typeof(ConfigurationManagerAttributes).GetField("Order", BindingFlags.Public | BindingFlags.Instance);

        // Sets a public property or field by name (the Configuration Manager attributes differ a little between Jotunn versions).
        private static void SetMember(ConfigurationManagerAttributes attributes, string name, object value)
        {
            PropertyInfo property = typeof(ConfigurationManagerAttributes).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (property != null && property.CanWrite) { property.SetValue(attributes, value, null); return; }

            FieldInfo field = typeof(ConfigurationManagerAttributes).GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (field != null) { field.SetValue(attributes, value); }
        }

        /// <summary>Sets the Order of a Configuration Manager attribute: a property in some Jotunn versions, a field in others.</summary>
        private static void SetOrder(ConfigurationManagerAttributes attributes, int order)
        {
            if (OrderProperty != null && OrderProperty.CanWrite) { OrderProperty.SetValue(attributes, order, null); }
            else if (OrderField != null) { OrderField.SetValue(attributes, order); }
        }
    }
}
