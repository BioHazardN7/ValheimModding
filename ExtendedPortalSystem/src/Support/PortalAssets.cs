using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// The PNG files of the project's Assets folder. They are built into the DLL when the project is compiled
    /// (see the EmbeddedResource item in the .csproj), so the mod is one file and needs nothing next to it.
    /// </summary>
    internal static class PortalAssets
    {
        // The DLL itself, where the built-in files are.
        private static readonly Assembly Self = typeof(PortalAssets).Assembly;

        /// <summary>The full name of the built-in resource for a file of the Assets folder (letter case ignored), or null.</summary>
        private static string Find(string fileName)
        {
            string wanted = "Assets." + fileName;
            foreach (string name in Self.GetManifestResourceNames())
            {
                if (string.Equals(name, wanted, StringComparison.OrdinalIgnoreCase)) { return name; }
            }
            return null;
        }

        /// <summary>The names of all the files of the Assets folder that are built into the DLL (like "BG_Meadows_0.jpg").</summary>
        internal static IEnumerable<string> Files()
        {
            const string prefix = "Assets.";
            foreach (string name in Self.GetManifestResourceNames())
            {
                if (name.StartsWith(prefix, StringComparison.Ordinal)) { yield return name.Substring(prefix.Length); }
            }
        }

        /// <summary>Whether this file of the Assets folder is built into the DLL.</summary>
        internal static bool Has(string fileName)
        {
            return Find(fileName) != null;
        }

        /// <summary>The bytes of an embedded file, or null if it is not there.</summary>
        internal static byte[] Read(string fileName)
        {
            string name = Find(fileName);
            if (name == null) { return null; }

            using (Stream stream = Self.GetManifestResourceStream(name))
            using (MemoryStream memory = new MemoryStream())
            {
                stream.CopyTo(memory);
                return memory.ToArray();
            }
        }
    }
}
