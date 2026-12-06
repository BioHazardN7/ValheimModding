using BepInEx.Configuration;
using Jotunn.Configs;
using System;

namespace MoreOreDepositsRework
{
    /// <summary>Helper that binds server-synchronised (admin only) config entries.</summary>
    internal static class ConfigBinder
    {
        public static ConfigEntry<T> Bind<T>(ConfigFile config, string section, string key, T defaultValue, string description, AcceptableValueBase range = null)
        {
            var attributes = new ConfigurationManagerAttributes { IsAdminOnly = true };
            return config.Bind(section, key, defaultValue, new ConfigDescription(description, range, attributes));
        }
    }

    /// <summary>Drop range of one ore deposit. Values are whole numbers (items), min/max may be given in any order.</summary>
    public class OreDropConfig
    {
        public string OreName { get; private set; }
        public ConfigEntry<int> DropMin { get; private set; }
        public ConfigEntry<int> DropMax { get; private set; }

        public static OreDropConfig Bind(ConfigFile config, string displayName, string orePrefabName, int defaultMin, int defaultMax)
        {
            const string section = "1 - Ore drops";
            var result = new OreDropConfig { OreName = orePrefabName };
            var range = new AcceptableValueRange<int>(0, 100);

            result.DropMin = ConfigBinder.Bind(config, section, displayName + " Drop Min", defaultMin,
                "Minimum amount of " + displayName + " dropped by one deposit (whole number, 0-100).", range);
            result.DropMax = ConfigBinder.Bind(config, section, displayName + " Drop Max", defaultMax,
                "Maximum amount of " + displayName + " dropped by one deposit (whole number, 0-100).", range);
            return result;
        }

        /// <summary>Always returns a valid range: not negative and min &lt;= max (swapped if the values were entered the wrong way round).</summary>
        public void GetRange(out int min, out int max)
        {
            int a = Math.Max(0, DropMin.Value);
            int b = Math.Max(0, DropMax.Value);
            min = Math.Min(a, b);
            max = Math.Max(a, b);
        }

        public void AddSettingsChangedHandler(EventHandler handler)
        {
            DropMin.SettingChanged += handler;
            DropMax.SettingChanged += handler;
        }
    }

    /// <summary>Per-deposit settings: burial depth, Wishbone reaction and required pickaxe tier.</summary>
    public class DepositSettingsConfig
    {
        public ConfigEntry<float> BurialMin { get; private set; }
        public ConfigEntry<float> BurialMax { get; private set; }
        public ConfigEntry<bool> WishboneReacts { get; private set; }
        public ConfigEntry<int> PickaxeTier { get; private set; }

        public static DepositSettingsConfig Bind(ConfigFile config, string displayName, int defaultTier, bool defaultWishbone, float defaultBurialMin, float defaultBurialMax)
        {
            var result = new DepositSettingsConfig();

            var depth = new AcceptableValueRange<float>(0f, 20f);
            result.BurialMin = ConfigBinder.Bind(config, "4 - Burial depth", displayName + " burial depth min (m)", defaultBurialMin,
                "Extra depth below the ground at the place where the deposit spawns, in metres. Each deposit gets a random value between min and max (0 and 0 = as placed by the game). Used when a zone is generated.", depth);
            result.BurialMax = ConfigBinder.Bind(config, "4 - Burial depth", displayName + " burial depth max (m)", defaultBurialMax,
                "Largest extra depth below the ground at the place where the deposit spawns, in metres. Min and max may be entered in any order.", depth);

            result.WishboneReacts = ConfigBinder.Bind(config, "5 - Wishbone", displayName + " reacts to Wishbone", defaultWishbone,
                "The Wishbone reacts to this deposit (the vanilla Wishbone range is used). Applies to deposits created afterwards.");

            result.PickaxeTier = ConfigBinder.Bind(config, "6 - Pickaxe tier", displayName + " pickaxe tier", defaultTier,
                "Minimum pickaxe needed: 0 = Antler pickaxe, 1 = Bronze pickaxe, 2 = Iron pickaxe, 3 = Black Metal pickaxe (the four vanilla pickaxes; every better pickaxe also works). Applies to deposits created afterwards.",
                new AcceptableValueRange<int>(0, 3));
            return result;
        }

        public void GetBurialRange(out float min, out float max)
        {
            float a = Math.Max(0f, BurialMin.Value);
            float b = Math.Max(0f, BurialMax.Value);
            min = Math.Min(a, b);
            max = Math.Max(a, b);
        }

        public void AddSettingsChangedHandler(EventHandler handler)
        {
            BurialMin.SettingChanged += handler;
            BurialMax.SettingChanged += handler;
            WishboneReacts.SettingChanged += handler;
            PickaxeTier.SettingChanged += handler;
        }
    }

    /// <summary>Settings of the gold processing chain: low-grade ore -> gold ore -> gold ingot -> coins, plus trader prices.</summary>
    public class GoldChainConfig
    {
        public ConfigEntry<int> LowGradePerGoldOre { get; private set; }
        public ConfigEntry<int> GoldOrePerIngot { get; private set; }
        public ConfigEntry<int> CoinsPerIngot { get; private set; }
        public ConfigEntry<int> CoinRecipeStationLevel { get; private set; }
        public ConfigEntry<float> SmelterSecondsPerOre { get; private set; }
        public ConfigEntry<float> BlastFurnaceSecondsPerOre { get; private set; }
        public ConfigEntry<float> ForgeCraftSeconds { get; private set; }
        public ConfigEntry<int> LowGradeSellValue { get; private set; }
        public ConfigEntry<int> GoldOreSellValue { get; private set; }
        public ConfigEntry<int> GoldIngotSellValue { get; private set; }

        public static GoldChainConfig Bind(ConfigFile config)
        {
            const string processing = "2 - Gold processing";
            const string trader = "3 - Trader prices";
            var result = new GoldChainConfig();

            result.LowGradePerGoldOre = ConfigBinder.Bind(config, processing, "Low-grade ore per Gold ore", 2,
                "Smelter: how many pieces of low-grade gold ore are consumed to get 1 gold ore. Applies immediately. (VNEI cannot display this ratio and shows 1:1.)",
                new AcceptableValueRange<int>(1, 20));
            result.GoldOrePerIngot = ConfigBinder.Bind(config, processing, "Gold ore per Gold ingot", 1,
                "Blast furnace: how many pieces of gold ore are consumed to get 1 gold ingot. Applies immediately. (VNEI cannot display this ratio and shows 1:1.)",
                new AcceptableValueRange<int>(1, 20));
            result.CoinsPerIngot = ConfigBinder.Bind(config, processing, "Coins per Gold ingot", 100,
                "Black forge: how many coins one gold ingot is forged into. Applies immediately.",
                new AcceptableValueRange<int>(1, 1000));
            result.CoinRecipeStationLevel = ConfigBinder.Bind(config, processing, "Black forge level for coins", 3,
                "Minimum black forge level required to forge gold ingots into coins (1-6, the highest level in the game). Applies immediately.",
                new AcceptableValueRange<int>(1, 6));

            result.SmelterSecondsPerOre = ConfigBinder.Bind(config, processing, "Smelter time per low-grade ore (seconds)", 30f,
                "How long the smelter works on one piece of low-grade gold ore. Other ores are not affected.",
                new AcceptableValueRange<float>(1f, 600f));
            result.BlastFurnaceSecondsPerOre = ConfigBinder.Bind(config, processing, "Blast furnace time per gold ore (seconds)", 30f,
                "How long the blast furnace works on one gold ore. Other ores are not affected.",
                new AcceptableValueRange<float>(1f, 600f));
            result.ForgeCraftSeconds = ConfigBinder.Bind(config, processing, "Black forge time for coins (seconds)", 2f,
                "How long forging gold ingots into coins takes at the black forge (the crafting progress bar). The vanilla crafting time is 2 seconds.",
                new AcceptableValueRange<float>(0.5f, 120f));

            result.LowGradeSellValue = ConfigBinder.Bind(config, trader, "Low-grade gold ore sell value", 15,
                "Coins a trader pays for one piece of low-grade gold ore. 0 = cannot be sold.",
                new AcceptableValueRange<int>(0, 1000));
            result.GoldOreSellValue = ConfigBinder.Bind(config, trader, "Gold ore sell value", 50,
                "Coins a trader pays for one gold ore. 0 = cannot be sold.",
                new AcceptableValueRange<int>(0, 1000));
            result.GoldIngotSellValue = ConfigBinder.Bind(config, trader, "Gold ingot sell value", 75,
                "Coins a trader pays for one gold ingot. 0 = cannot be sold.",
                new AcceptableValueRange<int>(0, 1000));
            return result;
        }

        public void AddSettingsChangedHandler(EventHandler handler)
        {
            LowGradePerGoldOre.SettingChanged += handler;
            GoldOrePerIngot.SettingChanged += handler;
            CoinsPerIngot.SettingChanged += handler;
            CoinRecipeStationLevel.SettingChanged += handler;
            SmelterSecondsPerOre.SettingChanged += handler;
            BlastFurnaceSecondsPerOre.SettingChanged += handler;
            ForgeCraftSeconds.SettingChanged += handler;
            LowGradeSellValue.SettingChanged += handler;
            GoldOreSellValue.SettingChanged += handler;
            GoldIngotSellValue.SettingChanged += handler;
        }
    }
}
