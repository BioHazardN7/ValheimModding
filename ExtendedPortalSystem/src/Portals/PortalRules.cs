using System;
using System.Collections.Generic;

namespace ExtendedPortalSystem
{
    /// <summary>The result of checking the rules of a portal for a player.</summary>
    internal enum PortalAccess
    {
        Allowed,
        Disabled,
        ItemBlocked,
        KeyMissing
    }

    /// <summary>
    /// The teleport rules. Everything reads the live config entries, so nothing has to be rebuilt
    /// when a setting changes. All name comparisons ignore letter case.
    /// </summary>
    internal static class PortalRules
    {
        /// <summary>Order matters: disabled, then items, then keys. <paramref name="detail"/> names what blocked.</summary>
        internal static PortalAccess Evaluate(PortalDefinition portal, Inventory inventory, out string detail)
        {
            detail = "";
            // 1. A switched-off portal lets nobody through.
            if (!portal.Cfg.Enabled.Value) { return PortalAccess.Disabled; }

            // 2. Every item of the inventory must be allowed.
            if (!ItemsAllowed(portal, inventory, out string blockedItem))
            {
                detail = blockedItem;
                return PortalAccess.ItemBlocked;
            }

            // 3. All the keys the portal requires must be set in this world.
            if (!KeysSatisfied(portal, out string missingKey))
            {
                detail = missingKey;
                return PortalAccess.KeyMissing;
            }

            return PortalAccess.Allowed;
        }

        /// <summary>Whether the inventory may pass (the overload below also tells which item blocks it).</summary>
        internal static bool ItemsAllowed(PortalDefinition portal, Inventory inventory)
        {
            return ItemsAllowed(portal, inventory, out _);
        }

        /// <summary>
        /// True when the inventory may pass: Allow Everything is on, or every item the game marks as
        /// non-teleportable is listed in Allowed Items. Items the game allows anyway never block.
        /// </summary>
        internal static bool ItemsAllowed(PortalDefinition portal, Inventory inventory, out string blockedItem)
        {
            blockedItem = "";
            if (portal.Cfg.AllowEverything.Value) { return true; }
            if (inventory == null) { return true; }

            HashSet<string> allowed = portal.AllowedSet;
            foreach (ItemDrop.ItemData item in inventory.GetAllItems())
            {
                if (item.m_shared.m_teleportable) { continue; }

                // A non-teleportable item with no drop prefab cannot be matched against the list;
                // it blocks rather than slipping through.
                string name = item.m_dropPrefab != null ? item.m_dropPrefab.name : null;
                if (name == null || !allowed.Contains(name))
                {
                    blockedItem = name ?? item.m_shared.m_name;
                    return false;
                }
            }
            return true;
        }

        /// <summary>Whether the keys the portal needs are set (the overload below also tells which key is missing).</summary>
        internal static bool KeysSatisfied(PortalDefinition portal)
        {
            return KeysSatisfied(portal, out _);
        }

        /// <summary>
        /// True when Require Global Keys is off, or every key in Required Global Keys is set in the
        /// world. An empty list requires nothing.
        /// </summary>
        internal static bool KeysSatisfied(PortalDefinition portal, out string missingKey)
        {
            missingKey = "";
            if (!portal.Cfg.RequireGlobalKeys.Value) { return true; }

            List<string> keys = ListUtil.Split(portal.Cfg.RequiredGlobalKeys.Value);
            if (keys.Count == 0) { return true; }

            foreach (string key in keys)
            {
                // Valheim stores global keys in lower case.
                if (ZoneSystem.instance == null || !ZoneSystem.instance.GetGlobalKey(key.ToLowerInvariant()))
                {
                    missingKey = key;
                    return false;
                }
            }
            return true;
        }
    }
}