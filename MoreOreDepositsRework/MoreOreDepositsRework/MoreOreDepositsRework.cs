using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using Configuration;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace MoreOreDepositsRework
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    [BepInIncompatibility(OriginalModGuid)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Patch)]
    [BepInDependency(MiningSkillGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(ArmoryGuid, BepInDependency.DependencyFlags.SoftDependency)]
    internal partial class ReworkPlugin : BaseUnityPlugin, Configuration.IPlugin
    {
        #region Plugin Info
        public const string PluginGUID = "BioHazardN7.MoreOreDepositsRework";
        public const string PluginName = "MoreOreDepositsRework";
        public const string PluginVersion = "2.0.1";
        public const string MiningSkillGuid = "org.bepinex.plugins.mining";
        public const string ArmoryGuid = "Therzie.Armory";
        // The original "More Ore Deposits" by warp. BepInEx does not load this mod when that one is installed and writes an error to the log.
        public const string OriginalModGuid = "com.bepinex.MoreOreDeposits";

        // Deposits (named like the vanilla MineRock_* prefabs)
        public const string GoldDepositName = "MineRock_Gold";
        public const string IronDepositName = "MineRock_Iron_Small";   // vanilla already has MineRock_Iron
        public const string SilverDepositName = "MineRock_Silver_Small";
        public const string BlackmetalDepositName = "MineRock_Blackmetal";
        public const string CoalDepositName = "MineRock_Coal";

        // Items (the names differ from Valheim's own GoldOre / Gold items)
        public const string GoldOrePrefabName = "PureGoldOre";
        public const string GoldOreLowGradePrefabName = "GoldOreLowGrade";
        public const string GoldIngotPrefabName = "PureGold";
        public const string GoldStackPieceName = "bar_puregold_stack";
        public const string SilverStackPrefabName = "bar_silver_stack";   // model of the gold stack
        public const string CoinRecipeName = "Recipe_MoreOreDepositsRework_GoldCoins";

        private const string BundleResourceName = "more_ore_deposits_bundle";
        #endregion

        internal static ReworkPlugin Instance { get; private set; }

        #region Unity Lifecycle
        private void Awake()
        {
            Instance = this;
            Jotunn.Logger.LogInfo(PluginName + " " + PluginVersion + " is loading");

            BindConfig();

            // patches first: the texts are applied whenever the game sets up a language
            var harmony = new Harmony(PluginGUID);
            harmony.PatchAll();

            // the texts built into the DLL; MoreOreDepositsRework.<Language>.json next to the DLL overrides them
            TranslationLoader.Load(Path.GetDirectoryName(Info.Location));

            PrefabManager.OnVanillaPrefabsAvailable += OnPrefabsAvailable;

            SynchronizationManager.OnConfigurationSynchronized += OnConfigurationSynchronized;
            Config.ConfigReloaded += OnConfigReloaded;

            var _ = new ConfigWatcher(this);
        }

        private float nextTranslationCheck;

        private void Update()
        {
            // translation safety net, see TranslationLoader.Verify
            if (Time.unscaledTime >= nextTranslationCheck)
            {
                nextTranslationCheck = Time.unscaledTime + 3f;
                TranslationLoader.Verify();
            }
        }

        private void OnPrefabsAvailable()
        {
            FindVanillaWishboneRange();
            LoadAssets();
            CreateGoldItems();
            AddVegetation();
            LogMiningCompatibility();

            featuresReady = true;
            UpdateFeatures();

            PrefabManager.OnVanillaPrefabsAvailable -= OnPrefabsAvailable;
        }

        private void LogMiningCompatibility()
        {
            if (Chainloader.PluginInfos.ContainsKey(MiningSkillGuid))
            {
                Jotunn.Logger.LogInfo("Mining skill mod detected. The ore deposits are regular Destructible objects (pickaxe damage only), which the Mining mod hooks into.");
            }
        }
        #endregion

        #region Configuration
        ConfigFile Configuration.IPlugin.Config => this.Config;

        private bool featuresReady;

        private OreDropConfig lowGradeGoldDropConfig;
        private OreDropConfig ironDropConfig;
        private OreDropConfig silverDropConfig;
        private OreDropConfig blackmetalDropConfig;
        private OreDropConfig coalDropConfig;
        private GoldChainConfig chain;
        private readonly Dictionary<string, DepositSettingsConfig> depositSettings = new Dictionary<string, DepositSettingsConfig>();

        private void BindConfig()
        {
            lowGradeGoldDropConfig = OreDropConfig.Bind(Config, "Low-grade gold ore", GoldOreLowGradePrefabName, 1, 2);
            ironDropConfig = OreDropConfig.Bind(Config, "IronOre", "IronOre", 2, 3);
            silverDropConfig = OreDropConfig.Bind(Config, "SilverOre", "SilverOre", 2, 3);
            blackmetalDropConfig = OreDropConfig.Bind(Config, "BlackMetalScrap", "BlackMetalScrap", 2, 3);
            coalDropConfig = OreDropConfig.Bind(Config, "Coal", "Coal", 2, 4);
            chain = GoldChainConfig.Bind(Config);

            // deposit, default pickaxe tier, reacts to Wishbone, burial depth min / max
            depositSettings[GoldDepositName] = DepositSettingsConfig.Bind(Config, "Gold deposit", 1, true, 0.75f, 1.5f);
            depositSettings[IronDepositName] = DepositSettingsConfig.Bind(Config, "Iron deposit", 2, false, 0.25f, 0.75f);
            depositSettings[SilverDepositName] = DepositSettingsConfig.Bind(Config, "Silver deposit", 2, true, 0.75f, 2f);
            depositSettings[BlackmetalDepositName] = DepositSettingsConfig.Bind(Config, "Black metal deposit", 3, false, 0.5f, 1f);
            depositSettings[CoalDepositName] = DepositSettingsConfig.Bind(Config, "Coal deposit", 0, false, 0.25f, 0.5f);

            lowGradeGoldDropConfig.AddSettingsChangedHandler(OnSettingChanged);
            ironDropConfig.AddSettingsChangedHandler(OnSettingChanged);
            silverDropConfig.AddSettingsChangedHandler(OnSettingChanged);
            blackmetalDropConfig.AddSettingsChangedHandler(OnSettingChanged);
            coalDropConfig.AddSettingsChangedHandler(OnSettingChanged);
            chain.AddSettingsChangedHandler(OnSettingChanged);
            foreach (DepositSettingsConfig settings in depositSettings.Values)
            {
                settings.AddSettingsChangedHandler(OnSettingChanged);
            }
        }

        internal int LowGradePerGoldOre
        {
            get { return chain != null ? Math.Max(1, chain.LowGradePerGoldOre.Value) : 2; }
        }

        internal int GoldOrePerIngot
        {
            get { return chain != null ? Math.Max(1, chain.GoldOrePerIngot.Value) : 1; }
        }

        internal float SmelterSeconds
        {
            get { return chain != null ? chain.SmelterSecondsPerOre.Value : 30f; }
        }

        internal float BlastFurnaceSeconds
        {
            get { return chain != null ? chain.BlastFurnaceSecondsPerOre.Value : 30f; }
        }

        internal float ForgeCraftSeconds
        {
            get { return chain != null ? chain.ForgeCraftSeconds.Value : 2f; }
        }

        /// <summary>Applies the current config values to the prefabs. Safe to call any number of times.</summary>
        private void UpdateFeatures()
        {
            if (!featuresReady)
            {
                return;
            }

            ConfigureDropOnDestroyed(goldDepositPrefab, lowGradeGoldDropConfig);
            ConfigureDropOnDestroyed(ironDepositPrefab, ironDropConfig);
            ConfigureDropOnDestroyed(silverDepositPrefab, silverDropConfig);
            ConfigureDropOnDestroyed(blackmetalDepositPrefab, blackmetalDropConfig);
            ConfigureDropOnDestroyed(coalDepositPrefab, coalDropConfig);

            ApplyItemValues();
            ApplyCoinRecipe();
            ApplyDepositSettings();
        }

        private void OnSettingChanged(object sender, EventArgs e)
        {
            UpdateFeatures();
        }

        private void OnConfigReloaded(object sender, EventArgs e)
        {
            UpdateFeatures();
        }

        private void OnConfigurationSynchronized(object sender, ConfigurationSynchronizationEventArgs e)
        {
            UpdateFeatures();
        }
        #endregion

        #region Asset Bundle and Prefabs
        private AssetBundle oreAssetBundle;
        private GameObject goldDepositPrefab;
        private GameObject ironDepositPrefab;
        private GameObject silverDepositPrefab;
        private GameObject blackmetalDepositPrefab;
        private GameObject coalDepositPrefab;
        private GameObject goldOrePrefab;
        private GameObject goldOreLowGradePrefab;
        private Material goldPureMaterial;
        private Sprite goldOreIcon;
        private Sprite goldOreLowGradeIcon;
        private Sprite goldIngotIcon;

        internal GameObject GoldOreItem
        {
            get { return goldOrePrefab; }
        }

        internal GameObject GoldOreLowGradeItem
        {
            get { return goldOreLowGradePrefab; }
        }

        private void LoadAssets()
        {
            oreAssetBundle = AssetUtils.LoadAssetBundleFromResources(BundleResourceName);
            if (oreAssetBundle == null)
            {
                Jotunn.Logger.LogError("Failed to load the asset bundle '" + BundleResourceName + "'.");
                return;
            }

            goldDepositPrefab = LoadPrefab(GoldDepositName);
            ironDepositPrefab = LoadPrefab(IronDepositName);
            silverDepositPrefab = LoadPrefab(SilverDepositName);
            blackmetalDepositPrefab = LoadPrefab(BlackmetalDepositName);
            coalDepositPrefab = LoadPrefab(CoalDepositName);

            goldOrePrefab = LoadPrefab("GoldOre");
            goldOreLowGradePrefab = LoadPrefab("GoldOre_LowGrade");
            // The material is taken from the GoldOre prefab (it uses gold_material). Assets that are only referenced by
            // other assets cannot be loaded from a bundle by name, so this works without changing the bundle.
            goldPureMaterial = oreAssetBundle.LoadAsset<Material>("gold_material");
            if (goldPureMaterial == null && goldOrePrefab != null)
            {
                foreach (Renderer renderer in goldOrePrefab.GetComponentsInChildren<Renderer>(true))
                {
                    string typeName = renderer.GetType().Name;
                    if ((typeName == "MeshRenderer" || typeName == "SkinnedMeshRenderer") && renderer.sharedMaterial != null)
                    {
                        goldPureMaterial = renderer.sharedMaterial;
                        break;
                    }
                }
            }
            if (goldPureMaterial == null)
            {
                Jotunn.Logger.LogWarning("The gold material was not found. The ingot and the stack use a tinted copy of the silver material.");
            }

            goldOreIcon = LoadIcon("GoldOre");
            goldOreLowGradeIcon = LoadIcon("GoldOre_LowGrade");
            goldIngotIcon = LoadIcon("GoldIngot");

            // Game components are not stored in the bundle - they are added here.
            AddDepositComponents(goldDepositPrefab);
            AddDepositComponents(ironDepositPrefab);
            AddDepositComponents(silverDepositPrefab);
            AddDepositComponents(blackmetalDepositPrefab);
            AddDepositComponents(coalDepositPrefab);
        }

        private Sprite LoadIcon(string name)
        {
            Sprite icon = oreAssetBundle.LoadAsset<Sprite>(name);
            if (icon == null)
            {
                Jotunn.Logger.LogWarning("Icon '" + name + "' (Sprite) not found in the bundle. A fallback icon is used.");
            }
            return icon;
        }

        private GameObject LoadPrefab(string name)
        {
            GameObject prefab = oreAssetBundle.LoadAsset<GameObject>(name);
            if (prefab == null)
            {
                Jotunn.Logger.LogError("Prefab '" + name + "' was not found in the asset bundle. Rebuild the bundle in Unity.");
            }
            return prefab;
        }
        #endregion

        #region Vegetation
        private readonly VegetationConfig goldDepositConfig = new VegetationConfig
        {
            Biome = Heightmap.Biome.BlackForest,
            MinAltitude = 0f,
            BlockCheck = true,
            Min = 0,
            Max = 2,
            GroundOffset = -0.3f,
            ScaleMin = 295,
            ScaleMax = 296,
        };

        private readonly VegetationConfig ironDepositConfig = new VegetationConfig
        {
            Biome = Heightmap.Biome.Swamp,
            MinAltitude = 0f,
            BlockCheck = true,
            Min = 0,
            Max = 2,
            GroundOffset = -0.3f,
            ScaleMin = 295,
            ScaleMax = 296,
        };

        private readonly VegetationConfig silverDepositConfig = new VegetationConfig
        {
            Biome = Heightmap.Biome.Mountain,
            MaxAltitude = 100f,
            BlockCheck = true,
            Min = 0,
            Max = 1,
            GroundOffset = -1.3f,
            ScaleMin = 295,
            ScaleMax = 296,
        };

        private readonly VegetationConfig blackmetalDepositConfig = new VegetationConfig
        {
            Biome = Heightmap.Biome.Plains,
            MinAltitude = 0f,
            BlockCheck = true,
            Min = 0,
            Max = 2,
            GroundOffset = -0.3f,
            ScaleMin = 295,
            ScaleMax = 296,
        };

        private readonly VegetationConfig coalDepositConfig = new VegetationConfig
        {
            Biome = Heightmap.Biome.Swamp,
            BlockCheck = true,
            Min = 0,
            Max = 2,
            GroundOffset = -0.3f,
            ScaleMin = 300,
            ScaleMax = 300,
            MinAltitude = 0f,
        };

        private void AddVegetation()
        {
            if (goldDepositPrefab == null || ironDepositPrefab == null || silverDepositPrefab == null
                || blackmetalDepositPrefab == null || coalDepositPrefab == null)
            {
                Jotunn.Logger.LogError("One or more deposit prefabs are not loaded. Vegetation was not added.");
                return;
            }

            ConfigureDestructible(goldDepositPrefab, 0, 30f);
            ConfigureDestructible(ironDepositPrefab, 1, 30f);
            ConfigureDestructible(silverDepositPrefab, 2, 30f);
            ConfigureDestructible(blackmetalDepositPrefab, 2, 30f);
            ConfigureDestructible(coalDepositPrefab, 0, 30f);

            ConfigureHoverText(goldDepositPrefab, "$MODR_GoldDeposit");
            ConfigureHoverText(ironDepositPrefab, "$MODR_IronDeposit");
            ConfigureHoverText(silverDepositPrefab, "$MODR_SilverDeposit");
            ConfigureHoverText(blackmetalDepositPrefab, "$MODR_BlackmetalDeposit");
            ConfigureHoverText(coalDepositPrefab, "$MODR_CoalDeposit");

            ZoneManager.Instance.AddCustomVegetation(new CustomVegetation(goldDepositPrefab, false, goldDepositConfig));
            ZoneManager.Instance.AddCustomVegetation(new CustomVegetation(ironDepositPrefab, false, ironDepositConfig));
            ZoneManager.Instance.AddCustomVegetation(new CustomVegetation(silverDepositPrefab, false, silverDepositConfig));
            ZoneManager.Instance.AddCustomVegetation(new CustomVegetation(blackmetalDepositPrefab, false, blackmetalDepositConfig));
            ZoneManager.Instance.AddCustomVegetation(new CustomVegetation(coalDepositPrefab, false, coalDepositConfig));
        }

        private GameObject DepositPrefab(string depositName)
        {
            switch (depositName)
            {
                case GoldDepositName: return goldDepositPrefab;
                case IronDepositName: return ironDepositPrefab;
                case SilverDepositName: return silverDepositPrefab;
                case BlackmetalDepositName: return blackmetalDepositPrefab;
                case CoalDepositName: return coalDepositPrefab;
                default: return null;
            }
        }

        private float vanillaWishboneRange = 20f;

        /// <summary>The range of the vanilla Wishbone: taken from the vanilla silver vein (the one the Wishbone is made for).</summary>
        private void FindVanillaWishboneRange()
        {
            Beacon found = null;
            GameObject vein = PrefabManager.Instance.GetPrefab("silvervein");
            if (vein != null)
            {
                found = vein.GetComponentInChildren<Beacon>(true);
            }

            if (found == null && ZNetScene.instance != null && ZNetScene.instance.m_prefabs != null)
            {
                foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
                {
                    if (prefab == null)
                    {
                        continue;
                    }
                    Beacon beacon = prefab.GetComponent<Beacon>();
                    if (beacon == null)
                    {
                        continue;
                    }

                    bool silver = prefab.name.ToLowerInvariant().Contains("silver");
                    if (found == null || silver)
                    {
                        found = beacon;
                    }
                    if (silver)
                    {
                        break;
                    }
                }
            }

            if (found != null && found.m_range > 0f)
            {
                vanillaWishboneRange = found.m_range;
            }
            Jotunn.Logger.LogInfo("Wishbone range of the vanilla deposits: " + vanillaWishboneRange + " m" + (found == null ? " (default, no vanilla deposit found)" : ""));
        }

        /// <summary>Pickaxe tier and Wishbone reaction of every deposit (applies to deposits created afterwards).</summary>
        private void ApplyDepositSettings()
        {
            foreach (KeyValuePair<string, DepositSettingsConfig> pair in depositSettings)
            {
                GameObject prefab = DepositPrefab(pair.Key);
                if (prefab == null)
                {
                    continue;
                }

                Destructible destructible = prefab.GetComponent<Destructible>();
                if (destructible != null)
                {
                    destructible.m_minToolTier = pair.Value.PickaxeTier.Value;
                }

                Beacon beacon = prefab.GetComponent<Beacon>();
                if (beacon != null)
                {
                    beacon.m_range = pair.Value.WishboneReacts.Value ? vanillaWishboneRange : 0f;
                }
            }
        }

        /// <summary>Random extra depth below the ground for a deposit (used by DepositBurial).</summary>
        internal void GetBurialDepth(string depositName, out float min, out float max)
        {
            min = 0f;
            max = 0f;
            DepositSettingsConfig settings;
            if (depositSettings.TryGetValue(depositName, out settings))
            {
                settings.GetBurialRange(out min, out max);
            }
        }
        #endregion

        #region Deposit components
        // Values were taken from the original prefabs of the bundle
        private void AddDepositComponents(GameObject prefab)
        {
            if (prefab == null)
            {
                return;
            }

            if (prefab.GetComponent<ZNetView>() == null)
            {
                var nview = prefab.AddComponent<ZNetView>();
                nview.m_persistent = true;
                nview.m_distant = false;
                nview.m_syncInitialScale = true;
            }
            if (prefab.GetComponent<StaticPhysics>() == null)
            {
                var staticPhysics = prefab.AddComponent<StaticPhysics>();
                staticPhysics.m_pushUp = false;
                staticPhysics.m_fall = true;
                staticPhysics.m_checkSolids = false;
                staticPhysics.m_fallCheckRadius = 0f;
            }
            if (prefab.GetComponent<LodFadeInOut>() == null)
            {
                prefab.AddComponent<LodFadeInOut>();
            }
            if (prefab.GetComponent<Beacon>() == null)
            {
                // the Wishbone finds deposits through Beacon; the range comes from the config (0 = not detected)
                prefab.AddComponent<Beacon>().m_range = 0f;
            }
            if (prefab.GetComponent<DepositBurial>() == null)
            {
                prefab.AddComponent<DepositBurial>();
            }
        }

        private void ConfigureDestructible(GameObject prefab, int minToolTier, float health)
        {
            var destructible = prefab.GetComponent<Destructible>() ?? prefab.AddComponent<Destructible>();
            destructible.m_minToolTier = minToolTier;
            destructible.m_health = health;

            GameObject destroyedEffectPrefab = PrefabManager.Cache.GetPrefab<GameObject>("vfx_RockDestroyed");
            GameObject destroyedSoundPrefab = PrefabManager.Cache.GetPrefab<GameObject>("sfx_rock_destroyed");
            GameObject hitEffectPrefab = PrefabManager.Cache.GetPrefab<GameObject>("vfx_RockHit");
            GameObject hitSoundPrefab = PrefabManager.Cache.GetPrefab<GameObject>("sfx_rock_hit");

            destructible.m_destroyedEffect.m_effectPrefabs = new EffectList.EffectData[]
            {
                new EffectList.EffectData { m_prefab = destroyedEffectPrefab },
                new EffectList.EffectData { m_prefab = destroyedSoundPrefab }
            };

            destructible.m_hitEffect.m_effectPrefabs = new EffectList.EffectData[]
            {
                new EffectList.EffectData { m_prefab = hitEffectPrefab },
                new EffectList.EffectData { m_prefab = hitSoundPrefab }
            };

            // Only pickaxes hurt a deposit. The Mining skill mod recognises a deposit by exactly this combination
            // (pickaxe damage allowed, chop damage immune) and then adds its skill, damage and yield bonuses.
            destructible.m_damages.m_blunt = HitData.DamageModifier.Immune;
            destructible.m_damages.m_slash = HitData.DamageModifier.Immune;
            destructible.m_damages.m_pierce = HitData.DamageModifier.Immune;
            destructible.m_damages.m_chop = HitData.DamageModifier.Immune;
            destructible.m_damages.m_pickaxe = HitData.DamageModifier.Normal;
            destructible.m_damages.m_fire = HitData.DamageModifier.Immune;
            destructible.m_damages.m_frost = HitData.DamageModifier.Immune;
            destructible.m_damages.m_lightning = HitData.DamageModifier.Immune;
            destructible.m_damages.m_poison = HitData.DamageModifier.Immune;
            destructible.m_damages.m_spirit = HitData.DamageModifier.Immune;
        }

        private GameObject ResolveDropPrefab(string prefabName)
        {
            if (prefabName == GoldOreLowGradePrefabName)
            {
                return goldOreLowGradePrefab;
            }
            GameObject prefab = PrefabManager.Instance.GetPrefab(prefabName);
            if (prefab == null && prefabName == "IronOre")
            {
                prefab = PrefabManager.Instance.GetPrefab("IronScrap");
                if (prefab != null)
                {
                    Jotunn.Logger.LogWarning("Prefab 'IronOre' was not found in this game version, the iron deposit drops IronScrap.");
                }
            }
            return prefab;
        }

        private void ConfigureDropOnDestroyed(GameObject prefab, OreDropConfig oreConfig)
        {
            if (prefab == null || oreConfig == null)
            {
                return;
            }

            GameObject dropPrefab = ResolveDropPrefab(oreConfig.OreName);
            if (dropPrefab == null)
            {
                Jotunn.Logger.LogError("Drop item '" + oreConfig.OreName + "' was not found. The deposit '" + prefab.name + "' will drop nothing.");
                return;
            }

            int min;
            int max;
            oreConfig.GetRange(out min, out max);

            var dropOnDestroyed = prefab.GetComponent<DropOnDestroyed>() ?? prefab.AddComponent<DropOnDestroyed>();
            dropOnDestroyed.m_dropWhenDestroyed.m_drops = new List<DropTable.DropData>
            {
                new DropTable.DropData
                {
                    m_item = dropPrefab,
                    m_stackMin = min,
                    m_stackMax = max,
                    m_weight = 1f
                }
            };
        }

        private void ConfigureHoverText(GameObject prefab, string hoverText)
        {
            if (prefab == null)
            {
                Jotunn.Logger.LogError("Prefab is null. Cannot add HoverText.");
                return;
            }

            HoverText hoverTextComponent = prefab.GetComponent<HoverText>() ?? prefab.AddComponent<HoverText>();
            hoverTextComponent.m_text = hoverText;
        }
        #endregion
    }

    #region Harmony Patches
    /// <summary>
    /// Smelter and blast furnace: several pieces in -> one piece out. A vanilla conversion always turns 1 input into
    /// N outputs, so the "several in, one out" ratio is done here for two items: low-grade gold ore (needs N per gold ore)
    /// and gold ore (needs N per gold ingot). Pieces that do not make a full set yet are remembered inside the station (ZDO)
    /// until the next piece arrives.
    /// A set is only started when all its pieces are there (see SmelterQueuePatch).
    /// </summary>
    [HarmonyPatch(typeof(Smelter), "Spawn")]
    public static class SmelterRatioPatch
    {
        public static bool Prefix(Smelter __instance, string ore, ref int stack)
        {
            ReworkPlugin plugin = ReworkPlugin.Instance;
            if (!__instance || plugin == null)
            {
                return true;
            }

            int ratio = SmelterRules.Ratio(ore);
            if (ratio <= 1)
            {
                return true;
            }

            ZNetView nview = __instance.GetComponent<ZNetView>();
            ZDO zdo = nview != null ? nview.GetZDO() : null;
            if (zdo == null)
            {
                return true;
            }

            string key = SmelterRules.PendingKey + ore;
            int pending = zdo.GetInt(key, 0) + stack;
            int produced = pending / ratio;
            zdo.Set(key, pending % ratio);

            if (produced <= 0)
            {
                return false; // not enough pieces yet, nothing comes out
            }

            stack = produced;
            return true;
        }
    }
    #endregion
}
