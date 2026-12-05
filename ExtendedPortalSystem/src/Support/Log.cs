using BepInEx.Logging;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Thin wrapper over the plugin's log source. Falls back to the Unity log if it is used before
    /// <see cref="Initialize"/> runs, so early diagnostics are never lost to a null reference.
    /// </summary>
    internal static class Log
    {
        // The BepInEx log source of the plugin (null before Initialize).
        private static ManualLogSource _source;

        /// <summary>Gives the log the BepInEx source of the plugin; until then messages go to the Unity log.</summary>
        internal static void Initialize(ManualLogSource source)
        {
            _source = source;
        }

        // The config is bound before anything is logged; until then, Info.
        private static LogVerbosity Verbosity => GeneralSettings.LogLevel != null ? GeneralSettings.LogLevel.Value : LogVerbosity.Info;

        /// <summary>Detail for finding problems; shown only when LogLevel is Debug.</summary>
        public static void Debug(string message)
        {
            // BepInEx hides its own Debug level by default, so these go out as Info with a marker.
            if (Verbosity >= LogVerbosity.Debug) { Write(LogLevel.Info, "[DEBUG] " + message); }
        }

        /// <summary>Normal information; shown when LogLevel is Info or Debug.</summary>
        public static void Info(string message)
        {
            if (Verbosity >= LogVerbosity.Info) { Write(LogLevel.Info, message); }
        }

        /// <summary>Something is wrong but the mod goes on; shown unless LogLevel is Error.</summary>
        public static void Warn(string message)
        {
            if (Verbosity >= LogVerbosity.Warning) { Write(LogLevel.Warning, message); }
        }

        public static void Error(string message) { Write(LogLevel.Error, message); }


        /// <summary>Writes a message to the BepInEx log (or the Unity log if the plugin has not set the log up yet).</summary>
        private static void Write(LogLevel level, string message)
        {
            if (_source == null)
            {
                UnityEngine.Debug.Log($"[ExtendedPortalSystem][{level}] {message}");
                return;
            }
            _source.Log(level, message);
        }
    }
}