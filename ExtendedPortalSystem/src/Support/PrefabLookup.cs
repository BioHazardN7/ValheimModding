using Jotunn.Managers;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Finds a prefab by name ignoring letter case, so "bronze", "Bronze" and "BRONZE" all mean the
    /// same item or crafting station in the config. The exact name is tried first through Jotunn;
    /// only a miss falls back to a case-insensitive index of the game's items and prefabs.
    /// </summary>
    internal static class PrefabLookup
    {
        // Prefabs by lower-case name.
        private static readonly Dictionary<string, GameObject> Index =
            new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The prefab with this name, or null. The exact name is tried first; otherwise the case-insensitive index is used (rebuilt on a miss, as items may have been added).</summary>
        internal static GameObject Find(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) { return null; }
            name = name.Trim();

            GameObject exact = PrefabManager.Instance.GetPrefab(name);
            if (exact != null) { return exact; }

            if (Index.TryGetValue(name, out GameObject cached) && cached != null) { return cached; }

            Rebuild();
            return Index.TryGetValue(name, out cached) && cached != null ? cached : null;
        }

        /// <summary>Fills the index from the game's items (ObjectDB) and prefabs (ZNetScene).</summary>
        private static void Rebuild()
        {
            Index.Clear();

            // Items first (every item is an object of ObjectDB), then everything the world can spawn, then the portals of this mod.
            if (ObjectDB.instance != null)
            {
                foreach (GameObject item in ObjectDB.instance.m_items) { Add(item); }
            }
            if (ZNetScene.instance != null)
            {
                foreach (GameObject prefab in ZNetScene.instance.m_prefabs) { Add(prefab); }
            }
            foreach (PortalDefinition portal in PortalManager.All)
            {
                Add(PrefabManager.Instance.GetPrefab(portal.PrefabName));
            }
        }

        /// <summary>Adds a prefab to the index unless a prefab of that name is already in it.</summary>
        private static void Add(GameObject prefab)
        {
            if (prefab != null && !Index.ContainsKey(prefab.name)) { Index[prefab.name] = prefab; }
        }
    }
}