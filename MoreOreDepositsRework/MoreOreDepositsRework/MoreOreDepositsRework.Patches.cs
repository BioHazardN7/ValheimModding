using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace MoreOreDepositsRework
{
    /// <summary>
    /// Crafting time at the black forge. The vanilla crafting duration is one value for every recipe, so it is set when
    /// the craft button is pressed: the coin recipe uses the config value, every other recipe the original duration.
    /// </summary>
    [HarmonyPatch]
    public static class ForgeCraftTimePatch
    {
        private static float originalDuration = -1f;
        private static bool failed;

        public static bool Prepare()
        {
            return AccessTools.Method(typeof(InventoryGui), "OnCraftPressed") != null;
        }

        public static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(InventoryGui), "OnCraftPressed");
        }

        public static void Postfix(InventoryGui __instance)
        {
            ReworkPlugin plugin = ReworkPlugin.Instance;
            if (failed || plugin == null)
            {
                return;
            }

            try
            {
                Traverse gui = Traverse.Create(__instance);
                Traverse duration = gui.Field("m_craftDuration");
                Traverse craftRecipe = gui.Field("m_craftRecipe");
                if (!duration.FieldExists() || !craftRecipe.FieldExists())
                {
                    failed = true;
                    Jotunn.Logger.LogWarning("Black forge crafting time is disabled: this game version has different crafting fields.");
                    return;
                }

                if (originalDuration < 0f)
                {
                    originalDuration = duration.GetValue<float>();
                }

                Recipe recipe = craftRecipe.GetValue<Recipe>();
                bool isCoinRecipe = recipe != null && (recipe == plugin.CoinRecipe || recipe.name == ReworkPlugin.CoinRecipeName);
                duration.SetValue(isCoinRecipe ? plugin.ForgeCraftSeconds : originalDuration);
            }
            catch (Exception ex)
            {
                failed = true;
                Jotunn.Logger.LogWarning("Black forge crafting time is disabled: " + ex.Message);
            }
        }
    }

    /// <summary>
    /// The game clears and refills its text table whenever a language is set up (at start and when the language is
    /// changed). The mod's texts are added again afterwards, after other postfixes (Priority.Last).
    /// </summary>
    [HarmonyPatch]
    public static class LocalizationSetupPatch
    {
        public static bool Prepare()
        {
            return AccessTools.Method(typeof(Localization), "SetupLanguage") != null;
        }

        public static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(Localization), "SetupLanguage");
        }

        [HarmonyPriority(Priority.Last)]
        public static void Postfix(Localization __instance, object[] __args)
        {
            string language = __args != null && __args.Length > 0 ? __args[0] as string : null;
            TranslationLoader.Apply(language, __instance);
        }
    }
}
