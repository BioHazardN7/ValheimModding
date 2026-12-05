using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Every portal of the world has a marker on the map: the game's own portal icon, tinted with the
    /// portal's "Portal Colour". The markers are drawn from the portal list (see <see cref="PortalDirectory"/>),
    /// so a built portal gets one, a destroyed portal loses it, a renamed portal is relabelled, and
    /// nothing is stored in the saved map. A marker can not be removed or crossed out by hand.
    /// Works in every operating mode.
    /// </summary>
    internal static class PortalMarkers
    {
        // The markers on the map and the portal each one stands for; MarkerAt finds a marker by the position of its portal.
        private static readonly Dictionary<Minimap.PinData, PortalRecord> Markers = new Dictionary<Minimap.PinData, PortalRecord>();
        private static readonly Dictionary<string, Minimap.PinData> MarkerAt = new Dictionary<string, Minimap.PinData>();

        // Whether the map exists and the markers may be put on it.
        private static bool _ready;
        // True while the mod itself removes a marker; the removal patch lets only that through.
        private static bool _removingOurs;

        // The map's own method that returns the sprite of a pin type (if this game version has it).
        private static readonly MethodInfo GetSpriteMethod =
            AccessTools.Method(typeof(Minimap), "GetSprite", new[] { typeof(Minimap.PinType) });

        private static Sprite _originalIcon;           // the game's own portal icon, taken before any mod can change it
        private static int _ownIndex = -1;             // position of the markers' pin type in Minimap.m_icons (SpriteData is a struct)

        // The map's flag "redraw the pins", set to ask for a redraw.
        private static readonly FieldInfo RedrawFlag = AccessTools.Field(typeof(Minimap), "m_pinUpdateRequired");

        /// <summary>The map pin type of the markers. It has no filter button, so nobody can switch it off.</summary>
        internal static int PinType { get; private set; }

        /// <summary>A pin type that is never drawn, for pins that must be out of sight for a while.</summary>
        internal static int HiddenPinType { get; private set; }

        internal static IEnumerable<Minimap.PinData> All => Markers.Keys;

        internal static bool IsMarker(Minimap.PinData pin) => pin != null && Markers.ContainsKey(pin);

        // ---- Colour -----------------------------------------------------------------------------------

        /// <summary>The colour set for a portal in the config ("Portal Colour"); white for portals of other mods.</summary>
        internal static Color ColourOf(PortalRecord portal)
        {
            PortalDefinition definition = PortalManager.FindByHash(portal.PrefabHash);
            return definition != null && ColorUtil.TryParse(definition.Cfg.Colour.Value, out Color colour) ? colour : Color.white;
        }

        // ---- Keeping the markers in line with the portal list -----------------------------------------------

        /// <summary>
        /// Brings the markers on the map in line with the portal list: new portals get a marker, renamed ones are drawn again under the new name,
        /// portals that are gone lose theirs.
        /// </summary>
        internal static void Sync()
        {
            if (!_ready || Minimap.instance == null) { return; }

            // The portals that exist now; a marker whose portal is not among them is removed below.
            HashSet<string> current = new HashSet<string>();
            foreach (PortalRecord record in PortalDirectory.Records)
            {
                string key = KeyOf(record);
                current.Add(key);

                if (MarkerAt.TryGetValue(key, out Minimap.PinData existing))
                {
                    // Same portal, same name: only the record the marker stands for is refreshed.
                    if (existing.m_name == record.Name) { Markers[existing] = record; continue; }
                    Remove(key); // renamed: drawn again under the new name
                }
                Add(key, record);
            }

            foreach (string gone in MarkerAt.Keys.Where(k => !current.Contains(k)).ToList()) { Remove(gone); }
        }

        /// <summary>The identity of a marker: the position of its portal, rounded to a tenth of a metre.</summary>
        private static string KeyOf(PortalRecord record) =>
            $"{record.Position.x:0.0}|{record.Position.y:0.0}|{record.Position.z:0.0}";

        /// <summary>Puts a marker for the portal on the map.</summary>
        private static void Add(string key, PortalRecord record)
        {
            // Not saved with the map: the marker lasts as long as the portal does.
            Minimap.PinData pin = Minimap.instance.AddPin(record.Position, (Minimap.PinType)PinType, record.Name, false, false);
            Markers[pin] = record;
            MarkerAt[key] = pin;
        }

        /// <summary>Takes a marker off the map. The flag tells the removal patch that this is the mod itself, which is the only one allowed to do it.</summary>
        private static void Remove(string key)
        {
            if (!MarkerAt.TryGetValue(key, out Minimap.PinData pin)) { return; }

            MarkerAt.Remove(key);
            Markers.Remove(pin);
            Scales.Remove(pin);

            _removingOurs = true;
            try { Minimap.instance.RemovePin(pin); }
            finally { _removingOurs = false; }
        }

        // ---- Hooks ---------------------------------------------------------------------------------------

        /// <summary>A new map: the pin types are added to it and the markers drawn.</summary>
        internal static void OnMapCreated(Minimap map)
        {
            int first = map.m_visibleIconTypes.Length;
            bool[] visible = new bool[first + 2];
            Array.Copy(map.m_visibleIconTypes, visible, first);

            // The game's hand-placed portal icon (Icon4), or whatever another mod has made of it.
            if (_originalIcon == null) { _originalIcon = FindIcon(map); }
            Sprite icon = ChooseIcon(map, out float _);

            PinType = first;
            HiddenPinType = first + 1;
            visible[PinType] = true;
            visible[HiddenPinType] = false;
            _ownIndex = map.m_icons.Count;
            map.m_icons.Add(new Minimap.SpriteData { m_name = (Minimap.PinType)PinType, m_icon = icon });
            map.m_visibleIconTypes = visible;

            Markers.Clear();
            MarkerAt.Clear();
            Scales.Clear();
            _ready = true;
            Sync();
        }

        /// <summary>The icon list entry of Icon4, as it is right now.</summary>
        private static Sprite FindIcon(Minimap map)
        {
            Sprite icon = map.m_icons.Count > 0 ? map.m_icons[0].m_icon : null;
            foreach (Minimap.SpriteData candidate in map.m_icons)
            {
                if (candidate.m_name == Minimap.PinType.Icon4) { icon = candidate.m_icon; break; }
            }
            return icon;
        }

        // AutoMapPins replaces the picture and size of map pins of the game's own types (Icon0..Icon4...)
        // pin by pin while the map is redrawn, so the list of icons never changes. Its replacement is
        // asked for directly, through reflection: nothing in this mod depends on AutoMapPins being there.
        private static MethodInfo _replacementLookup;
        // Whether AutoMapPins has been looked for already (it is looked for once).
        private static bool _replacementLookupSearched;

        /// <summary>
        /// Asks the AutoMapPins mod, by reflection, for the picture it puts in place of the game's portal icon (and its size factor).
        /// False when that mod is not there or is a version that cannot be asked, so nothing here depends on it.
        /// </summary>
        private static bool TryGetReplacedIcon(out Sprite icon, out float scale)
        {
            icon = null;
            scale = 1f;

            // AutoMapPins is looked for once, among the loaded assemblies, by name; the mod works without it.
            if (!_replacementLookupSearched)
            {
                _replacementLookupSearched = true;
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (assembly.GetName().Name != "AutoMapPins") { continue; }

                    Type assets = assembly.GetType("AutoMapPins.Icons.Assets", false);
                    _replacementLookup = assets?.GetMethod("TryGetVanillaMapOverride",
                        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    break;
                }
            }
            // AutoMapPins is not there (or is a version without this method): the game's own icon stays.
            if (_replacementLookup == null) { return false; }

            try
            {
                // Icon4 is the pin type of the hand-placed portal icon; the method returns the replacement picture and its size through out arguments.
                object[] arguments = { Minimap.PinType.Icon4, null, 1f };
                if (!(_replacementLookup.Invoke(null, arguments) is bool found) || !found) { return false; }

                icon = arguments[1] as Sprite;
                scale = arguments[2] is float size ? size : 1f;
                return icon != null;
            }
            catch (Exception)
            {
                _replacementLookup = null; // a different version of that mod: stop asking
                return false;
            }
        }

        /// <summary>
        /// The icon (and its size factor) the markers should use. With "Use Replaced Portal Map Icon" on
        /// it is the picture that another mod has put in place of Icon4; off, or when nothing replaces
        /// it, the game's own icon.
        /// </summary>
        private static Sprite ChooseIcon(Minimap map, out float scale)
        {
            scale = 1f;
            if (!GeneralSettings.UseReplacedPortalIcon.Value && _originalIcon != null) { return _originalIcon; }

            if (TryGetReplacedIcon(out Sprite replaced, out scale)) { return replaced; }
            scale = 1f;

            Sprite current = null;
            if (GetSpriteMethod != null)
            {
                try { current = GetSpriteMethod.Invoke(map, new object[] { Minimap.PinType.Icon4 }) as Sprite; }
                catch (Exception) { current = null; }
            }
            return current ?? FindIcon(map) ?? _originalIcon;
        }

        // ---- Marker size (the replacement picture may come with its own size) -----------------------------

        /// <summary>The size a marker had before it was scaled, so that it can be scaled again from the original.</summary>
        private sealed class ScaleState
        {
            public RectTransform Element;
            public Vector3 Original;
        }

        // The original size of every marker whose size has been changed.
        private static readonly Dictionary<Minimap.PinData, ScaleState> Scales = new Dictionary<Minimap.PinData, ScaleState>();

        /// <summary>Sets the size of a marker's picture to the original size times the factor.</summary>
        private static void ApplyScale(Minimap.PinData pin, float scale)
        {
            RectTransform element = pin.m_uiElement;
            if (element == null) { Scales.Remove(pin); return; }

            if (!Scales.TryGetValue(pin, out ScaleState state) || state.Element != element)
            {
                if (Mathf.Approximately(scale, 1f)) { Scales.Remove(pin); return; }
                Scales[pin] = state = new ScaleState { Element = element, Original = element.localScale };
            }
            element.localScale = state.Original * scale;
        }

        /// <summary>Remembers the game's own portal icon, before any other mod replaces it.</summary>
        internal static void RememberOriginalIcon(Minimap map)
        {
            if (map.m_icons != null && map.m_icons.Count > 0) { _originalIcon = FindIcon(map); }
        }

        internal static bool IsBeingRemovedByUs => _removingOurs;

        /// <summary>After each redraw: markers are tinted, never crossed out, and their pin type stays switched on.</summary>
        internal static void AfterRedraw()
        {
            if (Minimap.instance == null) { return; }

            bool[] visible = Minimap.instance.m_visibleIconTypes;
            if (PinType < visible.Length) { visible[PinType] = true; }

            // The picture may have been replaced by another mod since the markers were made.
            Sprite icon = ChooseIcon(Minimap.instance, out float scale);
            List<Minimap.SpriteData> icons = Minimap.instance.m_icons;
            if (icon != null && _ownIndex >= 0 && _ownIndex < icons.Count && icons[_ownIndex].m_name == (Minimap.PinType)PinType)
            {
                Minimap.SpriteData entry = icons[_ownIndex];
                entry.m_icon = icon;
                icons[_ownIndex] = entry;
            }

            foreach (KeyValuePair<Minimap.PinData, PortalRecord> marker in Markers)
            {
                marker.Key.m_checked = false;
                if (marker.Key.m_iconElement == null) { Scales.Remove(marker.Key); continue; }

                marker.Key.m_iconElement.color = ColourOf(marker.Value);
                if (icon != null && marker.Key.m_iconElement.sprite != icon) { marker.Key.m_iconElement.sprite = icon; }
                ApplyScale(marker.Key, scale);
            }
        }

        /// <summary>Asks the map to redraw its pins at the next chance (for a change of colour or of the icon setting).</summary>
        internal static void RequestRedraw()
        {
            if (Minimap.instance != null && RedrawFlag != null) { RedrawFlag.SetValue(Minimap.instance, true); }
        }
    }

    /// <summary>The map is created: the markers are put on it.</summary>
    [HarmonyPatch(typeof(Minimap), nameof(Minimap.Start))]
    internal static class MarkersMapCreatedPatch
    {
        // Before any other mod's patch of Start: the game's original portal icon is remembered here.
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        private static void Prefix(Minimap __instance) => PortalMarkers.RememberOriginalIcon(__instance);

        [HarmonyPostfix]
        private static void Postfix(Minimap __instance) => PortalMarkers.OnMapCreated(__instance);
    }

    /// <summary>The map pins are redrawn.</summary>
    [HarmonyPatch]
    internal static class MarkersRedrawPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() => Patching.Overloads(typeof(Minimap), "UpdatePins");

        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix() => PortalMarkers.AfterRedraw();
    }

    /// <summary>Nobody but the mod removes a marker.</summary>
    [HarmonyPatch]
    internal static class MarkersRemovalPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() => Patching.Overloads(typeof(Minimap), "RemovePin");

        /// <summary>Stops the removal of a marker by anybody but the mod: players cannot take portal markers off the map.</summary>
        [HarmonyPrefix]
        private static bool Prefix(object[] __args)
        {
            if (PortalMarkers.IsBeingRemovedByUs || __args == null) { return true; }

            foreach (object argument in __args)
            {
                if (argument is Minimap.PinData pin && PortalMarkers.IsMarker(pin)) { return false; }
            }
            return true;
        }
    }
}
