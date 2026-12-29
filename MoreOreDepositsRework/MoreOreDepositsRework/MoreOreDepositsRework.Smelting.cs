using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace MoreOreDepositsRework
{
    /// <summary>
    /// Rules of the "several pieces in, one out" ratio, shared by every station that smelts the gold ores
    /// (smelter, blast furnace, Armory_TW).
    /// </summary>
    internal static class SmelterRules
    {
        public const string PendingKey = "MoreOreDepositsRework_Pending_";

        /// <summary>How many pieces of this ore give one product (1 for every ore that is not part of the gold chain).</summary>
        public static int Ratio(string ore)
        {
            ReworkPlugin plugin = ReworkPlugin.Instance;
            if (plugin == null)
            {
                return 1;
            }
            if (ore == ReworkPlugin.GoldOreLowGradePrefabName)
            {
                return plugin.LowGradePerGoldOre;
            }
            if (ore == ReworkPlugin.GoldOrePrefabName)
            {
                return plugin.GoldOrePerIngot;
            }
            return 1;
        }

        public static ZDO GetZdo(Smelter smelter)
        {
            ZNetView nview = smelter ? smelter.GetComponent<ZNetView>() : null;
            return nview != null && nview.IsValid() ? nview.GetZDO() : null;
        }

        /// <summary>The queue of the station, as the game stores it: "item0", "item1", ...</summary>
        public static List<string> GetQueue(Smelter smelter, ZDO zdo)
        {
            var queue = new List<string>();
            int size = smelter.GetQueueSize();
            for (int i = 0; i < size; i++)
            {
                queue.Add(zdo.GetString("item" + i, ""));
            }
            return queue;
        }

        /// <summary>
        /// Index of the first queued ore that can be smelted, -1 if there is none. A gold ore can be smelted only when the
        /// pieces already consumed plus the queued ones make at least one full set.
        /// </summary>
        public static int FirstProcessable(List<string> queue, ZDO zdo)
        {
            for (int i = 0; i < queue.Count; i++)
            {
                string ore = queue[i];
                int ratio = Ratio(ore);
                if (ratio <= 1 || zdo.GetInt(PendingKey + ore, 0) + queue.FindAll(other => other == ore).Count >= ratio)
                {
                    return i;
                }
            }
            return -1;
        }
    }

    /// <summary>
    /// While a station works:
    /// 1) an incomplete set of gold ore is not smelted (no coal is used), other queued ores are moved in front of it;
    /// 2) the processing time is set for the ore that is smelted right now (a vanilla station has one time for all ores).
    /// Both happen where the game asks for the next ore, so they also work while the station catches up after the zone
    /// was unloaded.
    /// </summary>
    [HarmonyPatch]
    public static class SmelterQueuePatch
    {
        private static readonly Dictionary<int, float> OriginalSeconds = new Dictionary<int, float>();
        private static Smelter updating;
        private static bool failed;

        public static bool Prepare()
        {
            bool found = AccessTools.Method(typeof(Smelter), "GetQueuedOre") != null
                && AccessTools.Method(typeof(Smelter), "UpdateSmelter") != null;
            if (!found)
            {
                Jotunn.Logger.LogWarning("Smelter methods were not found: incomplete gold ore sets and the time per ore are not handled.");
            }
            return found;
        }

        [HarmonyPatch(typeof(Smelter), "UpdateSmelter")]
        [HarmonyPrefix]
        public static void UpdatePrefix(Smelter __instance)
        {
            updating = __instance;
        }

        [HarmonyPatch(typeof(Smelter), "UpdateSmelter")]
        [HarmonyFinalizer]
        public static void UpdateFinalizer()
        {
            updating = null;
        }

        [HarmonyPatch(typeof(Smelter), "GetQueuedOre")]
        [HarmonyPostfix]
        public static void QueuedOrePostfix(Smelter __instance, ref string __result)
        {
            ReworkPlugin plugin = ReworkPlugin.Instance;
            // other callers (e.g. returning the ores of a destroyed station) must see the real queue
            if (failed || plugin == null || !__instance || __instance != updating)
            {
                return;
            }

            try
            {
                ZNetView nview = __instance.GetComponent<ZNetView>();
                ZDO zdo = SmelterRules.GetZdo(__instance);
                if (zdo == null || !nview.IsOwner())
                {
                    return;
                }

                int id = __instance.GetInstanceID();
                float original;
                if (!OriginalSeconds.TryGetValue(id, out original))
                {
                    original = __instance.m_secPerProduct;
                    OriginalSeconds[id] = original;
                }

                if (!string.IsNullOrEmpty(__result))
                {
                    List<string> queue = SmelterRules.GetQueue(__instance, zdo);
                    int index = SmelterRules.FirstProcessable(queue, zdo);
                    if (index < 0)
                    {
                        __result = "";   // only incomplete sets: the station stands still
                    }
                    else if (index > 0)
                    {
                        string next = queue[index];
                        queue.RemoveAt(index);
                        queue.Insert(0, next);
                        for (int i = 0; i <= index; i++)
                        {
                            zdo.Set("item" + i, queue[i]);
                        }
                        __result = next;
                    }
                }

                float seconds = original;
                if (__result == ReworkPlugin.GoldOreLowGradePrefabName)
                {
                    seconds = plugin.SmelterSeconds;
                }
                else if (__result == ReworkPlugin.GoldOrePrefabName)
                {
                    seconds = plugin.BlastFurnaceSeconds;
                }
                __instance.m_secPerProduct = seconds;
            }
            catch (Exception ex)
            {
                failed = true;
                Jotunn.Logger.LogWarning("Handling of the smelter queue is disabled: " + ex.Message);
            }
        }
    }

    /// <summary>A station that only holds an incomplete set does not look like it is working (fire, smoke, sound).</summary>
    [HarmonyPatch]
    public static class SmelterActivePatch
    {
        public static bool Prepare()
        {
            return AccessTools.Method(typeof(Smelter), "IsActive") != null;
        }

        public static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(Smelter), "IsActive");
        }

        public static void Postfix(Smelter __instance, ref bool __result)
        {
            if (!__result)
            {
                return;
            }

            ZDO zdo = SmelterRules.GetZdo(__instance);
            if (zdo == null)
            {
                return;
            }

            List<string> queue = SmelterRules.GetQueue(__instance, zdo);
            if (queue.Count > 0 && SmelterRules.FirstProcessable(queue, zdo) < 0)
            {
                __result = false;
            }
        }
    }

    /// <summary>
    /// Pieces of an unfinished set that were already consumed are dropped when the station is destroyed or dismantled.
    /// (The queued pieces are returned by the game itself.)
    /// </summary>
    [HarmonyPatch]
    public static class SmelterRefundPatch
    {
        public static bool Prepare()
        {
            bool found = AccessTools.Method(typeof(Smelter), "OnDestroyed") != null;
            if (!found)
            {
                Jotunn.Logger.LogWarning("Smelter.OnDestroyed was not found: consumed pieces of an unfinished set are not returned.");
            }
            return found;
        }

        public static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(Smelter), "OnDestroyed");
        }

        public static void Prefix(Smelter __instance)
        {
            ZDO zdo = SmelterRules.GetZdo(__instance);
            if (zdo == null || !__instance.GetComponent<ZNetView>().IsOwner() || ZNetScene.instance == null)
            {
                return;
            }

            Vector3 position = __instance.m_outputPoint != null
                ? __instance.m_outputPoint.position
                : __instance.transform.position + Vector3.up;

            foreach (string ore in new[] { ReworkPlugin.GoldOreLowGradePrefabName, ReworkPlugin.GoldOrePrefabName })
            {
                string key = SmelterRules.PendingKey + ore;
                int pending = zdo.GetInt(key, 0);
                GameObject prefab = pending > 0 ? ZNetScene.instance.GetPrefab(ore) : null;
                if (prefab == null)
                {
                    continue;
                }

                zdo.Set(key, 0);
                for (int i = 0; i < pending; i++)
                {
                    UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity);
                }
            }
        }
    }

    /// <summary>
    /// Armory (Therzie): its large smelter "Armory_TW" also smelts low-grade gold ore into gold ore. Gold ore into ingots is
    /// deliberately not added, that stays a job of the blast furnace. Its prefab exists only once the world scene is loaded.
    /// </summary>
    [HarmonyPatch(typeof(ZNetScene), "Awake")]
    public static class ArmorySmelterPatch
    {
        private const string ArmorySmelterName = "Armory_TW";

        [HarmonyPriority(Priority.Last)]
        public static void Postfix(ZNetScene __instance)
        {
            GameObject station = __instance.GetPrefab(ArmorySmelterName);
            Smelter smelter = station != null ? station.GetComponent<Smelter>() : null;
            if (smelter == null)
            {
                return;   // Armory is not installed
            }

            // taken from the mod itself: Jotunn may not have added them to ZNetScene yet
            ReworkPlugin plugin = ReworkPlugin.Instance;
            GameObject from = plugin != null ? plugin.GoldOreLowGradeItem : null;
            GameObject to = plugin != null ? plugin.GoldOreItem : null;
            ItemDrop fromItem = from != null ? from.GetComponent<ItemDrop>() : null;
            ItemDrop toItem = to != null ? to.GetComponent<ItemDrop>() : null;
            if (fromItem == null || toItem == null)
            {
                Jotunn.Logger.LogWarning("Gold ores were not found, '" + ArmorySmelterName + "' got no gold conversion.");
                return;
            }

            // the prefab survives leaving and re-entering a world, do not add the conversion twice
            if (smelter.m_conversion.Exists(c => c.m_from != null && c.m_from.name == from.name))
            {
                return;
            }

            smelter.m_conversion.Add(new Smelter.ItemConversion { m_from = fromItem, m_to = toItem });
            Jotunn.Logger.LogInfo("Armory detected: '" + ArmorySmelterName + "' smelts low-grade gold ore.");
        }
    }
}
