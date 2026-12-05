using BepInEx.Configuration;
using System;
using System.Collections.Generic;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// One portal: the values the .cfg is generated with (edit them in <see cref="PortalDefaults"/>)
    /// plus the config entries bound from them. Rules always read the entries, never a copy, so a
    /// change in the Configuration Manager is in effect on every already built portal immediately.
    /// </summary>
    internal sealed class PortalDefinition
    {
        // ---- Defaults written to the .cfg on first launch --------------------------------------

        /// <summary>Prefab name. For the two vanilla portals this is the game's own prefab.</summary>
        public string PrefabName;

        /// <summary>True for vanilla portals (modified in place); false for portals cloned from portal_wood.</summary>
        public bool IsVanilla;

        /// <summary>Config section name, e.g. "Ancient Portal".</summary>
        public string Section;

        public bool Enabled = true;
        public bool AllowEverything;
        public string AllowedItems = "";
        public bool RequireGlobalKeys = true;
        public string RequiredGlobalKeys = "";
        /// <summary>The crafting station needed to build the portal (a prefab name); empty means none.</summary>
        public string Workbench = "piece_workbench";
        public string BuildingCost = "";

        /// <summary>Takes tamed animals that follow the player through this portal.</summary>
        public bool TeleportTamedAnimals;

        /// <summary>Takes the cart the player pulls through this portal.</summary>
        public bool TeleportCarts;

        /// <summary>"#RRGGBB": tints this portal's icon on the map and its ">>" tag in the XPortal list.</summary>
        public string Color = "#FFFFFF";

        // ---- Bound entries (set by PortalManager.Initialize) ------------------------------------

        public PortalConfig Cfg;

        /// <summary>Localization token used as the piece name, e.g. "$EPS_portal_ancient".</summary>
        public string NameToken => "$EPS_" + PrefabName;

        private string _allowedRaw;
        private HashSet<string> _allowedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Allowed Items parsed into a set; re-parsed only when the config value changed.</summary>
        public HashSet<string> AllowedSet
        {
            get
            {
                string raw = Cfg.AllowedItems.Value ?? "";
                if (!string.Equals(raw, _allowedRaw, StringComparison.Ordinal))
                {
                    _allowedRaw = raw;
                    _allowedSet = new HashSet<string>(ListUtil.Split(raw), StringComparer.OrdinalIgnoreCase);
                }
                return _allowedSet;
            }
        }
    }

    /// <summary>The config entries of one portal (the "[N - Name]" section). Every rule reads these entries live, so a change takes effect at once.</summary>
    internal sealed class PortalConfig
    {
        public ConfigEntry<bool> Enabled;
        public ConfigEntry<bool> AllowEverything;
        public ConfigEntry<string> AllowedItems;
        public ConfigEntry<bool> RequireGlobalKeys;
        public ConfigEntry<string> RequiredGlobalKeys;
        public ConfigEntry<string> Workbench;
        public ConfigEntry<string> BuildingCost;
        public ConfigEntry<bool> TeleportTamedAnimals;
        public ConfigEntry<bool> TeleportCarts;
        public ConfigEntry<string> Colour;
    }

    /// <summary>Small helper for colours written as text.</summary>
    internal static class ColorUtil
    {
        /// <summary>Parses "#RRGGBB" / "#RRGGBBAA" / a colour name. False for empty or invalid text.</summary>
        public static bool TryParse(string text, out UnityEngine.Color color)
        {
            color = UnityEngine.Color.white;
            return !string.IsNullOrWhiteSpace(text) && UnityEngine.ColorUtility.TryParseHtmlString(text.Trim(), out color);
        }
    }

    /// <summary>Small helper for lists written as text.</summary>
    internal static class ListUtil
    {
        /// <summary>Splits "a, b,,c" into ["a","b","c"].</summary>
        public static List<string> Split(string value)
        {
            List<string> result = new List<string>();
            if (string.IsNullOrEmpty(value)) { return result; }
            foreach (string part in value.Split(','))
            {
                string trimmed = part.Trim();
                if (trimmed.Length > 0) { result.Add(trimmed); }
            }
            return result;
        }
    }
}