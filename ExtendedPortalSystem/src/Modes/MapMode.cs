using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// "TargetPortal" operating mode: walking into a portal opens the map with the portals marked on it,
    /// and a click on one of them sends the player there. The rules of the portal that was entered are
    /// checked when the map opens and once more at the click.
    /// </summary>
    internal static class MapMode
    {
        // How far from the portal the player may walk before the choice is given up.
        private const float LeaveDistance = 6f;

        // The portal the player walked into, and where it stands; the choice is cancelled when the player walks away from it.
        private static PortalDefinition _source;
        private static Vector3 _origin;
        // Which pin types were switched on before the others were hidden, to put them back.
        private static bool[] _filtersBefore;

        // AutoMapPins pins moved to a pin type that is never drawn, with the type they had.
        private static readonly List<KeyValuePair<Minimap.PinData, Minimap.PinType>> ParkedPins =
            new List<KeyValuePair<Minimap.PinData, Minimap.PinType>>();

        // Whether the operating mode is TargetPortal (the destination is chosen on the map).
        internal static bool Active => GeneralSettings.Mode.Value == TravelMode.TargetPortal;

        /// <summary>True while the player is choosing a destination on the map.</summary>
        internal static bool Choosing { get; private set; }

        // ---- Opening and closing ----------------------------------------------------------------------

        /// <summary>Opens the large map on the portal the player walked into and starts the choice of the destination. The map is shown even to a player who plays without one.</summary>
        internal static void Open(PortalDefinition source, Vector3 portalPosition)
        {
            Minimap map = Minimap.instance;
            if (map == null) { return; }

            // The map is shown even to a player who plays without one, for this purpose only.
            bool noMap = Game.m_noMap;
            Game.m_noMap = false;
            map.ShowPointOnMap(portalPosition);
            Game.m_noMap = noMap;

            _source = source;
            _origin = portalPosition;
            Choosing = true;

            PortalMarkers.Sync();
            if (InventoryGui.IsVisible()) { InventoryGui.instance.Hide(); }
            if (GeneralSettings.HideMapPins.Value == OnOff.On) { HideOtherPins(); }
        }

        /// <summary>Ends the choice of a destination and shows the other map pins again.</summary>
        internal static void Close()
        {
            if (!Choosing) { return; }

            Choosing = false;
            _source = null;
            ShowOtherPins();
        }

        /// <summary>Called every frame by the plugin: the choice ends when the map closes or the player walks away.</summary>
        internal static void Tick()
        {
            if (!Choosing) { return; }

            Player player = Player.m_localPlayer;
            if (player == null || !Minimap.IsOpen() || (player.transform.position - _origin).sqrMagnitude > LeaveDistance * LeaveDistance)
            {
                if (Minimap.instance != null && Minimap.IsOpen()) { Minimap.instance.SetMapMode(Minimap.MapMode.Small); }
                Close();
            }
        }

        // ---- The click ------------------------------------------------------------------------------------

        /// <summary>
        /// A click on the map while choosing: the portal nearest to the click, within the radius the game uses for picking pins, is the destination.
        /// The rules are checked once more (the inventory may have changed while the map was open), then the journey starts.
        /// </summary>
        internal static void OnMapClick()
        {
            Minimap map = Minimap.instance;
            Player player = Player.m_localPlayer;
            if (map == null || player == null) { return; }

            // The radius the game itself uses for picking a pin on the large map.
            float radius = map.m_removeRadius * map.m_largeZoom * 2f;
            PortalRecord destination = PortalDirectory.Nearest(map.ScreenToWorldPoint(Input.mousePosition), radius);
            if (destination == null) { return; }

            // The inventory may have changed while the map was open.
            if (!PortalAccessCheck.Check(_source, player) || !PortalCompanions.Begin(_source, player)) { return; }

            map.SetMapMode(Minimap.MapMode.Small);
            Close();
            PortalTravel.Go(player, destination);
        }

        // ---- Hiding the other pins while choosing ---------------------------------------------------------------

        /// <summary>Hides the other pins while the destination is chosen: their types are switched off, and the pins of AutoMapPins, which ignore those switches, are parked.</summary>
        private static void HideOtherPins()
        {
            Minimap map = Minimap.instance;

            // The pin types are switched off, except the portal markers and the player's own mark.
            _filtersBefore = (bool[])map.m_visibleIconTypes.Clone();
            for (int i = 0; i < map.m_visibleIconTypes.Length; i++)
            {
                if (i != PortalMarkers.PinType && i != (int)Minimap.PinType.Player) { map.m_visibleIconTypes[i] = false; }
            }

            // Pins of the AutoMapPins mod ignore those switches: they are moved to a type that is never drawn.
            foreach (Minimap.PinData pin in map.m_pins)
            {
                if (pin.GetType().FullName != "AutoMapPins.Model.MapPin") { continue; }

                ParkedPins.Add(new KeyValuePair<Minimap.PinData, Minimap.PinType>(pin, pin.m_type));
                pin.m_type = (Minimap.PinType)PortalMarkers.HiddenPinType;
            }
            PortalMarkers.RequestRedraw();
        }

        /// <summary>Puts the pin types back as they were and gives the parked pins their own type again.</summary>
        private static void ShowOtherPins()
        {
            Minimap map = Minimap.instance;

            if (_filtersBefore != null && map != null && _filtersBefore.Length == map.m_visibleIconTypes.Length)
            {
                Array.Copy(_filtersBefore, map.m_visibleIconTypes, _filtersBefore.Length);
            }
            _filtersBefore = null;

            foreach (KeyValuePair<Minimap.PinData, Minimap.PinType> parked in ParkedPins) { parked.Key.m_type = parked.Value; }
            ParkedPins.Clear();
            PortalMarkers.RequestRedraw();
        }

        // The saved map must never contain the temporary pin type: the real types are back during a save.
        /// <summary>Gives the parked pins their real type for the moment of a save, so that the temporary type never reaches the saved map.</summary>
        internal static void BeforeMapSave()
        {
            foreach (KeyValuePair<Minimap.PinData, Minimap.PinType> parked in ParkedPins) { parked.Key.m_type = parked.Value; }
        }

        /// <summary>Parks the pins again after the save.</summary>
        internal static void AfterMapSave()
        {
            foreach (KeyValuePair<Minimap.PinData, Minimap.PinType> parked in ParkedPins)
            {
                parked.Key.m_type = (Minimap.PinType)PortalMarkers.HiddenPinType;
            }
        }
    }

    /// <summary>Walking into a portal opens the map instead of making a journey.</summary>
    [HarmonyPatch(typeof(TeleportWorldTrigger), nameof(TeleportWorldTrigger.OnTriggerEnter))]
    internal static class MapEntryPatch
    {
        /// <summary>A player enters a portal: in this mode the rules are checked and the map opens; nobody else (other players, creatures) triggers anything.</summary>
        [HarmonyPrefix]
        private static bool Prefix(TeleportWorldTrigger __instance, object[] __args)
        {
            if (!MapMode.Active) { return true; }

            PortalDefinition portal = PortalManager.Find(__instance.m_teleportWorld);
            if (portal == null) { return true; }

            Collider collider = __args != null && __args.Length > 0 ? __args[0] as Collider : null;
            if (collider == null || collider.GetComponent<Player>() != Player.m_localPlayer) { return false; }

            if (PortalAccessCheck.Check(portal, Player.m_localPlayer))
            {
                PortalLoadingScreen.Entered(portal, Player.m_localPlayer);
                MapMode.Open(portal, __instance.transform.position);
            }
            return false;
        }
    }

    /// <summary>A click on the large map picks a portal while the player is choosing.</summary>
    [HarmonyPatch(typeof(Minimap), nameof(Minimap.OnMapLeftClick))]
    internal static class MapClickPatch
    {
        /// <summary>A click on the map (not on a pin) while a destination is being chosen is the choice itself, and the game's own handling is skipped.</summary>
        [HarmonyPrefix]
        private static bool Prefix()
        {
            if (!MapMode.Choosing) { return true; }

            MapMode.OnMapClick();
            return false;
        }
    }

    /// <summary>The map's other clicks (adding, removing and crossing out pins) do nothing while choosing.</summary>
    [HarmonyPatch]
    internal static class MapOtherClicksPatch
    {
        // The map methods for double click, middle click and removing the pin under the pointer (every overload).
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (string name in new[] { "OnMapDblClick", "OnMapMiddleClick", "RemovePinUnderPointer" })
            {
                foreach (MethodBase method in Patching.Overloads(typeof(Minimap), name)) { yield return method; }
            }
        }

        [HarmonyPrefix]
        private static bool Prefix() => !MapMode.Choosing;
    }

    /// <summary>While pins are moved out of sight, the map is not saved with their temporary type.</summary>
    [HarmonyPatch]
    internal static class MapSaveGuardPatch
    {
        // The methods that save the map data or read it for saving (every overload): the parked pins must have their real type then.
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (string name in new[] { "SaveMapData", "GetMapData" })
            {
                foreach (MethodBase method in Patching.Overloads(typeof(Minimap), name)) { yield return method; }
            }
        }

        // Before a save of the map: the real pin types are put back.
        [HarmonyPrefix]
        private static void Prefix() => MapMode.BeforeMapSave();

        [HarmonyFinalizer]
        private static void Finalizer() => MapMode.AfterMapSave();
    }
}
