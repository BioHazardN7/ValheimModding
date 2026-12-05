using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;

namespace ExtendedPortalSystem
{
    /// <summary>The game's own "let everything through" switch on a portal.</summary>
    internal static class AllowAllSwitch
    {
        // The game's private flag m_allowAllItems of a portal.
        private static readonly FieldInfo Field = AccessTools.Field(typeof(TeleportWorld), "m_allowAllItems");

        /// <summary>Sets the game's "allow everything" flag on a portal.</summary>
        internal static void Set(TeleportWorld portal, bool value)
        {
            if (portal != null && Field != null) { Field.SetValue(portal, value); }
        }
    }

    /// <summary>
    /// A player walks into a portal of this mod. The portal's rules are checked first (turned off, items,
    /// keys, in that order), then the journey is made as the operating mode says.
    /// </summary>
    [HarmonyPatch]
    internal static class PortalEntryPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() => Patching.Overloads(typeof(TeleportWorld), "Teleport");

        /// <summary>
        /// A player walks into a portal: remembers which portal it is (the rules below read that), checks its rules and makes the journey the operating mode asks for.
        /// Portals of other mods are left to the game.
        /// </summary>
        [HarmonyPrefix]
        private static bool Prefix(TeleportWorld __instance, object[] __args)
        {
            PortalDefinition portal = PortalManager.Find(__instance);
            PortalScope.Active = portal;
            if (portal == null) { return true; }

            Player player = __args != null && __args.Length > 0 ? __args[0] as Player : null;
            if (player == null) { return true; }

            PortalLoadingScreen.Entered(portal, player); // the loading screen of the journey takes this portal's colour

            switch (GeneralSettings.Mode.Value)
            {
                case TravelMode.TargetPortal:
                    // Walking in opens the map instead (see MapMode); nothing else may start a journey.
                    return false;

                case TravelMode.XPortal:
                    return ListMode.Enter(portal, __instance, player);

                default:
                    // The game's own pairing: an unpaired portal does nothing.
                    if (!__instance.TargetFound()) { return true; }
                    if (!PortalAccessCheck.Check(portal, player) || !PortalCompanions.Begin(portal, player))
                    {
                        PortalScope.Active = null;
                        return false;
                    }

                    // The rules have approved this player; the game's own item check must not overrule them.
                    AllowAllSwitch.Set(__instance, true);
                    return true;
            }
        }

        // Finalizer: it runs even when the original throws, so no state is left behind.
        [HarmonyFinalizer]
        private static void Finalizer(TeleportWorld __instance)
        {
            AllowAllSwitch.Set(__instance, false);
            PortalCompanions.End();
            PortalScope.Active = null;
        }
    }

    /// <summary>While a portal updates its glow, the glow follows that portal's rules.</summary>
    [HarmonyPatch]
    internal static class PortalGlowPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() => Patching.Overloads(typeof(TeleportWorld), "UpdatePortal");

        [HarmonyPrefix]
        private static void Prefix(TeleportWorld __instance) => PortalScope.Active = PortalManager.Find(__instance);

        [HarmonyFinalizer]
        private static void Finalizer() => PortalScope.Active = null;
    }

    /// <summary>
    /// The game's check "may this inventory teleport?". While one of our portals is asking, the answer is
    /// the portal's own: switched off or missing key means no, an allowed item no longer blocks.
    /// </summary>
    [HarmonyPatch]
    internal static class InventoryCheckPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() => Patching.Overloads(typeof(Inventory), "IsTeleportable", onlyBool: true);

        /// <summary>
        /// After the game's check: while one of our portals is asking, its own rules decide. Switched off means no; an item the portal allows no longer blocks;
        /// a missing key means no.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(Inventory __instance, ref bool __result)
        {
            PortalDefinition portal = PortalScope.Active;
            if (portal == null) { return; }

            if (!portal.Cfg.Enabled.Value) { __result = false; return; }

            if (!__result && PortalRules.ItemsAllowed(portal, __instance)) { __result = true; }
            if (__result && !PortalRules.KeysSatisfied(portal)) { __result = false; }
        }
    }

    /// <summary>
    /// Whether a portal looks connected (and glows). In list mode: it has a destination that exists.
    /// In map mode: always, the destination is chosen on the map.
    /// </summary>
    internal static class ConnectedLook
    {
        /// <summary>True when the game should answer for itself (Vanilla mode, or a portal of another mod); false with the answer in result when this mod answers.</summary>
        internal static bool Prefix(TeleportWorld portal, out bool result)
        {
            result = false;
            if (PortalManager.Find(portal) == null) { return true; }

            switch (GeneralSettings.Mode.Value)
            {
                case TravelMode.TargetPortal: result = true; return false;
                case TravelMode.XPortal: result = ListMode.TryGetDestination(portal, out _); return false;
                default: return true;
            }
        }
    }

    /// <summary>Whether the portal has a destination, as the game asks it (the answer comes from ConnectedLook).</summary>
    [HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.HaveTarget))]
    internal static class HaveTargetPatch
    {
        /// <summary>Lets ConnectedLook answer instead of the game, when it has an answer.</summary>
        [HarmonyPrefix]
        private static bool Prefix(TeleportWorld __instance, ref bool __result)
        {
            bool outcome = ConnectedLook.Prefix(__instance, out bool result);
            if (!outcome) { __result = result; }
            return outcome;
        }
    }

    /// <summary>Whether the portal's destination is there, as the game asks it (the answer comes from ConnectedLook).</summary>
    [HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.TargetFound))]
    internal static class TargetFoundPatch
    {
        /// <summary>Lets ConnectedLook answer instead of the game, when it has an answer.</summary>
        [HarmonyPrefix]
        private static bool Prefix(TeleportWorld __instance, ref bool __result)
        {
            bool outcome = ConnectedLook.Prefix(__instance, out bool result);
            if (!outcome) { __result = result; }
            return outcome;
        }
    }

    /// <summary>
    /// The name box that opens when a portal is used. List mode replaces it with the portal window;
    /// otherwise the limit on the length of the name is lifted when the config says so.
    /// </summary>
    [HarmonyPatch]
    internal static class PortalNameBoxPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() => Patching.Overloads(typeof(TextInput), "RequestText");

        /// <summary>The game opens the name box: in list mode the portal window opens instead; otherwise the limit on the length of the name is lifted when the config says so.</summary>
        [HarmonyPrefix]
        private static bool Prefix(object[] __args)
        {
            if (__args == null || __args.Length == 0 || !(__args[0] is TeleportWorld portal)) { return true; }
            if (PortalManager.Find(portal) == null) { return true; }

            if (ListMode.Active && ListWindow.Instance.Show(portal)) { return false; }

            if (GeneralSettings.RemoveNameLengthLimit.Value)
            {
                for (int i = 1; i < __args.Length; i++)
                {
                    if (__args[i] is int) { __args[i] = 0; break; } // 0: no limit
                }
            }
            return true;
        }
    }

    /// <summary>The new portals have to be on the game's list of portal prefabs.</summary>
    [HarmonyPatch(typeof(Game), nameof(Game.Awake))]
    internal static class PortalPrefabListPatch
    {
        /// <summary>Adds the prefabs of the new portals to the game's list of portal prefabs, which it uses to find the portals in the world data.</summary>
        [HarmonyPrefix]
        private static void Prefix(Game __instance)
        {
            foreach (PortalDefinition portal in PortalManager.All)
            {
                if (portal.IsVanilla) { continue; }

                int hash = portal.PrefabName.GetStableHashCode();
                if (!__instance.PortalPrefabHash.Contains(hash)) { __instance.PortalPrefabHash.Add(hash); }
            }
        }
    }

    /// <summary>When the language changes, the descriptions are written again in it.</summary>
    [HarmonyPatch(typeof(Localization), nameof(Localization.SetupLanguage))]
    internal static class LanguageChangePatch
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix() => PortalManager.RefreshDescriptions();
    }
}
