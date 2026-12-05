using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Owns the portal list: binds the config, creates the four new portals as clones of portal_wood,
    /// and keeps every portal piece (name, description, build cost, crafting station, enabled state,
    /// build-menu position) in line with the current config.
    /// </summary>
    internal static class PortalManager
    {
        // The prefab the new portals are cloned from.
        private const string ModelSourcePrefab = "portal_wood";

        // The nine portals, in the order of the build menu (see PortalDefaults).
        private static readonly List<PortalDefinition> Definitions = PortalDefaults.Create();
        private static readonly Dictionary<string, PortalDefinition> ByPrefab =
            Definitions.ToDictionary(p => p.PrefabName, p => p);

        // One shared key: any edit re-applies every portal, and a burst of edits becomes one pass.
        private static readonly object ApplyKey = new object();

        // The config file of the mod.
        private static ConfigFile _config;
        // Whether the new portals have been created (they are created once).
        private static bool _created;
        // Whether the pieces are registered, so that settings may be applied.
        private static bool _ready;

        // The game's private flag m_allowAllItems of a portal.
        private static readonly FieldInfo AllowAllItemsField = AccessTools.Field(typeof(TeleportWorld), "m_allowAllItems");

        internal static IEnumerable<PortalDefinition> All => Definitions;

        /// <summary>The definition of a portal that stands in the world (found by its prefab).</summary>
        internal static PortalDefinition Find(TeleportWorld portal)
        {
            if (portal == null) { return null; }
            TryGet(global::Utils.GetPrefabName(portal.gameObject), out PortalDefinition definition);
            return definition;
        }

        /// <summary>The prefab of a portal of this mod by name, also for the vanilla portal_wood before the world exists.</summary>
        internal static GameObject FindPrefab(string prefabName)
        {
            return TryGet(prefabName, out PortalDefinition d) ? GetPortalPrefab(d) : PrefabManager.Instance.GetPrefab(prefabName);
        }

        /// <summary>The definition belonging to a prefab hash (as stored in a portal's data).</summary>
        internal static PortalDefinition FindByHash(int prefabHash)
        {
            foreach (PortalDefinition d in Definitions)
            {
                if (d.PrefabName.GetStableHashCode() == prefabHash) { return d; }
            }
            return null;
        }

        /// <summary>The definition of a portal by its prefab name; false for a prefab that is not one of this mod's portals.</summary>
        internal static bool TryGet(string prefabName, out PortalDefinition portal)
        {
            portal = null;
            return !string.IsNullOrEmpty(prefabName) && ByPrefab.TryGetValue(prefabName, out portal);
        }

        // ---- Config ---------------------------------------------------------------------------

        /// <summary>Binds every portal's section, in list order. Call once from Awake.</summary>
        internal static void Initialize(ConfigFile config)
        {
            _config = config;

            GeneralSettings.Bind(config);

            for (int i = 0; i < Definitions.Count; i++)
            {
                PortalDefinition d = Definitions[i];
                PortalConfig c = new PortalConfig();
                d.Cfg = c;

                // "1 - Wood Portal", "2 - ...": the file keeps the order of the list (see PortalDefaults).
                string section = PortalDefaults.NumberedSections ? $"{i + 1} - {d.Section}" : d.Section;

                c.Enabled = Bind(section, "Enabled", d.Enabled,
                    $"Enable/Disable the {d.Section}.");
                c.AllowEverything = Bind(section, "Allow Everything", d.AllowEverything,
                    "Allow all items through this portal. Overrides Allowed Items.");
                c.AllowedItems = Bind(section, "Allowed Items", d.AllowedItems,
                    "A comma separated list of the item types allowed through this portal. " +
                    "Find item ids: https://valheim.fandom.com/wiki/Item_IDs");
                c.RequireGlobalKeys = Bind(section, "Require Global Keys", d.RequireGlobalKeys,
                    "Require global keys to use this portal.");
                c.RequiredGlobalKeys = Bind(section, "Required Global Keys", d.RequiredGlobalKeys,
                    "One or more global keys, separated by commas, that must be set in the world to use this portal. " +
                    "Example: defeated_eikthyr,defeated_gdking");
                c.Workbench = Bind(section, "Crafting Station", d.Workbench,
                    $"The crafting station that has to be near for {d.Section} to be built. None: no station is needed. " +
                    "Custom: type the prefab name of any crafting station, e.g. piece_workbench.",
                    ConfigDrawers.DrawStation);
                c.BuildingCost = Bind(section, "Building Cost", d.BuildingCost,
                    "Cost to build, one row per item: amount, item id and whether it is given back when the portal is taken down (Recover). " +
                    "Find item ids: https://valheim.fandom.com/wiki/Item_IDs " +
                    "Stored as resource_id,amount,refund eg: Wood,8,true|LeatherScraps,4,false",
                    ConfigDrawers.DrawCost);

                c.TeleportTamedAnimals = Bind(section, "Teleport Tamed Animals", d.TeleportTamedAnimals,
                    $"Take tamed animals that are following you through the {d.Section}. " +
                    "Only animals within 'Companion Search Radius' (see [0 - General]) come along. Experimental.");
                c.TeleportCarts = Bind(section, "Teleport Carts", d.TeleportCarts,
                    $"Take the cart you are pulling through the {d.Section} and hitch it to you again on arrival. " +
                    "The cart's contents follow this portal's item rules: a cart carrying an item the portal does not allow stops the journey. Experimental.");
                c.Colour = Bind(section, "Portal Colour", d.Color,
                    $"Colour of the {d.Section}, as #RRGGBB (for example #FF8800): it tints the portal's icon on the map " +
                    "and the \">>\" tag in the XPortal destination list.");

                c.Enabled.SettingChanged += OnSettingChanged;
                c.AllowEverything.SettingChanged += OnSettingChanged;
                c.AllowedItems.SettingChanged += OnSettingChanged;
                c.RequireGlobalKeys.SettingChanged += OnSettingChanged;
                c.RequiredGlobalKeys.SettingChanged += OnSettingChanged;
                c.Workbench.SettingChanged += OnSettingChanged;
                c.BuildingCost.SettingChanged += OnSettingChanged;
                c.TeleportTamedAnimals.SettingChanged += OnSettingChanged;
                c.TeleportCarts.SettingChanged += OnSettingChanged;
                c.Colour.SettingChanged += OnSettingChanged;
            }
        }

        // Server-synced (admin only) entry.
        private static ConfigEntry<T> Bind<T>(string section, string key, T value, string description,
            Action<ConfigEntryBase> customDrawer = null)
        {
            return ConfigBinding.Bind(_config, section, key, value, description, synced: true, customDrawer: customDrawer);
        }

        /// <summary>
        /// Any setting of a portal changed (in the Configuration Manager, in the file, or from the server): apply everything again,
        /// once, a second after the last change.
        /// </summary>
        private static void OnSettingChanged(object sender, EventArgs e)
        {
            // Config sync and file reloads can fire before the prefabs exist; OnPiecesRegistered applies then.
            if (!_ready) { return; }
            Deferred.Once(ApplyKey, 1f, ApplyAll);
        }

        // ---- Registration ---------------------------------------------------------------------

        /// <summary>Creates the new portals as clones of portal_wood. Hooked to Jotunn's vanilla-prefabs event.</summary>
        internal static void CreateCustomPortals()
        {
            if (_created) { return; }
            _created = true;

            foreach (PortalDefinition d in Definitions)
            {
                if (d.IsVanilla) { continue; }

                GameObject clone = PrefabManager.Instance.CreateClonedPrefab(d.PrefabName, ModelSourcePrefab);
                if (clone == null)
                {
                    Log.Error($"Could not clone '{ModelSourcePrefab}' for {d.PrefabName}; this portal is unavailable.");
                    continue;
                }

                // Snap point, texture and effect colour of this portal (see PortalVisualSettings).
                try
                {
                    PortalVisuals.Apply(clone, d.PrefabName);
                }
                catch (Exception e)
                {
                    Log.Error($"Could not apply the look of {d.PrefabName}: {e}");
                }

                // Real values are applied in ApplyAll once every piece is registered; this is the
                // minimum Jotunn needs to put the piece into the hammer.
                List<RequirementConfig> requirements = new List<RequirementConfig>();
                List<CostEntry> cost = ParseCost(d.Cfg.BuildingCost.Value, d.Section);
                if (cost != null)
                {
                    foreach (CostEntry entry in cost)
                    {
                        requirements.Add(new RequirementConfig { Item = entry.Item, Amount = entry.Amount, Recover = entry.Refund });
                    }
                }

                PieceConfig pieceConfig = new PieceConfig
                {
                    PieceTable = PieceTables.Hammer,
                    Category = PieceCategories.Misc,
                    AllowedInDungeons = false,
                    Requirements = requirements.ToArray()
                };
                PieceManager.Instance.AddPiece(new CustomPiece(clone, false, pieceConfig));
            }

            // The vanilla portals that share the portal_wood model (not portal_stone). This comes after the loop,
            // so the clones above were taken from the untouched model.
            foreach (PortalDefinition d in Definitions)
            {
                if (!d.IsVanilla) { continue; }

                try
                {
                    PortalVisuals.Apply(PrefabManager.Instance.GetPrefab(d.PrefabName), d.PrefabName);
                }
                catch (Exception e)
                {
                    Log.Error($"Could not apply the look of {d.PrefabName}: {e}");
                }
            }
        }

        /// <summary>Hooked to Jotunn's pieces-registered event; also runs on every world load.</summary>
        internal static void OnPiecesRegistered()
        {
            _ready = true;
            ApplyAll();
            PortalIcons.ApplyEmbedded();
        }

        // ---- Applying the config to the pieces --------------------------------------------------

        /// <summary>
        /// Applies the config to every portal (name, description, crafting station, cost, whether it can be built), puts the portals in order
        /// in the build menu and redraws the map icons. Runs when the pieces are registered and after every change of a setting.
        /// </summary>
        internal static void ApplyAll()
        {
            if (!_ready) { return; }

            foreach (PortalDefinition d in Definitions)
            {
                try
                {
                    ApplyPiece(d);
                }
                catch (Exception e)
                {
                    Log.Error($"Failed to apply the settings of {d.PrefabName}: {e}");
                }
            }

            ReorderBuildMenu();
            PortalMarkers.RequestRedraw();

            // Show the change to a player who has the hammer out right now.
            if (Player.m_localPlayer != null) { Player.m_localPlayer.UpdateAvailablePiecesList(); }
        }

        /// <summary>Rebuilds only the descriptions; used when the language changes.</summary>
        internal static void RefreshDescriptions()
        {
            if (!_ready) { return; }

            foreach (PortalDefinition d in Definitions)
            {
                Piece piece = GetPiece(d);
                if (piece != null) { piece.m_description = BuildDescription(d); }
            }
        }

        /// <summary>The Piece of a portal's prefab, or null if the prefab cannot be found yet.</summary>
        private static Piece GetPiece(PortalDefinition d)
        {
            GameObject prefab = GetPortalPrefab(d);
            return prefab != null ? prefab.GetComponent<Piece>() : null;
        }

        // The prefabs of the vanilla portals found so far.
        private static readonly Dictionary<string, GameObject> VanillaPrefabs = new Dictionary<string, GameObject>();

        /// <summary>
        /// The prefab of a portal. The portals this mod creates are always known to Jotunn. A vanilla portal (portal_wood)
        /// is known to it only once the world's ZNetScene exists, but the settings are applied earlier than that, when the
        /// game registers its build tables: Jotunn returns nothing then, and portal_wood would be left with the
        /// game's own values until the next change in the Configuration Manager. So a vanilla portal is also looked for in
        /// the hammer's build tables, which hold the very same prefab.
        /// </summary>
        private static GameObject GetPortalPrefab(PortalDefinition d)
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab(d.PrefabName);
            if (prefab != null) { return prefab; }
            // Only a vanilla portal can be missing from Jotunn at this point; the new ones always are known to it.
            if (!d.IsVanilla) { return null; }

            if (VanillaPrefabs.TryGetValue(d.PrefabName, out prefab) && prefab != null) { return prefab; }

            // The hammer's build tables hold the very same prefab as the world will use; they exist as soon as the game has started.
            foreach (PieceTable table in Resources.FindObjectsOfTypeAll<PieceTable>())
            {
                if (table.m_pieces == null) { continue; }

                foreach (GameObject candidate in table.m_pieces)
                {
                    if (candidate != null && candidate.name == d.PrefabName)
                    {
                        VanillaPrefabs[d.PrefabName] = candidate;
                        return candidate;
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// Applies the config of one portal to its prefab: name, description, crafting station, build cost and whether it is enabled.
        /// An invalid station or cost leaves the previous one in place and logs why.
        /// </summary>
        private static void ApplyPiece(PortalDefinition d)
        {
            GameObject prefab = GetPortalPrefab(d);
            Piece piece = prefab != null ? prefab.GetComponent<Piece>() : null;
            if (piece == null)
            {
                Log.Warn($"Prefab '{d.PrefabName}' was not found; its settings were not applied.");
                return;
            }

            piece.m_name = d.NameToken;
            piece.m_description = BuildDescription(d);

            // Crafting station: none when the setting is empty (or "none").
            if (IsNone(d.Cfg.Workbench.Value))
            {
                piece.m_craftingStation = null;
            }
            else
            {
                GameObject stationPrefab = PrefabLookup.Find(d.Cfg.Workbench.Value);
                CraftingStation station = stationPrefab != null ? stationPrefab.GetComponent<CraftingStation>() : null;
                if (station != null)
                {
                    piece.m_craftingStation = station;
                }
                else
                {
                    Log.Warn($"[{d.Section}] Crafting Station '{d.Cfg.Workbench.Value}' is not a crafting station prefab; the previous one is kept.");
                }
            }

            // Build cost: an invalid value leaves the previous cost in place.
            List<CostEntry> cost = ParseCost(d.Cfg.BuildingCost.Value, d.Section);
            if (cost != null)
            {
                piece.m_resources = cost.Select(c => new Piece.Requirement
                {
                    m_resItem = c.Drop,
                    m_amount = c.Amount,
                    m_recover = c.Refund
                }).ToArray();
            }

            // A portal that has no usable cost yet must not be buildable for free.
            bool hasCost = piece.m_resources != null && piece.m_resources.Length > 0;
            piece.m_enabled = d.Cfg.Enabled.Value && (hasCost || cost != null);

            // Our rules decide who may pass, not the prefab's own "allow all items" flag (portal_stone).
            TeleportWorld teleport = prefab.GetComponent<TeleportWorld>();
            if (teleport != null && AllowAllItemsField != null)
            {
                AllowAllItemsField.SetValue(teleport, false);
            }
        }

        // The hammer lists pieces in table order. Put the portals in list order as one block, at the
        // spot the first of them already occupies (portal_wood's own place).
        // Where the portal block sits in each build menu, remembered for when every portal is disabled.
        private static readonly Dictionary<PieceTable, int> MenuPosition = new Dictionary<PieceTable, int>();

        /// <summary>
        /// Puts the enabled portals into every build menu as one block, in list order, at the place the portals already hold
        /// (portal_wood's own place). Disabled portals are taken out of the menu; the position is remembered for when all of them are disabled.
        /// </summary>
        private static void ReorderBuildMenu()
        {
            List<GameObject> all = new List<GameObject>();
            List<GameObject> enabled = new List<GameObject>();
            foreach (PortalDefinition d in Definitions)
            {
                GameObject prefab = GetPortalPrefab(d);
                if (prefab == null) { continue; }

                all.Add(prefab);
                if (d.Cfg.Enabled.Value) { enabled.Add(prefab); }
            }
            if (all.Count == 0) { return; }

            foreach (PieceTable table in Resources.FindObjectsOfTypeAll<PieceTable>())
            {
                if (table.m_pieces == null) { continue; }

                // The block goes where the first of the portals already is (portal_wood's own place).
                int position = table.m_pieces.FindIndex(piece => piece != null && all.Contains(piece));
                if (position >= 0) { MenuPosition[table] = position; }
                else if (!MenuPosition.TryGetValue(table, out position)) { continue; }

                // Every portal comes out of the menu; only the enabled ones go back, in list order.
                table.m_pieces.RemoveAll(piece => piece != null && all.Contains(piece));
                table.m_pieces.InsertRange(Math.Min(position, table.m_pieces.Count), enabled);
            }
        }

        // ---- Descriptions -----------------------------------------------------------------------

        // "$EPS_portal_description" + ($EPS_anything | $EPS_none | translated item names)
        // [+ newline + "$EPS_requires_keys" + translated key names]
        // Tokens are translated here and joined as plain text: the game's tokenizer does not split
        // tokens that touch each other, and the translations carry their own trailing spaces.
        private static string BuildDescription(PortalDefinition d)
        {
            StringBuilder text = new StringBuilder();
            // The description is built line by line: what the portal lets through, then the companions, then the keys it needs.
            text.Append(Localize("$EPS_portal_description"));

            if (d.Cfg.AllowEverything.Value)
            {
                text.Append(Localize("$EPS_anything"));
            }
            else
            {
                // The items of the list are named in the language of the game; no items means "nothing" (the game's own items still pass).
                List<string> items = ListUtil.Split(d.Cfg.AllowedItems.Value);
                text.Append(items.Count == 0 ? Localize("$EPS_none") : string.Join(", ", items.Select(ItemDisplayName)));
            }

            // Companions: only what is switched on for this portal is named.
            List<string> companions = new List<string>();
            if (d.Cfg.TeleportTamedAnimals.Value) { companions.Add(Localize("$EPS_companion_animals")); }
            if (d.Cfg.TeleportCarts.Value) { companions.Add(Localize("$EPS_companion_carts")); }
            if (companions.Count > 0)
            {
                text.Append('\n');
                text.Append(Localize("$EPS_companions"));
                text.Append(string.Join(", ", companions));
            }

            if (d.Cfg.RequireGlobalKeys.Value)
            {
                // Keys: shown only when the portal requires them, as the names of the bosses to defeat.
                List<string> keys = ListUtil.Split(d.Cfg.RequiredGlobalKeys.Value);
                if (keys.Count > 0)
                {
                    text.Append('\n');
                    text.Append(Localize("$EPS_requires_keys"));
                    text.Append(string.Join(", ", keys.Select(KeyDisplayName)));
                }
            }

            return text.ToString();
        }

        /// <summary>Translates a token with the game's localization; returns the token itself while the localization is not ready.</summary>
        private static string Localize(string token)
        {
            return Localization.instance != null ? Localization.instance.Localize(token) : token;
        }

        /// <summary>The translated name of an item by its id, or the id itself when no such item is found.</summary>
        private static string ItemDisplayName(string itemId)
        {
            GameObject prefab = PrefabLookup.Find(itemId);
            ItemDrop drop = prefab != null ? prefab.GetComponent<ItemDrop>() : null;
            string shared = drop != null ? drop.m_itemData.m_shared.m_name : null;
            return string.IsNullOrEmpty(shared) ? itemId : Localize(shared);
        }

        /// <summary>The text for a global key (the boss to defeat), or the raw key when this mod has no text for it.</summary>
        private static string KeyDisplayName(string key)
        {
            string translated = Localize("$EPS_key_" + key.ToLowerInvariant());
            // The game renders a missing translation as "[word]"; show the raw key instead.
            bool missing = translated.StartsWith("[") && translated.EndsWith("]");
            return missing ? key : translated;
        }

        // ---- Build cost parsing -----------------------------------------------------------------

        /// <summary>One row of a build cost after parsing: the item, how many, and whether it is given back when the portal is taken down.</summary>
        private sealed class CostEntry
        {
            public string Item;
            public int Amount;
            public bool Refund;
            public ItemDrop Drop;
        }

        /// <summary>True for an empty crafting station setting or the word "none": the portal needs no station.</summary>
        private static bool IsNone(string workbench)
        {
            return string.IsNullOrWhiteSpace(workbench) || workbench.Trim().Equals("none", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Parses "Item,amount,refund|Item,amount,refund". Returns null (and logs why) when the value is
        /// malformed or names an unknown item, so callers keep whatever cost was in place.
        /// </summary>
        private static List<CostEntry> ParseCost(string raw, string owner)
        {
            List<CostEntry> result = new List<CostEntry>();
            if (string.IsNullOrWhiteSpace(raw)) { return result; }

            // Every entry is "item,amount,refund"; one bad entry makes the whole cost invalid (null), so a half-correct cost is never applied.
            foreach (string part in raw.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] segments = part.Split(',');
                if (segments.Length != 3)
                {
                    Log.Warn($"[{owner}] Building Cost entry '{part}' is invalid. Format: resource_id,amount,refund eg: Wood,8,true");
                    return null;
                }

                string id = segments[0].Trim();
                if (id.Length == 0 || !int.TryParse(segments[1].Trim(), out int amount) || amount <= 0 ||
                    !bool.TryParse(segments[2].Trim(), out bool refund))
                {
                    Log.Warn($"[{owner}] Building Cost entry '{part}' is invalid. Format: resource_id,amount,refund eg: Wood,8,true");
                    return null;
                }

                // The id must be an item (a prefab with an ItemDrop), or the cost cannot be built.
                GameObject prefab = PrefabLookup.Find(id);
                ItemDrop drop = prefab != null ? prefab.GetComponent<ItemDrop>() : null;
                if (drop == null)
                {
                    Log.Error($"[{owner}] Building Cost item '{id}' does not exist; the cost was not applied.");
                    return null;
                }

                result.Add(new CostEntry { Item = prefab.name, Amount = amount, Refund = refund, Drop = drop });
            }

            return result;
        }
    }
}