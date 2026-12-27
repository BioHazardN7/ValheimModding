using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using HarmonyLib;

namespace FortifyEnchantmentCompat
{
    /// <summary>
    ///     Compatibility patch: Valheim Enchantment System (kg_Enchantment skill) + FortifySkillsRedux.
    ///
    ///     Problem: Valheim Enchantment System never calls Skills.Skill.Raise for its skill. It adds XP
    ///     manually in kg.ValheimEnchantmentSystem.Utils.IncreaseSkillEXP (changes m_accumulator / m_level
    ///     directly). FortifySkillsRedux tracks its "fortified" level only inside a Skills.Skill.Raise
    ///     prefix, so for kg_Enchantment the fortified level is never created / never grows and the skill
    ///     is not protected on death.
    ///
    ///     Fix: prefix on Utils.IncreaseSkillEXP that does for kg_Enchantment what Fortify does for every
    ///     other skill in Skills.Skill.Raise:
    ///       1) raises the fortified skill (Fortify's own RaiseFortifySkill),
    ///       2) applies the Active Skill XP Multiplier from the Fortify config.
    ///     This plugin has no config of its own: all values come from the FortifySkillsRedux config
    ///     ("Mechanics" section, or "Modded Skill Settings" when "Use Individual Settings" is enabled).
    /// </summary>
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency(KgGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(FortifyGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class FortifyEnchantmentCompat : BaseUnityPlugin
    {
        public const string PluginName = "FortifyEnchantmentCompat";
        public const string PluginGUID = "BioHazardN7." + PluginName;
        public const string PluginVersion = "1.0.0";

        internal const string KgGuid = "kg.ValheimEnchantmentSystem";
        internal const string FortifyGuid = "Searica.Valheim.FortifySkillsRedux";

        // FortifySkillsRedux.Patches.SkillPatch.RaiseFortifySkill(Skills.Skill __instance, ref float factor)
        private delegate void RaiseFortifyDelegate(Skills.Skill skill, ref float factor);

        private static ManualLogSource _log;

        // Valheim
        private static MethodInfo _getSkill; // Skills.GetSkill(SkillType), not public in vanilla

        // FortifySkillsRedux (resolved by reflection)
        private static RaiseFortifyDelegate _raiseFortify; // SkillPatch.RaiseFortifySkill
        private static FieldInfo _fortifyInstance;         // FortifySkillsRedux.Instance
        private static MethodInfo _getActiveXpMult;        // FortifySkillsRedux.GetActiveSkillXPMult(Skills.Skill)

        private void Awake()
        {
            _log = Logger;

            if (!Chainloader.PluginInfos.ContainsKey(KgGuid))
            {
                _log.LogInfo("Valheim Enchantment System not found, nothing to patch.");
                return;
            }

            if (!Chainloader.PluginInfos.ContainsKey(FortifyGuid))
            {
                _log.LogInfo("FortifySkillsRedux not found, nothing to patch.");
                return;
            }

            try
            {
                if (!ResolveFortify())
                {
                    return;
                }

                // Valheim: Skills.GetSkill(SkillType) (not public in vanilla)
                _getSkill = AccessTools.Method(typeof(Skills), "GetSkill", new[] { typeof(Skills.SkillType) });
                if (_getSkill == null)
                {
                    _log.LogError("Skills.GetSkill(SkillType) not found. Patch disabled.");
                    return;
                }

                // kg: public static void Utils.IncreaseSkillEXP(Skills.SkillType skill, float exp)
                MethodInfo target = AccessTools.Method(
                    "kg.ValheimEnchantmentSystem.Utils:IncreaseSkillEXP",
                    new[] { typeof(Skills.SkillType), typeof(float) }
                );
                if (target == null)
                {
                    _log.LogError("kg.ValheimEnchantmentSystem.Utils.IncreaseSkillEXP(SkillType, float) not found (Enchantment System version changed?). Patch disabled.");
                    return;
                }

                new Harmony(PluginGUID).Patch(
                    target,
                    prefix: new HarmonyMethod(typeof(FortifyEnchantmentCompat), nameof(IncreaseSkillExpPrefix))
                );

                _log.LogInfo("Patched Utils.IncreaseSkillEXP: kg_Enchantment XP now also feeds FortifySkillsRedux.");
            }
            catch (Exception e)
            {
                _log.LogError("Failed to apply compatibility patch: " + e);
            }
        }

        /// <summary>
        ///     Finds the members of FortifySkillsRedux that are needed (they are private/internal there).
        /// </summary>
        private static bool ResolveFortify()
        {
            Type mainType = AccessTools.TypeByName("FortifySkillsRedux.FortifySkillsRedux");
            Type patchType = AccessTools.TypeByName("FortifySkillsRedux.Patches.SkillPatch");
            if (mainType == null || patchType == null)
            {
                _log.LogError("FortifySkillsRedux types not found (Fortify version changed?). Patch disabled.");
                return false;
            }

            MethodInfo raise = AccessTools.Method(
                patchType,
                "RaiseFortifySkill",
                new[] { typeof(Skills.Skill), typeof(float).MakeByRefType() }
            );
            _fortifyInstance = AccessTools.Field(mainType, "Instance");
            _getActiveXpMult = AccessTools.Method(mainType, "GetActiveSkillXPMult", new[] { typeof(Skills.Skill) });

            if (raise == null || _fortifyInstance == null || _getActiveXpMult == null)
            {
                _log.LogError("Some FortifySkillsRedux members were not found (Fortify version changed?). Patch disabled.");
                return false;
            }

            _raiseFortify = (RaiseFortifyDelegate)Delegate.CreateDelegate(typeof(RaiseFortifyDelegate), raise);
            return true;
        }

        /// <summary>
        ///     Runs before the Enchantment System adds XP to its skill, so the skill level is still the
        ///     "before" level - exactly like Fortify's own Skills.Skill.Raise prefixes expect.
        ///     Positional arguments (__0, __1) are used so parameter names of the original do not matter.
        /// </summary>
        private static void IncreaseSkillExpPrefix(Skills.SkillType __0, ref float __1)
        {
            // Same early-out as the original method
            float exp = __1;
            if (exp <= 0f) { return; }

            try
            {
                Player player = Player.m_localPlayer;
                if (player == null) { return; }

                Skills skills = player.GetSkills();
                if (skills == null) { return; }

                Skills.Skill skill = _getSkill.Invoke(skills, new object[] { __0 }) as Skills.Skill;
                if (skill == null || skill.m_info == null) { return; }

                // 1) Fortified skill XP (uses the XP before the active skill multiplier, like in Fortify).
                //    Fortify multiplies by m_increseStep itself, the same way the Enchantment System does.
                float factor = exp;
                _raiseFortify(skill, ref factor);

                // 2) Active Skill XP Multiplier from the Fortify config
                object fortify = _fortifyInstance.GetValue(null);
                if (fortify != null)
                {
                    float mult = (float)_getActiveXpMult.Invoke(fortify, new object[] { skill });
                    __1 = exp * mult;
                }
            }
            catch (Exception e)
            {
                _log.LogError("IncreaseSkillExpPrefix failed: " + e);
            }
        }
    }
}
