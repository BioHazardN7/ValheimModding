using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Jotunn.Managers;
using UnityEngine;

namespace BeehiveUtilities
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid, "2.30.3")]
    // The original mods change the same beehive values and would fight with this one.
    [BepInIncompatibility("smallo.mods.beehiveutilities")]
    [BepInIncompatibility("mennowar.mods.beehiveutilities_revived")]
    [HarmonyPatch]
    class BeehiveUtilitiesPlugin : BaseUnityPlugin
    {
        /// <summary>
        /// The settings of one object (beehive or bird nest). Both objects have exactly the same options.
        /// </summary>
        private sealed class ObjectSettings
        {
            public ConfigEntry<bool> DisableProximityCheck;
            public ConfigEntry<int> MaxItems;
            public ConfigEntry<bool> RemoveBiomeCheck;
            public ConfigEntry<bool> SpawnInFront;
            public ConfigEntry<bool> MergeToStack;
            public ConfigEntry<int> TimePerCreation;
        }

        private static ConfigEntry<bool> enableMod;
        private static ConfigEntry<bool> writeDebugOutput;

        private static ObjectSettings hiveSettings;
        private static ObjectSettings nestSettings;

        private static ManualLogSource log;

        public const string PluginGuid = "BioHazardN7.BeehiveAndBirdsNest";
        public const string PluginName = "Beehive & Birds Nest";
        public const string PluginVersion = "1.1.0";

        // Prefab names of the vanilla beehive and of the birds' nest (works like a beehive and produces feathers).
        private const string BeehivePrefabName = "piece_beehive";
        private const string BirdNestPrefabName = "piece_birdnest";

        // Valheim's placement code (Piece.GetSnapPoints) only picks up children with this tag.
        private const string SnapPointTag = "snappoint";

        // ---- The four points. Names of the snap points are vanilla localization tokens, so the game
        // ---- translates them itself. All positions are local (relative to the object).

        // Snap point of the beehive.
        private const string HiveSnapPointName = "$hud_snappoint_bottom";
        private static readonly Vector3 HiveSnapPointPosition = new Vector3(0f, 0f, 0f);

        // Snap point of the bird nest.
        private const string NestSnapPointName = "$hud_snappoint_top";
        private static readonly Vector3 NestSnapPointPosition = new Vector3(-0.015f, 0.42f, -0.30f);

        // Spawn point of the honey (used by "Spawn Honey In Front").
        private static readonly Vector3 HoneySpawnPosition = new Vector3(0.7f, 0.5f, -0.15f);

        // Spawn point of the feathers (used by "Spawn Feathers In Front").
        private static readonly Vector3 FeatherSpawnPosition = new Vector3(0f, -0.155f, 0.5f);

        public static void Debug(string value)
        {

            if (writeDebugOutput.Value)
            {
                if (log == null)
                {
                    log = BepInEx.Logging.Logger.CreateLogSource("Beehive & Birds Nest");
                }

                if (log != null)
                {
                    log.LogMessage(value);
                }
            }
        }

        private static void WriteInfo()
        {
            foreach (KeyValuePair<string, ObjectSettings> pair in new Dictionary<string, ObjectSettings> { { "Beehive", hiveSettings }, { "Bird Nest", nestSettings } })
            {
                ObjectSettings s = pair.Value;
                Debug($"{pair.Key}: Disable Proximity Check: {s.DisableProximityCheck.Value}");
                Debug($"{pair.Key}: Max Items: {s.MaxItems.Value}");
                Debug($"{pair.Key}: Remove Biome Check: {s.RemoveBiomeCheck.Value}");
                Debug($"{pair.Key}: Spawn In Front: {s.SpawnInFront.Value}");
                Debug($"{pair.Key}: Merge To Stack: {s.MergeToStack.Value}");
                Debug($"{pair.Key}: Time Per Creation: {s.TimePerCreation.Value}");
            }
        }

        private static ConfigDescription AdminOnly(string description)
        {
            return new ConfigDescription(description, null, new ConfigurationManagerAttributes { IsAdminOnly = true });
        }

        /// <summary>
        /// Binds the options of one object. Beehive and bird nest use the same options and the same logic,
        /// only the names differ (honey / feathers).
        /// </summary>
        private ObjectSettings BindObjectSettings(string section, string maxName, string spawnName, string objectName, string itemName)
        {
            ObjectSettings s = new ObjectSettings();

            s.DisableProximityCheck = Config.Bind(section, "Disable Proximity Check", true,
                AdminOnly("Disable the \"Bees need more space\" check"));

            s.MaxItems = Config.Bind(section, maxName, 0,
                AdminOnly($"The maximum amount of {itemName} a {objectName} can generate. 0 = disable this setting (the game's own value, or the value set by another mod, is used)"));

            s.RemoveBiomeCheck = Config.Bind(section, "Remove Biome Check", false,
                AdminOnly($"Allow the {objectName} to work in any biome"));

            s.SpawnInFront = Config.Bind(section, spawnName, true,
                AdminOnly($"Spawns the {itemName} in front of the {objectName} instead of on top of it"));

            s.MergeToStack = Config.Bind(section, "Merge To Stack", true,
                AdminOnly($"Gives the {itemName} as full stacks instead of many single items. The maximum stack size of the item is respected (for example 100 {itemName} with a stack size of 50 drop as 2 stacks of 50)"));

            s.TimePerCreation = Config.Bind(section, "Time Per Creation", 0,
                AdminOnly($"The amount of seconds it takes a {objectName} to generate 1 piece of {itemName} (1200 = 20 minutes, the game's default). 0 = disable this setting (the game's own value, or the value set by another mod, is used)"));

            return s;
        }

        void Awake()
        {
            Config.SaveOnConfigSet = true;

            writeDebugOutput = Config.Bind("1 - Global", "Enable Debug", false,
                AdminOnly("Write additional Debug Output"));

            enableMod = Config.Bind("1 - Global", "Enable Mod", true,
                AdminOnly("Is this mod enabled?"));

            if (!enableMod.Value) return;

            hiveSettings = BindObjectSettings("2 - Beehive", "Max Honey", "Spawn Honey In Front", "beehive", "honey");
            nestSettings = BindObjectSettings("3 - Bird Nest", "Max Feathers", "Spawn Feathers In Front", "bird nest", "feathers");

            WriteInfo();

            // Apply every change at once to the already existing beehives and nests (no restart / no waiting for the next update tick).
            // ConfigFile.SettingChanged fires for every setting of this plugin.
            Config.SettingChanged += (sender, args) => ApplyToAllBeehives();

            Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), null);

            SynchronizationManager.OnConfigurationSynchronized += SynchronizationManager_OnConfigurationSynchronized;

            // The snap points are added to the prefabs once, as soon as the vanilla prefabs are available.
            PrefabManager.OnVanillaPrefabsAvailable += AddSnapPoints;
            PrefabManager.OnVanillaPrefabsAvailable += CheckBirdNestPrefab;
        }

        /// <summary>
        /// Adds the snap points to the vanilla beehive and bird nest prefabs.
        /// Both the placement ghost and every placed piece are created from the prefab,
        /// so they all get the snap point. Switching between snap points stays vanilla
        /// (the game's own previous/next snap point keys).
        /// </summary>
        private static void AddSnapPoints()
        {
            // Run only once.
            PrefabManager.OnVanillaPrefabsAvailable -= AddSnapPoints;

            AddSnapPoint(BeehivePrefabName, HiveSnapPointName, HiveSnapPointPosition);
            AddSnapPoint(BirdNestPrefabName, NestSnapPointName, NestSnapPointPosition);
        }

        private static void AddSnapPoint(string prefabName, string snapPointName, Vector3 position)
        {
            try
            {
                GameObject prefab = PrefabManager.Instance.GetPrefab(prefabName);
                if (prefab == null)
                {
                    Jotunn.Logger.LogWarning($"Beehive & Birds Nest: prefab '{prefabName}' not found, snap point was not added");
                    return;
                }

                // Do not add the snap point twice (e.g. when the event fires again after a relog).
                foreach (Transform child in prefab.transform)
                {
                    if (child.name == snapPointName)
                    {
                        Debug($"Snap point already exists on '{prefabName}'");
                        return;
                    }
                }

                GameObject snapPoint = new GameObject(snapPointName);
                snapPoint.tag = SnapPointTag;
                snapPoint.transform.SetParent(prefab.transform, false);
                snapPoint.transform.localPosition = position;
                snapPoint.transform.localRotation = Quaternion.identity;

                Debug($"Snap point '{snapPointName}' added to '{prefabName}' at {snapPoint.transform.localPosition}");
            }
            catch (System.Exception ex)
            {
                Jotunn.Logger.LogWarning($"Beehive & Birds Nest: failed to add snap point to '{prefabName}': {ex}");
            }
        }

        private void SynchronizationManager_OnConfigurationSynchronized(object sender, Jotunn.Utils.ConfigurationSynchronizationEventArgs e)
        {
            Debug(e.InitialSynchronization ? "Getting Initial Config" : "Config has been updated");
            ApplyToAllBeehives();
        }

        /// <summary>
        /// Logs which components the birds' nest prefab has. The nest settings are applied through the
        /// Beehive component, so a warning is written if the nest does not have one.
        /// </summary>
        private static void CheckBirdNestPrefab()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= CheckBirdNestPrefab;

            try
            {
                GameObject prefab = PrefabManager.Instance.GetPrefab(BirdNestPrefabName);
                if (prefab == null)
                {
                    Jotunn.Logger.LogWarning($"Beehive & Birds Nest: prefab '{BirdNestPrefabName}' not found, bird nest settings will not be applied");
                    return;
                }

                string components = string.Join(", ", prefab.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name).ToArray());

                if (prefab.GetComponent<Beehive>() == null)
                {
                    Jotunn.Logger.LogWarning($"Beehive & Birds Nest: '{BirdNestPrefabName}' has no Beehive component, bird nest settings will not be applied. Components: {components}");
                }
                else
                {
                    Debug($"'{BirdNestPrefabName}' uses the Beehive component. Components: {components}");
                }
            }
            catch (System.Exception ex)
            {
                Jotunn.Logger.LogWarning($"Beehive & Birds Nest: failed to inspect '{BirdNestPrefabName}': {ex}");
            }
        }

        /// <summary>
        /// Remembers the value a field had before this mod touched it and the value this mod wrote,
        /// so the original can be restored when a setting is switched off (0 / false) without a restart.
        /// </summary>
        private sealed class Tracked<T>
        {
            public bool Captured;
            public bool Active;
            public T Original;
            public T Applied;
        }

        private sealed class BeeState
        {
            public readonly Tracked<float> SecPerUnit = new Tracked<float>();
            public readonly Tracked<int> MaxHoney = new Tracked<int>();
            public readonly Tracked<float> MaxCover = new Tracked<float>();
            public readonly Tracked<Heightmap.Biome> Biome = new Tracked<Heightmap.Biome>();
            public readonly Tracked<Vector3> SpawnPosition = new Tracked<Vector3>();
        }

        // One state per beehive / nest instance; entries disappear together with the instance.
        private static readonly ConditionalWeakTable<Beehive, BeeState> beeStates = new ConditionalWeakTable<Beehive, BeeState>();

        /// <summary>
        /// enable = true: write the wanted value into the field.
        /// enable = false: if this mod changed the field before, put the original value back, but only
        /// when nobody else (for example another mod) has changed it since. Otherwise leave it alone.
        /// </summary>
        private static void Apply<T>(Tracked<T> state, bool enable, T wanted, ref T field)
        {
            if (!state.Captured)
            {
                state.Original = field;
                state.Captured = true;
            }

            if (enable)
            {
                field = wanted;
                state.Applied = wanted;
                state.Active = true;
            }
            else if (state.Active)
            {
                if (EqualityComparer<T>.Default.Equals(field, state.Applied))
                {
                    field = state.Original;
                }

                state.Active = false;
            }
        }

        private static void ApplySpawnPosition(Beehive hive, BeeState state, bool enable, Vector3 spawnPosition)
        {
            if (hive.m_spawnPoint == null)
                return;

            Vector3 position = hive.m_spawnPoint.localPosition;
            Apply(state.SpawnPosition, enable, spawnPosition, ref position);

            if (hive.m_spawnPoint.localPosition != position)
            {
                hive.m_spawnPoint.localPosition = position;
            }
        }

        internal static bool IsBirdNest(Beehive hive)
        {
            // Placed pieces are named "<prefab>(Clone)".
            return hive.gameObject.name.Replace("(Clone)", "").Trim() == BirdNestPrefabName;
        }

        /// <summary>
        /// True when the produced items of this hive / nest should be merged into full stacks.
        /// </summary>
        internal static bool ShouldMergeToStack(Beehive hive)
        {
            if (enableMod == null || !enableMod.Value || hiveSettings == null || nestSettings == null)
                return false;

            return (IsBirdNest(hive) ? nestSettings : hiveSettings).MergeToStack.Value;
        }

        private static void ApplyToAllBeehives()
        {
            if (enableMod == null || nestSettings == null)
                return;

            try
            {
                foreach (Beehive hive in UnityEngine.Object.FindObjectsByType<Beehive>(FindObjectsSortMode.None))
                {
                    SetBeeStats(hive);
                }
            }
            catch (System.Exception ex)
            {
                Jotunn.Logger.LogWarning($"Beehive & Birds Nest: failed to apply settings to existing beehives: {ex}");
            }
        }

        private static void SetBeeStats(Beehive __instance)
        {
            if (enableMod == null || nestSettings == null || __instance == null)
                return;

            // If the mod is switched off while the game runs, the changed values are restored.
            bool on = enableMod.Value;
            BeeState state = beeStates.GetOrCreateValue(__instance);

            // The bird nest has exactly the same logic as the beehive, only the settings and the spawn point differ.
            bool isNest = IsBirdNest(__instance);
            ObjectSettings settings = isNest ? nestSettings : hiveSettings;
            Vector3 spawnPosition = isNest ? FeatherSpawnPosition : HoneySpawnPosition;

            Debug(isNest ? "-------- Setting Bird Nest Status ----------" : "-------- Setting BeeHive Status ----------");

            // 0 (or less) = setting disabled, so other mods that also change beehives can keep their values.
            Apply(state.SecPerUnit, on && settings.TimePerCreation.Value > 0, (float)settings.TimePerCreation.Value, ref __instance.m_secPerUnit);
            Apply(state.MaxHoney, on && settings.MaxItems.Value > 0, settings.MaxItems.Value, ref __instance.m_maxHoney);

            Debug($"Seconds per Unit: {__instance.m_secPerUnit}");
            Debug($"Max Items: {__instance.m_maxHoney}");

            ApplySpawnPosition(__instance, state, on && settings.SpawnInFront.Value, spawnPosition);
            Debug(settings.SpawnInFront.Value ? "Items should spawn in front" : "Items spawn at default position");

            Apply(state.MaxCover, on && settings.DisableProximityCheck.Value, 1000f, ref __instance.m_maxCover);
            Debug($"Max Distance: {__instance.m_maxCover}");

            Apply(state.Biome, on && settings.RemoveBiomeCheck.Value,
                Heightmap.Biome.Meadows |
                    Heightmap.Biome.Swamp |
                    Heightmap.Biome.Mountain |
                    Heightmap.Biome.BlackForest |
                    Heightmap.Biome.Plains |
                    Heightmap.Biome.AshLands |
                    Heightmap.Biome.DeepNorth |
                    Heightmap.Biome.Mistlands,
                ref __instance.m_biome);
            Debug($"Biome: {__instance.m_biome}");
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Beehive), "UpdateBees")]
        public static void BeehiveUpdateBees_Patch(Beehive __instance)
        {
            SetBeeStats(__instance);
        }
        
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Beehive), "Awake")]
        public static void BeehiveAwake_Patch(Beehive __instance)
        {
            SetBeeStats(__instance);
        }
    }

    /// <summary>
    /// "Merge To Stack": while a beehive / nest is emptied, every item the game spawns is collected.
    /// When the game has finished, the collected items are merged into full stacks (respecting the
    /// maximum stack size of the item) and the surplus single items are removed.
    /// The game's own logic is not replaced, it only runs as usual.
    /// </summary>
    [HarmonyPatch]
    internal static class BeehiveExtractPatches
    {
        private static Beehive extractingHive;
        private static readonly List<ItemDrop> spawnedDrops = new List<ItemDrop>();

        [HarmonyPrepare]
        private static bool Prepare()
        {
            if (AccessTools.Method(typeof(Beehive), "RPC_Extract") != null)
                return true;

            Jotunn.Logger.LogWarning("Beehive & Birds Nest: Beehive.RPC_Extract not found, 'Merge To Stack' is not available");
            return false;
        }

        [HarmonyTargetMethod]
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(Beehive), "RPC_Extract");
        }

        [HarmonyPrefix]
        private static void Prefix(Beehive __instance)
        {
            extractingHive = __instance;
            spawnedDrops.Clear();
        }

        [HarmonyPostfix]
        private static void Postfix(Beehive __instance)
        {
            if (BeehiveUtilitiesPlugin.ShouldMergeToStack(__instance))
            {
                MergeSpawnedDrops();
            }
        }

        // Runs also when the game's method threw an exception, so the collecting never stays switched on.
        [HarmonyFinalizer]
        private static void Finalizer()
        {
            extractingHive = null;
            spawnedDrops.Clear();
        }

        internal static void OnItemDropAwake(ItemDrop drop)
        {
            if (extractingHive != null && drop != null)
            {
                spawnedDrops.Add(drop);
            }
        }

        private static void MergeSpawnedDrops()
        {
            foreach (IGrouping<string, ItemDrop> group in spawnedDrops
                .Where(d => d != null && d.m_itemData != null && d.m_itemData.m_shared != null)
                .GroupBy(d => d.m_itemData.m_shared.m_name))
            {
                List<ItemDrop> drops = group.ToList();
                int total = drops.Sum(d => d.m_itemData.m_stack);
                int maxStack = System.Math.Max(1, drops[0].m_itemData.m_shared.m_maxStackSize);
                int index = 0;

                // Fill the first drops with full stacks...
                while (total > 0 && index < drops.Count)
                {
                    int stack = System.Math.Min(maxStack, total);
                    // The game itself uses SetStack: it sets the stack and writes it to the network object.
                    drops[index].SetStack(stack);
                    total -= stack;
                    index++;
                }

                // ...and remove the drops that are not needed any more.
                int removed = drops.Count - index;
                for (; index < drops.Count; index++)
                {
                    if (ZNetScene.instance != null)
                    {
                        ZNetScene.instance.Destroy(drops[index].gameObject);
                    }
                    else
                    {
                        UnityEngine.Object.Destroy(drops[index].gameObject);
                    }
                }

                BeehiveUtilitiesPlugin.Debug($"Merge To Stack: {drops.Count} drops of '{group.Key}' merged, {removed} removed");
            }
        }
    }

    // Collects the items spawned while a beehive / nest is emptied (see BeehiveExtractPatches).
    [HarmonyPatch(typeof(ItemDrop), "Awake")]
    internal static class ItemDropAwakePatch
    {
        [HarmonyPostfix]
        private static void Postfix(ItemDrop __instance)
        {
            BeehiveExtractPatches.OnItemDropAwake(__instance);
        }
    }
}
