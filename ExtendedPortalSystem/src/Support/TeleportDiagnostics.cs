using System;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// A tool for finding out what the game shows while you travel (the loading screen with the portal effect).
    /// Switch it on with the console command "EPS TeleportLog on" and go through a portal: the BepInEx log then gets
    /// a few reports (at the start of the teleport and a little later, while the loading screen is up). Each report lists:
    ///   - the fields of the game's Hud object that look related (names containing load, teleport, black, screen, fade, ...)
    ///     with the object they point to, whether it is active, its alpha, its picture;
    ///   - every UI picture that is visible at that moment and is either large (half the screen or more) or has a
    ///     telling name: the path in the hierarchy, the sprite or texture name, the size, the alpha, the colour, the material;
    ///   - the particle systems that are playing and have a telling name.
    /// The reports are written at Warning level, so they show with the default LogLevel.
    /// </summary>
    internal static class TeleportDiagnostics
    {
        // Switched by the console command "EPS TeleportLog".
        internal static bool Enabled;

        // Names that make an object worth writing down.
        private static readonly Regex Interesting =
            new Regex("teleport|portal|load|swirl|suck|vortex|black|fade|screen", RegexOptions.IgnoreCase);

        // Seconds after the start of the teleport when a report is made.
        private static readonly float[] ReportTimes = { 0.3f, 1.5f, 4f, 9f };
        // The most lines written for one part of a report.
        private const int MaxLines = 60;

        // The state of the teleport being watched: whether it was going on, when it started, and which report is next.
        private static bool _wasTeleporting;
        private static float _started;
        private static int _next;

        /// <summary>Called every frame from the plugin's Update.</summary>
        internal static void Tick()
        {
            if (!Enabled) { return; }

            Player player = Player.m_localPlayer;
            bool teleporting = player != null && player.IsTeleporting();

            // The teleport has just started: the clock starts.
            if (teleporting && !_wasTeleporting)
            {
                _started = Time.unscaledTime;
                _next = 0;
                Log.Warn("[TeleportLog] The teleport has started.");
            }

            if (teleporting)
            {
                float elapsed = Time.unscaledTime - _started;
                // A report is due at each of the times in ReportTimes; if frames were slow, the reports that were missed are made now.
                while (_next < ReportTimes.Length && elapsed >= ReportTimes[_next])
                {
                    Report($"{elapsed:0.0} s after the start of the teleport");
                    _next++;
                }
            }
            else if (_wasTeleporting)
            {
                Log.Warn($"[TeleportLog] The teleport has finished after {Time.unscaledTime - _started:0.0} s.");
            }

            _wasTeleporting = teleporting;
        }

        /// <summary>Writes one report to the log: the Hud fields, the visible UI pictures and the playing particle systems. Each part is protected, so a problem in one does not lose the others.</summary>
        private static void Report(string when)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine($"[TeleportLog] What is on screen {when}:");

            try { DescribeHud(text); }
            catch (Exception e) { text.AppendLine("  (the fields of Hud could not be read: " + e.Message + ")"); }

            try { DescribeGraphics(text); }
            catch (Exception e) { text.AppendLine("  (the UI pictures could not be listed: " + e.Message + ")"); }

            try { DescribeParticles(text); }
            catch (Exception e) { text.AppendLine("  (the particle systems could not be listed: " + e.Message + ")"); }

            Log.Warn(text.ToString());
        }

        // ---- The Hud object ----------------------------------------------------------------------

        /// <summary>Lists the fields of the game's Hud object that look related to the loading screen (by name or by being pictures), with what they point to.</summary>
        private static void DescribeHud(StringBuilder text)
        {
            Hud hud = Hud.instance;
            if (hud == null)
            {
                text.AppendLine("Hud: there is none.");
                return;
            }

            text.AppendLine("Hud fields that look related:");
            int lines = 0;
            foreach (FieldInfo field in typeof(Hud).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                object value;
                try { value = field.GetValue(hud); }
                catch { continue; }
                if (value == null) { continue; }

                // A field that holds pictures is interesting whatever its name is.
                bool picture = value is Sprite || value is Sprite[] || value is Texture || value is Texture[];
                // Other fields only when their name looks related.
                if (!picture && !Interesting.IsMatch(field.Name)) { continue; }

                string described = DescribeValue(value);
                if (described == null) { continue; }

                text.AppendLine($"  {field.Name} ({field.FieldType.Name}): {described}");
                if (++lines >= MaxLines) { text.AppendLine("  ..."); break; }
            }
        }

        /// <summary>Describes the value of a Hud field in words (sprite, texture, object, component); null for kinds that are not interesting.</summary>
        private static string DescribeValue(object value)
        {
            switch (value)
            {
                case Sprite sprite:
                    return "sprite '" + sprite.name + "' texture '" + (sprite.texture != null ? sprite.texture.name : "none") + "'";
                case Sprite[] sprites:
                    return sprites.Length + " sprites: " + JoinNames(sprites);
                case Texture texture:
                    return "texture '" + texture.name + "'";
                case Texture[] textures:
                    return textures.Length + " textures: " + JoinNames(textures);
                case GameObject gameObject:
                    return Path(gameObject.transform) + " (active in hierarchy: " + gameObject.activeInHierarchy + ")";
                case Component component:
                    return Path(component.transform) + " (active in hierarchy: " + component.gameObject.activeInHierarchy + ")" + Extra(component);
                default:
                    return null;
            }
        }

        /// <summary>The names of the first dozen objects, for a log line.</summary>
        private static string JoinNames(UnityEngine.Object[] items)
        {
            StringBuilder names = new StringBuilder();
            for (int i = 0; i < items.Length && i < 12; i++)
            {
                if (i > 0) { names.Append(", "); }
                names.Append(items[i] != null ? items[i].name : "null");
            }
            if (items.Length > 12) { names.Append(", ..."); }
            return names.ToString();
        }

        /// <summary>What is worth knowing about some kinds of component: the alpha of a canvas group, the picture and colour of an image.</summary>
        private static string Extra(Component component)
        {
            switch (component)
            {
                case CanvasGroup group: return " alpha " + group.alpha.ToString("0.00");
                case Image image: return " sprite '" + (image.sprite != null ? image.sprite.name : "none") + "' colour " + image.color;
                case RawImage raw: return " texture '" + (raw.texture != null ? raw.texture.name : "none") + "' colour " + raw.color;
                default: return "";
            }
        }

        // ---- UI pictures that are visible now ------------------------------------------------------

        /// <summary>Lists the UI pictures that can be seen now (on screen and not transparent) and are either large or have a telling name.</summary>
        private static void DescribeGraphics(StringBuilder text)
        {
            text.AppendLine("Visible UI pictures (large ones, and ones with a telling name):");
            int lines = 0;
            Vector3[] corners = new Vector3[4];

            foreach (Graphic graphic in UnityEngine.Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None))
            {
                if (graphic == null || !graphic.isActiveAndEnabled || graphic is Text) { continue; }

                // What is really seen: the own alpha times that of the canvas groups above (the loading screen fades with a group).
                float alpha = graphic.canvasRenderer.GetAlpha() * graphic.canvasRenderer.GetInheritedAlpha();
                if (alpha < 0.02f) { continue; }

                graphic.rectTransform.GetWorldCorners(corners);
                float width = Mathf.Abs(corners[2].x - corners[0].x);
                float height = Mathf.Abs(corners[2].y - corners[0].y);
                // A picture of half the screen or more is listed whatever its name is (it may be the background or the swirl).
                bool large = width >= Screen.width * 0.5f && height >= Screen.height * 0.5f;

                string what;
                if (graphic is Image image) { what = "Image, sprite '" + (image.sprite != null ? image.sprite.name : "none") + "'"; }
                else if (graphic is RawImage raw) { what = "RawImage, texture '" + (raw.texture != null ? raw.texture.name : "none") + "'"; }
                else { what = graphic.GetType().Name; }

                string path = Path(graphic.transform);
                if (!large && !Interesting.IsMatch(path + " " + what)) { continue; }

                string material = graphic.material != null ? graphic.material.name : "none";
                text.AppendLine($"  {path} | {what} | {width:0}x{height:0} px | alpha {alpha:0.00} | colour {graphic.color} | material '{material}'");
                if (++lines >= MaxLines) { text.AppendLine("  ..."); break; }
            }
        }

        // ---- Particle systems -------------------------------------------------------------------------

        /// <summary>Lists the particle systems that are playing and have a telling name, with their distance from the camera.</summary>
        private static void DescribeParticles(StringBuilder text)
        {
            text.AppendLine("Particle systems that are playing and have a telling name:");
            Camera camera = Camera.main;
            int lines = 0;

            foreach (ParticleSystem system in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            {
                // Only the particle systems that are running now.
                if (system == null || !system.isPlaying) { continue; }

                string path = Path(system.transform);
                if (!Interesting.IsMatch(path)) { continue; }

                string distance = camera != null ? Vector3.Distance(camera.transform.position, system.transform.position).ToString("0") + " m" : "?";
                ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
                string material = renderer != null && renderer.sharedMaterial != null ? renderer.sharedMaterial.name : "none";
                text.AppendLine($"  {path} | {distance} from the camera | particles {system.particleCount} | material '{material}'");
                if (++lines >= MaxLines) { text.AppendLine("  ..."); break; }
            }
        }

        /// <summary>The path of an object in the hierarchy, like "Hud/LoadingBlack/Teleporting".</summary>
        private static string Path(Transform transform)
        {
            string path = transform.name;
            for (Transform parent = transform.parent; parent != null; parent = parent.parent) { path = parent.name + "/" + path; }
            return path;
        }
    }
}
