using BepInEx.Configuration;
using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Picks up edits made to the .cfg file by hand while the game runs. The file watcher only notes
    /// that something happened; the work is done later on the main thread, and only when the text of
    /// the file really differs from what was last read (the mod's own saves change the file too).
    /// A player connected to someone else's server keeps the server's values and is left alone.
    /// </summary>
    internal sealed class ConfigWatcher : IDisposable
    {
        // The config, the path of its file, and the file system watcher that reports changes of that file.
        private readonly ConfigFile _config;
        private readonly string _path;
        private readonly FileSystemWatcher _watcher;

        private string _lastDigest;
        private volatile bool _touched;
        private long _quietSince; // UTC ticks of the last event

        internal ConfigWatcher(ConfigFile config)
        {
            _config = config;
            _path = config.ConfigFilePath;
            _lastDigest = DigestOfFile();

            _watcher = new FileSystemWatcher(Path.GetDirectoryName(_path), Path.GetFileName(_path))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
                EnableRaisingEvents = true
            };
            _watcher.Changed += OnEvent;
            _watcher.Created += OnEvent;
            _watcher.Renamed += OnEvent;
        }

        /// <summary>Called by the file watcher (on another thread) for every change of the config file: only notes that there was one and when.</summary>
        private void OnEvent(object sender, FileSystemEventArgs e)
        {
            _quietSince = DateTime.UtcNow.Ticks;
            _touched = true;
        }

        /// <summary>Called every frame by the plugin.</summary>
        internal void Tick()
        {
            if (!_touched) { return; }

            // Editors save in several steps: wait until the file has been quiet for a moment.
            if (DateTime.UtcNow.Ticks - _quietSince < TimeSpan.FromMilliseconds(700).Ticks) { return; }
            _touched = false;

            if (ZNet.instance != null && !ZNet.instance.IsServer()) { return; }

            string digest = DigestOfFile();
            if (digest == null || digest == _lastDigest) { return; }

            _lastDigest = digest;
            Log.Debug("The config file was edited; reloading it.");
            _config.Reload();
        }

        /// <summary>A fingerprint (MD5) of the config file as it is now, or null if the file is busy; two equal fingerprints mean nothing was edited.</summary>
        private string DigestOfFile()
        {
            try
            {
                using (MD5 md5 = MD5.Create())
                using (FileStream stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    return Convert.ToBase64String(md5.ComputeHash(stream));
                }
            }
            catch (IOException) { return null; }
        }

        /// <summary>Stops watching the file.</summary>
        public void Dispose()
        {
            _watcher.Dispose();
        }
    }
}
