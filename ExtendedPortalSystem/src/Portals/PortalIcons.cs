using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Build menu icons of the portals.
    ///
    /// At start-up a portal takes its icon from Assets\portal_NAME_icon.png, which is built into the DLL when the
    /// project is compiled. Nothing is made in the game by itself: a portal without such a file keeps the icon of
    /// portal_wood. The console command "EPS GenIcons" (see <see cref="PortalIconCommand"/>) takes new pictures
    /// of the portals, puts them into the build menu at once and saves them as PNG files, ready to be copied
    /// into the Assets folder.
    /// </summary>
    internal static class PortalIcons
    {
        // The portals that already have their built-in icon.
        private static readonly HashSet<string> Embedded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The folder next to the DLL where "EPS GenIcons" saves its PNG files.</summary>
        internal static string ExportFolder
        {
            get
            {
                string dll = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty;
                return Path.Combine(dll, "exported_icons");
            }
        }

        /// <summary>Puts the icons that are built into the DLL on their portals. Safe to call again.</summary>
        internal static void ApplyEmbedded()
        {
            foreach (PortalVisualSettings.Look look in PortalVisualSettings.Portals)
            {
                if (Embedded.Contains(look.PrefabName)) { continue; }

                // The icon built into the DLL, if there is one.
                byte[] data = PortalAssets.Read(look.PrefabName + "_icon.png");
                if (data == null) { continue; }

                Piece piece = GetPiece(look.PrefabName);
                if (piece == null) { continue; }

                try
                {
                    Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
                    if (!ImageIO.LoadImage(texture, data, false))
                    {
                        Log.Warn($"[{look.PrefabName}] {look.PrefabName}_icon.png could not be read as a PNG.");
                        continue;
                    }

                    texture.name = look.PrefabName + "_icon";
                    piece.m_icon = ToSprite(texture);
                    Embedded.Add(look.PrefabName);
                }
                catch (Exception e)
                {
                    Log.Warn($"[{look.PrefabName}] Could not use the built-in icon: {e.Message}");
                }
            }
        }

        /// <summary>
        /// Takes new pictures of the portals and puts them into the build menu. Returns one line per portal for the console.
        /// </summary>
        /// <param name="portals">Prefab names; empty means every portal that has a look of its own.</param>
        internal static List<string> Generate(ICollection<string> portals, Quaternion rotation, ICollection<string> excluded)
        {
            List<string> report = new List<string>();
            bool changed = false;

            foreach (PortalVisualSettings.Look look in PortalVisualSettings.Portals)
            {
                // Without names on the command line: every portal that no longer looks like the vanilla one.
                bool wanted = portals.Count > 0 ? portals.Contains(look.PrefabName) : PortalVisuals.HasOwnLook(look.PrefabName);
                if (!wanted) { continue; }

                Piece piece = GetPiece(look.PrefabName);
                if (piece == null)
                {
                    report.Add($"{look.PrefabName}: the portal does not exist in this game.");
                    continue;
                }

                try
                {
                    // Take the picture, put it into the build menu at once, and save it as a file that can be built in.
                    Texture2D picture = PortalIconRenderer.Render(piece.gameObject, rotation, excluded);
                    picture.name = look.PrefabName + "_icon";
                    piece.m_icon = ToSprite(picture);
                    changed = true;

                    Directory.CreateDirectory(ExportFolder);
                    string path = Path.Combine(ExportFolder, look.PrefabName + "_icon.png");
                    File.WriteAllBytes(path, ImageIO.EncodeToPNG(picture));
                    report.Add($"{look.PrefabName}: {path}");
                }
                catch (Exception e)
                {
                    Log.Error($"[{look.PrefabName}] The icon could not be made: {e}");
                    report.Add($"{look.PrefabName}: failed ({e.Message}), see the log.");
                }
            }

            // The build menu is redrawn so that it shows the new icons.
            if (changed && Player.m_localPlayer != null) { Player.m_localPlayer.UpdateAvailablePiecesList(); }
            return report;
        }

        /// <summary>The Piece of a portal by prefab name, also for the vanilla Wood Portal before the world exists.</summary>
        private static Piece GetPiece(string prefabName)
        {
            GameObject prefab = PortalManager.FindPrefab(prefabName);
            return prefab != null ? prefab.GetComponent<Piece>() : null;
        }

        /// <summary>A sprite that shows the whole texture, with its pivot in the middle.</summary>
        private static Sprite ToSprite(Texture2D texture)
        {
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        }
    }
}
