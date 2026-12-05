using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Look of the portals. Everything is set here, in code: edit a value, rebuild. There is no config file.
    ///
    /// Every portal that uses the portal_wood model has a section in <see cref="Portals"/> below.
    /// portal_stone has its own model and is not listed, so it is never touched.
    ///
    /// Material: what the portal is made of, one of the game's own WearNTear.MaterialType values (pick it from the
    ///          autocomplete list: Wood, HardWood, Stone, Iron, Marble and whatever else your game version has).
    ///          It is the material type of the piece, which the game uses for the structural support of buildings
    ///          (how much a portal of this type can carry, and how far its support reaches).
    /// HealthBonus: health added to the health the portal model has (portal_wood's own). 0 means the standard health.
    ///
    /// Colour:  "#RRGGBB" for all effects of the portal at once. It can be overridden for every effect separately:
    ///          ParticleSystemColour, BlueFlamesColour, SuckParticlesColour, LightColour, FrameGlowColour.
    ///          An effect with no colour (an override that is null and no Colour) keeps its vanilla orange.
    ///          BlackSuckColour is only used when it is set: the dark layer in the middle of the portal stays
    ///          dark otherwise. The hue is what matters for the particles (their brightness stays as in the
    ///          original effect); the light and the glow use the colour as it is, so a bright, saturated colour
    ///          such as #39FF14 works best and a dark or grey one gives a dim glow.
    ///
    /// Texture: the file Assets\portal_NAME.png (named after the prefab, e.g. Assets\portal_corewood.png) is built
    ///          into the DLL when the project is compiled and replaces the main texture of the portal model.
    ///          Normal and other maps are not changed. No file means the vanilla texture.
    /// Icon:    Assets\portal_NAME_icon.png is built in the same way and is used as the build menu icon.
    ///          Without it the portal keeps the icon of portal_wood, until you make one with the console command
    ///          "EPS GenIcons" (see PortalIconCommand).
    /// </summary>
    internal static class PortalVisualSettings
    {
        /// <summary>The look of one portal: what it is made of, its health bonus and the colours of its effects.</summary>
        internal sealed class Look
        {
            internal readonly string PrefabName;

            /// <summary>The material type of the piece (WearNTear.MaterialType).</summary>
            internal WearNTear.MaterialType Material { get; set; } = WearNTear.MaterialType.Wood;

            /// <summary>Added to the health of the model (0 = the standard health).</summary>
            internal float HealthBonus { get; set; }

            /// <summary>One colour for all effects.</summary>
            internal string Colour { get; set; }

            // Per effect; when null, Colour is used (BlackSuckColour: nothing).
            internal string ParticleSystemColour { get; set; }  // the "Particle System" object: the trails that circle the portal
            internal string BlackSuckColour { get; set; }       // the "Black_suck" object: the dark swirl in the middle
            internal string BlueFlamesColour { get; set; }      // the "blue flames" object: the big flames around the portal
            internal string SuckParticlesColour { get; set; }   // the "suck particles" object: the sparks pulled into the portal
            internal string LightColour { get; set; }           // the point light
            internal string FrameGlowColour { get; set; }       // the glow of the frame when the portal is linked

            /// <summary>
            /// The colour of the swirl on the loading screen when you travel through this portal; Colour when null.
            /// Used only when the config setting "Use Recoloured Loading Screen" is on.
            /// </summary>
            internal string LoadingScreenColour { get; set; }

            internal Look(string prefabName) { PrefabName = prefabName; }

            internal bool HasAnyColour =>
                !string.IsNullOrWhiteSpace(Colour) || !string.IsNullOrWhiteSpace(ParticleSystemColour) ||
                !string.IsNullOrWhiteSpace(BlackSuckColour) || !string.IsNullOrWhiteSpace(BlueFlamesColour) ||
                !string.IsNullOrWhiteSpace(SuckParticlesColour) || !string.IsNullOrWhiteSpace(LightColour) ||
                !string.IsNullOrWhiteSpace(FrameGlowColour);
        }

        /// <summary>The portals. The colours are placeholders, change them as you like.</summary>
        internal static readonly Look[] Portals =
        {
            // Examples:

            // Vanilla: its orange effect stays (no colour). It still gets the snap point.
            // new Look("portal_wood"),

            // Example of changing the color of all effects:
            // new Look("portal_wood")
            // {
            //     Material = WearNTear.MaterialType.Wood,
            //     Colour = "#39FF14",
            //  },

            // Example of a single effect with a colour of its own:
            // new Look("portal_wood")
            // {
            //     Material = WearNTear.MaterialType.Wood,
            //     Colour = "#39FF14",
            //     BlueFlamesColour = "#FF2A2A",
            //  },
            
            // Example of changing the color separately for each effect:
            // new Look("portal_wood")
            // {
            //     Material = WearNTear.MaterialType.Wood,
            //     ParticleSystemColour = "#39FF14",    // тонкі криві смуги (trails), що крутяться навколо порталу
            //     BlackSuckColour = "#39FF14",         // темний вихор у центрі. Перефарбовується лише якщо ви задали цей колір явно, за замовчуванням лишається темним
            //     BlueFlamesColour = "#FF2A2A",        // велике оранжеве полум'я навколо порталу
            //     SuckParticlesColour = "#FF2A2A",     // іскри, що втягуються в портал
            //     LightColour = "#FF2A2A",             // точкове світло ефекту, яке підсвічує навколишню місцевість
            //     FrameGlowColour = "#FF2A2A",         // свічення рамки й рун, коли портал з'єднаний
            //  },


            // Wood: simple wood, the standard health.
            new Look("portal_wood")
            {
                Material = WearNTear.MaterialType.Wood,
                HealthBonus = 0f,
                Colour = "#F0DC82",
            },

            // Corewood: simple wood, +100 health.
            new Look("portal_corewood")
            {
                Material = WearNTear.MaterialType.Wood,
                HealthBonus = 100f,
                Colour = "#993300",
            },

            // Ancient: simple wood, +200 health.
            new Look("portal_ancient")
            {
                Material = WearNTear.MaterialType.Wood,
                HealthBonus = 200f,
                Colour = "#008000",
            },

            // Obsidian: stone, +300 health.
            new Look("portal_obsidian")
            {
                Material = WearNTear.MaterialType.Stone,
                HealthBonus = 300f,
                Colour = "#007DFF",
            },

            // Black metal: iron, +400 health.
            new Look("portal_blackmetal")
            {
                Material = WearNTear.MaterialType.Iron,
                HealthBonus = 400f,
                Colour = "#A4C639",
            },

            // Black marble: black marble, +500 health.
            new Look("portal_blackmarble")
            {
                Material = WearNTear.MaterialType.Marble,
                HealthBonus = 500f,
                Colour = "#B500B5",
            },

            // Flametal: +600 health. The game may have no material type of its own for flametal; Iron is the
            // closest. If your game version has one, pick it from the autocomplete list of WearNTear.MaterialType.
            new Look("portal_flametal")
            {
                Material = WearNTear.MaterialType.Iron,
                HealthBonus = 600f,
            },

            // Blood gold: black marble, +800 health.
            new Look("portal_bloodgold")
            {
                Material = WearNTear.MaterialType.Marble,
                HealthBonus = 800f,
                Colour = "#52DAEE",
                ParticleSystemColour = "#FFBB00",
                SuckParticlesColour = "#FFBB00",
                FrameGlowColour = "#FFBB00",
            },
        };

        /// <summary>
        /// How much of the variety of shades of the loading screen swirl is kept when it is recoloured: 0 gives a single hue
        /// (the colour of the portal), 1 keeps all the original shades moved round the colour wheel with the main one
        /// (so the red, yellow and purple parts of the original stay different from each other). Between 0 and 1: a family of shades.
        /// </summary>
        internal static readonly float LoadingScreenHueSpread = 0.5f;

        // ---- The loading screen with the new backgrounds (config setting "Use New Loading Backgrounds") ----

        /// <summary>
        /// The opacity of the layers of the swirl, from the outermost layer to the innermost one (1 = as the game has it, 0 = invisible).
        /// The inner layers are made more transparent so that the picture of the destination shows through them in the middle.
        /// </summary>
        internal static readonly float LoadingSwirlOuterAlpha = 0.50f;
        internal static readonly float LoadingSwirlInnerAlpha = 0.15f;

        /// <summary>
        /// The width of the round picture of the destination, as a fraction of the width of the outermost layer of the swirl. The pictures of
        /// the layers have a wide empty margin, so the ring that is seen is much narrower than the layer: 0.42 puts the edge of the round
        /// picture in the middle of the ring, where the swirl covers it. Bigger values make the picture stick out of the swirl.
        /// </summary>
        internal static readonly float LoadingDestinationSize = 0.42f;

        /// <summary>How much of the radius of the round picture fades out at its edge (0.3 = the outer 30 per cent): the bigger, the less the edge is seen.</summary>
        internal static readonly float LoadingDestinationSoftEdge = 0.3f;

        /// <summary>How opaque the round picture of the destination is (1 = fully, lower values let the background show through it a little).</summary>
        internal static readonly float LoadingDestinationAlpha = 0.9f;

        /// <summary>
        /// How the background picture is put on the screen. true (the default): it is made as big as fills the whole screen, with its own
        /// proportions, and the part that does not fit is cut off (a 16:9 picture on a 21:9 screen is enlarged to the full width and loses
        /// some of its top and bottom), so there are no bars at the edges. false: it is made as big as fits inside the screen, which leaves
        /// black bars at the sides or at the top and bottom. The picture is never stretched.
        /// </summary>
        internal static readonly bool LoadingBackgroundFill = true;

        /// <summary>One snap point (a "magnet" to other build pieces) of the portal.</summary>
        internal sealed class SnapPointDefinition
        {
            /// <summary>
            /// The name of the snap point object on the portal. It is a localization token (see the Localizations folder):
            /// the game shows the name of the snap point in its own "Snapping: ..." text and translates it.
            /// </summary>
            internal readonly string ObjectName;

            internal readonly Vector3 Position;

            internal SnapPointDefinition(string objectName, Vector3 position)
            {
                ObjectName = objectName;
                Position = position;
            }
        }

        /// <summary>
        /// The snap points, in the portal's own coordinates (X sideways, Y up, Z along the portal; 0 on Y is the ground).
        /// The same for all portals, because they share one model.
        /// While a portal is being placed, the game's own snapping selection works with them (Q and E go through the
        /// points one after another and end at "Automatic"). Q goes from the last point of this list to the first,
        /// E from the first to the last. Once the portal is built, all of them are available to the pieces that snap to it.
        /// </summary>
        internal static readonly SnapPointDefinition[] SnapPoints =
        {
            new SnapPointDefinition("$EPS_snap_center", new Vector3(0.033f, 0f, 0.148f)),
            new SnapPointDefinition("$EPS_snap_front",  new Vector3(0.033f, 0f, 0.737f)),
            new SnapPointDefinition("$EPS_snap_back",   new Vector3(0.033f, 0f, -0.426f)),
        };

        /// <summary>
        /// Also turn the textures of the effect (flames, trails) to the new hue. Costs start-up time and memory
        /// for every portal; the effect already changes colour without it, so it is off.
        /// </summary>
        internal static readonly bool RecolourEffectTextures = false;

        // ---- Icons made by the console command "EPS GenIcons" ----------------------------------

        /// <summary>Side of the icon in pixels.</summary>
        internal const int IconSize = 64;

        /// <summary>How the model is turned for the icon when the command gets no angles (X, Y, Z in degrees).</summary>
        internal static readonly Quaternion IconRotation = Quaternion.Euler(10f, 0f, 0f);

        /// <summary>Empty space around the model: 1 = the model touches the edges of the icon.</summary>
        internal const float IconPadding = 1.25f;

        /// <summary>The particles are run for this many seconds before the picture is taken, so that the effect is full.</summary>
        internal const float IconEffectSeconds = 2f;

        /// <summary>The Look of a portal by its prefab name, or null for a prefab that has none (portal_stone).</summary>
        internal static Look Find(string prefabName)
        {
            foreach (Look look in Portals)
            {
                if (string.Equals(look.PrefabName, prefabName, StringComparison.OrdinalIgnoreCase)) { return look; }
            }
            return null;
        }
    }
}
