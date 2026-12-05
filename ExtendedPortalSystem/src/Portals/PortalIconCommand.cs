using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Console command "EPS GenIcons": takes new pictures of the portals for the build menu.
    ///
    ///   EPS GenIcons                                  every portal that has a look of its own, all effects, the angles from the settings
    ///   EPS GenIcons -BlackSuck -BlueFlames 15 0 0    without the BlackSuck and BlueFlames effects, turned 15 degrees around X
    ///   EPS GenIcons corewood ancient 0 180 0         only these portals, turned 180 degrees around Y
    ///
    /// Words with a dash are things to leave out: -ParticleSystem (with the dark layer inside it), -BlackSuck,
    /// -BlueFlames, -SuckParticles, -Light, -Effects (all the effect objects), -FrameGlow (the glow of the runes),
    /// -All (both). Up to three numbers, negative ones too, are the angles around X, Y and Z.
    /// Any other word is a portal (corewood or portal_corewood).
    ///
    /// The pictures go into the build menu at once and are saved as PNG files in the folder printed by the command.
    /// Copy a file into the Assets folder of the project and compile to build it in for good.
    /// Run it in the world, in daylight: the light of the world falls on the portal.
    /// </summary>
    internal sealed class PortalIconCommand : ConsoleCommand
    {
        // The effects that "-Name" can leave out (normalised names), besides "effects" and "all".
        private static readonly HashSet<string> KnownEffects = new HashSet<string>
        {
            "particlesystem", "blacksuck", "blueflames", "suckparticles", "light", "effects", "frameglow", "all"
        };

        public override string Name => "EPS";

        public override string Help =>
            "EPS GenIcons [portal ...] [-Effect ...] [x [y [z]]]  makes new build menu icons of the portals. " +
            "-BlackSuck -BlueFlames -SuckParticles -ParticleSystem -Light -Effects -FrameGlow -All leave that out; numbers (also negative) turn the portal (degrees around X, Y, Z). " +
            "EPS TeleportLog [on|off]  writes to the log what is on screen while you travel (the loading screen).";

        /// <summary>The words the console offers after "EPS ".</summary>
        public override List<string> CommandOptionList()
        {
            return new List<string> { "GenIcons", "TeleportLog" };
        }

        /// <summary>Adds the command to Jotunn's console commands.</summary>
        internal static void Register()
        {
            CommandManager.Instance.AddConsoleCommand(new PortalIconCommand());
        }

        /// <summary>
        /// Runs "EPS GenIcons ..." or "EPS TeleportLog ...": reads the words after the command (portals, -effects to leave out, angles)
        /// and takes the new pictures.
        /// </summary>
        public override void Run(string[] args)
        {
            if (args != null && args.Length > 0 && string.Equals(args[0], "TeleportLog", StringComparison.OrdinalIgnoreCase))
            {
                bool on = args.Length > 1 ? !string.Equals(args[1], "off", StringComparison.OrdinalIgnoreCase) : !TeleportDiagnostics.Enabled;
                TeleportDiagnostics.Enabled = on;
                Print(on
                    ? "EPS TeleportLog: on. Go through a portal; the reports are written to the BepInEx log (Warning level). \"EPS TeleportLog off\" switches it off."
                    : "EPS TeleportLog: off.");
                return;
            }

            if (args == null || args.Length == 0 || !string.Equals(args[0], "GenIcons", StringComparison.OrdinalIgnoreCase))
            {
                Print(Help);
                return;
            }

            if (Player.m_localPlayer == null)
            {
                Print("EPS GenIcons: enter a world first.");
                return;
            }

            HashSet<string> excluded = new HashSet<string>();
            HashSet<string> portals = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<float> angles = new List<float>();

            for (int i = 1; i < args.Length; i++)
            {
                string word = args[i];

                // A number first: "-25" is an angle, "-BlackSuck" is an effect.
                if (float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out float angle))
                {
                    if (angles.Count == 3)
                    {
                        Print("EPS GenIcons: at most three angles (X Y Z).");
                        return;
                    }
                    angles.Add(angle);
                }
                else if (word.StartsWith("-") && word.Length > 1)
                {
                    string effect = PortalVisuals.NormaliseName(word.Substring(1));
                    if (!KnownEffects.Contains(effect))
                    {
                        Print($"EPS GenIcons: unknown effect '{word}'. Known: -ParticleSystem -BlackSuck -BlueFlames -SuckParticles -Light -Effects -FrameGlow -All");
                        return;
                    }
                    excluded.Add(effect);
                }
                else
                {
                    string name = word.StartsWith("portal_", StringComparison.OrdinalIgnoreCase) ? word : "portal_" + word;
                    if (PortalVisualSettings.Find(name) == null)
                    {
                        Print($"EPS GenIcons: '{word}' is not one of the portals of the mod (portal_stone is never touched).");
                        return;
                    }
                    portals.Add(name);
                }
            }

            Quaternion rotation = PortalVisualSettings.IconRotation;
            if (angles.Count > 0)
            {
                rotation = Quaternion.Euler(angles[0], angles.Count > 1 ? angles[1] : 0f, angles.Count > 2 ? angles[2] : 0f);
            }

            foreach (string line in PortalIcons.Generate(portals, rotation, excluded)) { Print(line); }
            Print("EPS GenIcons: done. Copy the files into the Assets folder of the project and compile to keep them.");
        }

        /// <summary>Writes a line to the in-game console.</summary>
        private static void Print(string text)
        {
            global::Console.instance?.Print(text);
        }
    }

    /// <summary>
    /// The console finds a command by its exact name, so "EPS" would not find the lower-case name Jotunn registers.
    /// This adds "EPS" as a second name of the same command, after Jotunn has registered it.
    /// </summary>
    [HarmonyPatch(typeof(Terminal), "InitTerminal")]
    internal static class PortalIconCommandAlias
    {
        /// <summary>Runs after the game has set up its console commands (Jotunn registers its own then), and adds the name EPS as a second name for the command.</summary>
        [HarmonyPriority(Priority.Last)]
        [HarmonyPostfix]
        private static void Postfix()
        {
            Terminal.ConsoleCommand command = null;
            foreach (KeyValuePair<string, Terminal.ConsoleCommand> pair in Terminal.commands)
            {
                if (string.Equals(pair.Key, "EPS", StringComparison.OrdinalIgnoreCase)) { command = pair.Value; break; }
            }

            if (command == null)
            {
                Log.Warn("The console command EPS was not found, so the name EPS could not be added.");
                return;
            }
            Terminal.commands["EPS"] = command;
        }
    }
}
