using BepInEx.Configuration;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>How portals are linked and how the destination is chosen.</summary>
    internal enum TravelMode
    {
        /// <summary>Portals are paired by their names, as in the original game.</summary>
        Vanilla,
        /// <summary>The destination is picked from a drop-down list when a portal is configured.</summary>
        XPortal,
        /// <summary>The destination is picked on the map after walking into a portal.</summary>
        TargetPortal
    }

    /// <summary>How much of the mod's own messages reach the log.</summary>
    internal enum LogVerbosity
    {
        Error,
        Warning,
        Info,
        Debug
    }

    /// <summary>A two-state setting that the Configuration Manager shows as Off / On.</summary>
    internal enum OnOff
    {
        Off = 0,
        On = 1
    }

    /// <summary>The "[0 - General]" section.</summary>
    internal static class GeneralSettings
    {
        // The name of the config section; the number keeps it first in the file.
        internal const string Section = "0 - General";

        // Settings of [0 - General]. The ones created with synced: false belong to this client only.
        internal static ConfigEntry<TravelMode> Mode;
        internal static ConfigEntry<bool> RemoveNameLengthLimit;
        internal static ConfigEntry<float> CompanionSearchRadius;
        internal static ConfigEntry<bool> UseReplacedPortalIcon;
        internal static ConfigEntry<bool> UseRecolouredLoadingScreen;
        internal static ConfigEntry<bool> UseNewLoadingBackgrounds;
        internal static ConfigEntry<LogVerbosity> LogLevel;

        // XPortal mode
        internal static ConfigEntry<bool> PingMapDisabled;
        internal static ConfigEntry<bool> DisplayPortalColour;
        internal static ConfigEntry<bool> HidePortalDistance;
        internal static ConfigEntry<Vector3> DefaultPortal;

        // TargetPortal mode
        internal static ConfigEntry<OnOff> HideMapPins;

        /// <summary>Creates every entry of the [0 - General] section. Entries bound with synced: true come from the server; the others are for this client only.</summary>
        internal static void Bind(ConfigFile config)
        {
            Mode = ConfigBinding.Bind(config, Section, "Operating Mode", TravelMode.XPortal,
                "How the destination of a portal is chosen. " +
                "Vanilla: portals are paired by name, as in the original game. " +
                "XPortal: each portal has a destination of its own, picked from a list of all portals in a window. " +
                "TargetPortal: walk into a portal and click the destination portal on the map. " +
                "The rules of the portal you enter (items, keys) apply in every mode. Reload the world after changing it.",
                synced: true);

            RemoveNameLengthLimit = ConfigBinding.Bind(config, Section, "Remove Portal Name Length Limit", true,
                "Lifts the game's limit on how long a portal's name can be.",
                synced: true);

            CompanionSearchRadius = ConfigBinding.Bind(config, Section, "Companion Search Radius", 15f,
                "Radius in metres around you in which tamed animals are taken through a portal that has 'Teleport Tamed Animals' on.",
                synced: true);

            UseReplacedPortalIcon = ConfigBinding.Bind(config, Section, "Use Replaced Portal Map Icon", true,
                "The map marker of a portal uses the game's hand-placed portal icon (the 'Icon4' pin). " +
                "true: if another mod replaces that icon with its own picture, portal markers use the replaced picture too. " +
                "false: portal markers always use the game's original icon. " +
                "Client-side setting, not synchronized with the server. Applies at the next map redraw.",
                synced: false);
            UseReplacedPortalIcon.SettingChanged += (sender, args) => PortalMarkers.RequestRedraw();

            UseRecolouredLoadingScreen = ConfigBinding.Bind(config, Section, "Use Recoloured Loading Screen", true,
                "The swirl on the loading screen that is shown while you travel through a portal. " +
                "true: it takes the colour of the portal you entered. " +
                "false: the game's original loading screen is used. " +
                "Client-side setting, not synchronized with the server. Applies to the next journey.",
                synced: false);

            UseNewLoadingBackgrounds = ConfigBinding.Bind(config, Section, "Use New Loading Backgrounds", true,
                "The loading screen that is shown while you travel through a portal. " +
                "true: pictures of the biomes (BG_<Biome>_<Index>.jpg built into the mod): a random picture of the biome you leave on the whole screen, " +
                "and, when the portal leads to another biome, a round picture of that biome in the middle of the swirl. " +
                "false: the game's standard black background. " +
                "Client-side setting, not synchronized with the server. Applies to the next journey.",
                synced: false);

            LogLevel = ConfigBinding.Bind(config, Section, "LogLevel", LogVerbosity.Warning,
                "How much the mod writes to the log. Error: errors only. Warning: also settings problems. " +
                "Info: also start-up messages. Debug: everything, including each use of a portal. " +
                "Client-side setting, not synchronized with the server.",
                synced: false);

            // ---- XPortal mode ----
            PingMapDisabled = ConfigBinding.Bind(config, Section, "PingMapDisabled", false,
                "[XPortal] Removes the 'Show on map' button from the portal window, for players who play without a map. " +
                "Enforced by the server.",
                synced: true);

            DisplayPortalColour = ConfigBinding.Bind(config, Section, "DisplayPortalColour", true,
                "[XPortal] Puts a \">>\" tag in each portal's 'Portal Colour' in front of its name in the destination list. " +
                "Client-side setting, not synchronized with the server.",
                synced: false);

            HidePortalDistance = ConfigBinding.Bind(config, Section, "HidePortalDistance", false,
                "[XPortal] Leaves the distance out of the destination list. Enforced by the server.",
                synced: true);

            DefaultPortal = ConfigBinding.Bind(config, Section, "DefaultPortal", Vector3.zero,
                "[XPortal] The portal that a newly built portal leads to straight away. " +
                "Set it with the 'Default portal' tick in the portal window; the value is that portal's position, (0, 0, 0) means none. " +
                "Client-side setting, not synchronized with the server.",
                synced: false);

            // ---- TargetPortal mode ----
            HideMapPins = ConfigBinding.Bind(config, Section, "Hide map pins", OnOff.On,
                "[TargetPortal] Hides all other map pins while you pick a destination, so only the portals are left. " +
                "Client-side setting, not synchronized with the server.",
                synced: false);
        }
    }
}
