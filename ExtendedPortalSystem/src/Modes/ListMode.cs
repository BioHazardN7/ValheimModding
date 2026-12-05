using HarmonyLib;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// "XPortal" operating mode: every portal has a destination of its own, picked from the list of all
    /// portals in a window that opens when the portal is used. The destination is stored in the portal
    /// (see <see cref="PortalDirectory"/>) and the journey is made by this mod, not by the game's own
    /// pairing of portals by name.
    /// </summary>
    internal static class ListMode
    {
        // Whether the operating mode is XPortal (the portal window with the list of destinations).
        internal static bool Active => GeneralSettings.Mode.Value == TravelMode.XPortal;

        /// <summary>The destination stored in a portal that stands in the world.</summary>
        internal static bool TryGetDestination(TeleportWorld portal, out PortalRecord destination)
        {
            destination = null;

            ZNetView view = portal.m_nview;
            if (view == null || !view.IsValid()) { return false; }

            ZDO zdo = view.GetZDO();
            if (!zdo.GetBool(PortalDirectory.KeyHasDestination)) { return false; }

            destination = PortalDirectory.At(zdo.GetVec3(PortalDirectory.KeyDestination, Vector3.zero));
            return destination != null;
        }

        /// <summary>A player walks into a portal. Always false: this mode makes the journey itself.</summary>
        internal static bool Enter(PortalDefinition portal, TeleportWorld instance, Player player)
        {
            if (!TryGetDestination(instance, out PortalRecord destination)) { return false; }
            if (!PortalAccessCheck.Check(portal, player) || !PortalCompanions.Begin(portal, player)) { return false; }

            PortalTravel.Go(player, destination);
            return false;
        }

        // ---- The default portal -------------------------------------------------------------------

        /// <summary>Whether this portal is the default one (the portal that new portals lead to).</summary>
        internal static bool IsDefault(PortalRecord portal)
        {
            Vector3 stored = GeneralSettings.DefaultPortal.Value;
            return stored != Vector3.zero && (portal.Position - stored).sqrMagnitude < 0.25f;
        }

        /// <summary>The default portal, or null when none is set or it no longer exists.</summary>
        internal static PortalRecord DefaultPortal()
        {
            Vector3 stored = GeneralSettings.DefaultPortal.Value;
            return stored == Vector3.zero ? null : PortalDirectory.At(stored);
        }

        // ---- Showing a portal on the map ----------------------------------------------------------

        /// <summary>Opens the map on a portal and plays the game's own map ping there (other players on the server see the ping too).</summary>
        internal static void ShowOnMap(PortalRecord portal)
        {
            if (GeneralSettings.PingMapDisabled.Value || Minimap.instance == null) { return; }
            Minimap.instance.ShowPointOnMap(portal.Position);

            // The game's own map ping (the same as the ping button of the map): its icon and animation.
            // Like any ping of the game, other players on the server see it too.
            if (Chat.instance != null && Player.m_localPlayer != null)
            {
                Chat.instance.SendPing(portal.Position);
            }
        }

        // ---- Texts ---------------------------------------------------------------------------------

        /// <summary>The ">>" in front of a portal's name, in the colour set for that portal.</summary>
        internal static string ColourTag(PortalRecord portal)
        {
            if (!GeneralSettings.DisplayPortalColour.Value) { return ""; }
            return $"<color=#{ColorUtility.ToHtmlStringRGB(PortalMarkers.ColourOf(portal))}>>> </color>";
        }
    }

    /// <summary>The hover text of a portal shows its name and where it leads.</summary>
    [HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.GetHoverText))]
    internal static class ListHoverTextPatch
    {
        /// <summary>Builds the hover text: the name, where the portal leads and the key that opens the settings. Portals of other mods keep their own text.</summary>
        [HarmonyPrefix]
        private static bool Prefix(TeleportWorld __instance, ref string __result)
        {
            if (!ListMode.Active || PortalManager.Find(__instance) == null) { return true; }
            if (__instance.m_nview == null || !__instance.m_nview.IsValid()) { return true; }

            string name = __instance.m_nview.GetZDO().GetString("tag");
            if (string.IsNullOrEmpty(name)) { name = "$EPS_portal_tag_none"; }

            string target = ListMode.TryGetDestination(__instance, out PortalRecord destination)
                ? ListMode.ColourTag(destination) + destination.ShownName
                : "$EPS_portal_target_none";

            __result = Localization.instance.Localize(
                "$EPS_portal_tag: " + name + "\n" +
                "$EPS_portal_target: " + target + "\n" +
                "[<color=yellow><b>$KEY_Use</b></color>] $EPS_portal_settag");
            return false;
        }
    }

    /// <summary>List mode: a portal that was just built leads to the default portal at once.</summary>
    [HarmonyPatch(typeof(Piece), nameof(Piece.SetCreator))]
    internal static class NewPortalToDefaultPatch
    {
        /// <summary>A portal has just been built: points it at the default portal, if there is one and it is not this portal itself.</summary>
        [HarmonyPostfix]
        private static void Postfix(Piece __instance)
        {
            if (!ListMode.Active) { return; }

            TeleportWorld portal = __instance.GetComponent<TeleportWorld>();
            if (portal == null || PortalManager.Find(portal) == null) { return; }
            if (portal.m_nview == null || !portal.m_nview.IsValid()) { return; }

            PortalRecord target = ListMode.DefaultPortal();
            Vector3 here = portal.m_nview.GetZDO().GetPosition();
            if (target == null || (target.Position - here).sqrMagnitude < 0.25f) { return; }

            PortalDirectory.RequestChange(here, "", true, target.Position);
        }
    }
}
