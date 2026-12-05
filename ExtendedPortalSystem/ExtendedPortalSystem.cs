using BepInEx;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;
using System;
using System.IO;
using System.Reflection;

namespace ExtendedPortalSystem
{
    [BepInPlugin(PluginId, DisplayName, Version)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    // Other mods that take over how portals are paired or who may pass; running together they would fight over the same portals.
    [BepInIncompatibility("randyknapp.mods.advancedportals")]
    [BepInIncompatibility("yay.spikehimself.xportal")]
    [BepInIncompatibility("org.bepinex.plugins.targetportal")]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Patch)]
    public class ExtendedPortalSystemPlugin : BaseUnityPlugin
    {
        /// <summary>The plugin GUID. BepInEx names the config file after it: BioHazardN7.ExtendedPortalSystem.cfg.</summary>
        public const string PluginId = "BioHazardN7.ExtendedPortalSystem";
        /// <summary>The name of the translation files: ExtendedPortalSystem.&lt;Language&gt;.json.</summary>
        public const string ModName = "ExtendedPortalSystem";
        // Shown in the BepInEx log and by mod managers.
        public const string DisplayName = "Extended Portal System";
        public const string Author = "BioHazardN7";
        // Keep equal to <Version> in the .csproj; the game compares it between the server and the clients.
        public const string Version = "1.0.0";

        internal static ExtendedPortalSystemPlugin Instance { get; private set; }

        private Harmony _harmony;
        private ConfigWatcher _configWatcher;

        /// <summary>
        /// Start-up: the log, the config, the translations, the hooks that create the portals once the game's prefabs are ready,
        /// the console command and the Harmony patches.
        /// </summary>
        private void Awake()
        {
            Instance = this;
            Log.Initialize(Logger);

            // The config first, so the log level is known before anything else is logged.
            Config.SaveOnConfigSet = false;
            PortalManager.Initialize(Config);
            Config.SaveOnConfigSet = true;
            Config.Save();

            // The translations built into the DLL; ExtendedPortalSystem.<Language>.json next to this DLL overrides them.
            LocalizationLoader.Load(Path.GetDirectoryName(Info.Location), ModName);

            PrefabManager.OnVanillaPrefabsAvailable += PortalManager.CreateCustomPortals;
            PieceManager.OnPiecesRegistered += PortalManager.OnPiecesRegistered;
            PortalDirectory.Changed += PortalMarkers.Sync;

            // Console command "EPS GenIcons": new build menu icons of the portals.
            PortalIconCommand.Register();

            _harmony = new Harmony(PluginId);
            ApplyPatches();

            _configWatcher = new ConfigWatcher(Config);
        }

        /// <summary>Once per frame: delayed jobs, the config file watcher, the list window, the map mode, the diagnostics and the loading screen.</summary>
        private void Update()
        {
            Deferred.Tick();
            _configWatcher?.Tick();
            ListWindow.Instance.Tick();
            MapMode.Tick();
            TeleportDiagnostics.Tick();
            PortalLoadingScreen.Tick();
        }

        /// <summary>Saves the config and stops watching the config file.</summary>
        private void OnDestroy()
        {
            _configWatcher?.Dispose();
            Config.Save();
        }

        // One patch class at a time, so a game update that breaks one patch is named in the log and
        // does not take the rest down with it.
        private void ApplyPatches()
        {
            int failed = 0;
            foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
            {
                // Every class marked [HarmonyPatch] of this DLL is a patch. They are applied one by one, so a failing one does not stop the rest.
                if (type.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0) { continue; }

                try
                {
                    _harmony.CreateClassProcessor(type).Patch();
                    Log.Debug($"Patched {type.Name}");
                }
                catch (Exception e)
                {
                    failed++;
                    Log.Error($"Patch {type.Name} failed and is NOT active: {e}");
                }
            }

            Log.Info(failed == 0 ? "All patches applied." : $"{failed} patch(es) failed, see the errors above.");
        }
    }
}
