using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Applies the look from <see cref="PortalVisualSettings"/> to a portal prefab: the snap point, the type,
    /// the main texture from the Assets folder and the colours of the effects.
    ///
    /// Every change is made on the prefab it is called for, and materials are copied before they are changed,
    /// so the clones never share a material with each other or with the vanilla portal_wood.
    /// </summary>
    internal static class PortalVisuals
    {
        // The child of the portal that holds the particle effects and the light.
        private const string EffectRoot = "_target_found_red";
        // The tag the game looks for to find the snap points of a piece.
        private const string SnapTag = "snappoint";

        // Normalised names (see NormaliseName) of the objects of the effect.
        private const string ParticleSystemKey = "particlesystem";
        private const string BlackSuckKey = "blacksuck";
        private const string BlueFlamesKey = "blueflames";
        private const string SuckParticlesKey = "suckparticles";

        // Hue (0..1) of the vanilla portal effect, an orange; effect textures are rotated from here to the chosen colour.
        private const float OriginalEffectHue = 0.08f;

        // Colour properties of particle materials that may carry the tint of the effect.
        private static readonly string[] TintProperties = { "_TintColor", "_Color", "_EmissionColor" };

        /// <summary>"Black_suck", "black suck" and "BlackSuck" all become "blacksuck".</summary>
        internal static string NormaliseName(string name)
        {
            return (name ?? string.Empty).Replace(" ", string.Empty).Replace("_", string.Empty).Replace("-", string.Empty).ToLowerInvariant();
        }

        /// <summary>True when the portal has a colour of its own or a texture file, i.e. it no longer looks like the vanilla portal.</summary>
        internal static bool HasOwnLook(string prefabName)
        {
            PortalVisualSettings.Look look = PortalVisualSettings.Find(prefabName);
            return look != null && (look.HasAnyColour || PortalAssets.Has(prefabName + ".png"));
        }

        /// <summary>Applies the look of <paramref name="prefabName"/> to its prefab. Portals that are not listed (portal_stone) are left alone.</summary>
        internal static void Apply(GameObject prefab, string prefabName)
        {
            PortalVisualSettings.Look look = PortalVisualSettings.Find(prefabName);
            if (prefab == null || look == null) { return; }

            AddSnapPoints(prefab);
            ApplyMaterial(prefab, look);
            ApplyMainTexture(prefab, prefabName);
            ApplyEffectColours(prefab, look);
        }

        // ---- Snap points --------------------------------------------------------------------

        /// <summary>
        /// Adds the snap points (the "magnets") of PortalVisualSettings.SnapPoints as children of the portal. Each is tagged "snappoint",
        /// which is how the game finds them, and named with a localization token so that the game shows its translated name.
        /// </summary>
        private static void AddSnapPoints(GameObject prefab)
        {
            PortalVisualSettings.SnapPointDefinition[] points = PortalVisualSettings.SnapPoints;
            for (int i = 0; i < points.Length; i++)
            {
                string name = points[i].ObjectName;

                // portal_wood is processed after the clones were taken from it, but a second call must still not add a second point.
                if (prefab.transform.Find(name) != null) { continue; }

                GameObject point = new GameObject(name);
                point.transform.SetParent(prefab.transform, false); // Valheim only looks at the direct children of the piece.
                point.transform.localPosition = points[i].Position;

                try
                {
                    point.tag = SnapTag;
                }
                catch (UnityException e)
                {
                    Log.Error($"The tag '{SnapTag}' does not exist in this game version, no snap points were added to {prefab.name}: {e.Message}");
                    UnityEngine.Object.Destroy(point);
                    return;
                }
            }
        }

        // ---- Material and health ------------------------------------------------------------

        /// <summary>Sets the material type of the portal (how the game counts its structural support) and adds the health bonus to its health.</summary>
        private static void ApplyMaterial(GameObject prefab, PortalVisualSettings.Look look)
        {
            WearNTear wear = prefab.GetComponent<WearNTear>();
            if (wear == null)
            {
                Log.Warn($"[{look.PrefabName}] The portal has no WearNTear; its material and health were not changed.");
                return;
            }

            wear.m_materialType = look.Material;

            // Added once to the health of the model: this runs once for every prefab, when the portals are created.
            if (look.HealthBonus != 0f) { wear.m_health += look.HealthBonus; }
        }

        // ---- Main texture -------------------------------------------------------------------

        /// <summary>Replaces the main texture of the portal model with Assets/&lt;prefab&gt;.png, if that file is built in. The material is copied first, so no other portal changes.</summary>
        private static void ApplyMainTexture(GameObject prefab, string prefabName)
        {
            byte[] data = PortalAssets.Read(prefabName + ".png");
            if (data == null) { return; }

            MeshRenderer[] renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
            Material source = null;
            foreach (MeshRenderer renderer in renderers)
            {
                if (renderer.sharedMaterial != null) { source = renderer.sharedMaterial; break; }
            }
            if (source == null || !source.HasProperty("_MainTex"))
            {
                Log.Warn($"[{prefabName}] The portal model has no material with a _MainTex; {prefabName}.png was not used.");
                return;
            }

            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, true, false);
            try
            {
                if (!ImageIO.LoadImage(texture, data, true))
                {
                    Log.Warn($"[{prefabName}] {prefabName}.png could not be read as a PNG; the vanilla texture stays.");
                    return;
                }
            }
            catch (Exception e)
            {
                Log.Warn($"[{prefabName}] {prefabName}.png could not be read: {e.Message}");
                return;
            }

            // Sample it the way the original is sampled.
            Texture original = source.GetTexture("_MainTex");
            if (original != null)
            {
                texture.wrapMode = original.wrapMode;
                texture.filterMode = original.filterMode;
                texture.anisoLevel = original.anisoLevel;
            }
            texture.name = prefabName + "_eps";

            // One copy of the material for this portal; every part of the model that used the original gets it
            // (the model and its pieces for the destruction effect all share one material).
            Material copy = new Material(source) { name = "EPS_" + prefabName };
            copy.SetTexture("_MainTex", texture);

            foreach (MeshRenderer renderer in renderers)
            {
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == source) { materials[i] = copy; changed = true; }
                }
                if (changed) { renderer.sharedMaterials = materials; }
            }
        }

        // ---- Colours of the effects ---------------------------------------------------------

        /// <summary>
        /// Works out the colour of every effect of the portal from its Look (a colour of its own, or the general one) and applies them:
        /// the particle objects, the light and the glow of the frame.
        /// </summary>
        private static void ApplyEffectColours(GameObject prefab, PortalVisualSettings.Look look)
        {
            string portal = look.PrefabName;

            bool hasGeneral = TryColour(look.Colour, portal, "Colour", out Color general);
            bool hasParticleSystem = TryColour(look.ParticleSystemColour, portal, "ParticleSystemColour", out Color particleSystem);
            bool hasBlackSuck = TryColour(look.BlackSuckColour, portal, "BlackSuckColour", out Color blackSuck);
            bool hasBlueFlames = TryColour(look.BlueFlamesColour, portal, "BlueFlamesColour", out Color blueFlames);
            bool hasSuckParticles = TryColour(look.SuckParticlesColour, portal, "SuckParticlesColour", out Color suckParticles);
            bool hasLight = TryColour(look.LightColour, portal, "LightColour", out Color lightColour);
            bool hasGlow = TryColour(look.FrameGlowColour, portal, "FrameGlowColour", out Color glow);

            // The colour of every named object of the effect; an object that is not here keeps its vanilla colour.
            Dictionary<string, Color> byObject = new Dictionary<string, Color>();
            if (hasParticleSystem || hasGeneral) { byObject[ParticleSystemKey] = hasParticleSystem ? particleSystem : general; }
            if (hasBlackSuck) { byObject[BlackSuckKey] = blackSuck; } // only when it is asked for
            if (hasBlueFlames || hasGeneral) { byObject[BlueFlamesKey] = hasBlueFlames ? blueFlames : general; }
            if (hasSuckParticles || hasGeneral) { byObject[SuckParticlesKey] = hasSuckParticles ? suckParticles : general; }

            RecolourEffect(prefab, byObject, hasGeneral, general, hasLight || hasGeneral, hasLight ? lightColour : general);

            if (hasGlow || hasGeneral)
            {
                Color tint = hasGlow ? glow : general;
                TeleportWorld teleport = prefab.GetComponent<TeleportWorld>();
                if (teleport != null)
                {
                    // Vanilla is an HDR orange of about (5, 2.4, 0), i.e. a colour multiplied by 5.
                    teleport.m_colorTargetfound = new Color(tint.r * 5f, tint.g * 5f, tint.b * 5f, 1f);
                }
            }
        }

        /// <summary>Reads a colour written as #RRGGBB; false for an empty text (nothing to do) and for an invalid one (which is also logged).</summary>
        private static bool TryColour(string text, string portal, string setting, out Color colour)
        {
            colour = Color.white;
            if (string.IsNullOrWhiteSpace(text)) { return false; }

            text = text.Trim();
            if (!text.StartsWith("#")) { text = "#" + text; }
            if (ColorUtility.TryParseHtmlString(text, out colour)) { return true; }

            Log.Warn($"[{portal}] {setting} '{text}' in PortalVisualSettings is not a valid #RRGGBB; it is ignored.");
            return false;
        }

        /// <summary>
        /// Recolours the objects of the effect (the particle systems, their materials and the light). byObject holds the colour of each named object;
        /// an object without an entry follows the general colour, except the dark swirl, which is only changed when asked for.
        /// </summary>
        private static void RecolourEffect(GameObject prefab, Dictionary<string, Color> byObject, bool hasGeneral, Color general, bool recolourLight, Color lightColour)
        {
            Transform effect = prefab.transform.Find(EffectRoot);
            if (effect == null)
            {
                if (byObject.Count > 0 || recolourLight)
                {
                    Log.Warn($"Effect object '{EffectRoot}' was not found on {prefab.name}; the effect colours were not changed.");
                }
                return;
            }

            // An object of the effect that has no entry of its own follows the general colour (the dark layer never does).
            bool TryGetColour(string objectName, out Color colour)
            {
                string key = NormaliseName(objectName);
                if (byObject.TryGetValue(key, out colour)) { return true; }
                colour = general;
                return hasGeneral && key != BlackSuckKey;
            }

            foreach (ParticleSystem system in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (!TryGetColour(system.name, out Color tint)) { continue; }

                ParticleSystem.MainModule main = system.main;
                main.startColor = RetintMinMax(main.startColor, tint);

                ParticleSystem.ColorOverLifetimeModule over = system.colorOverLifetime;
                if (over.enabled) { over.color = RetintMinMax(over.color, tint); }

                // The flames take part of their colour from the custom data of the particle system.
                ParticleSystem.CustomDataModule data = system.customData;
                if (data.enabled)
                {
                    foreach (ParticleSystemCustomData stream in new[] { ParticleSystemCustomData.Custom1, ParticleSystemCustomData.Custom2 })
                    {
                        if (data.GetMode(stream) == ParticleSystemCustomDataMode.Color)
                        {
                            data.SetColor(stream, RetintMinMax(data.GetColor(stream), tint));
                        }
                    }
                }
            }

            HashSet<Material> processed = new HashSet<Material>();
            foreach (ParticleSystemRenderer renderer in effect.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                if (!TryGetColour(renderer.name, out Color tint)) { continue; }

                Color.RGBToHSV(tint, out float targetHue, out _, out _);
                float hueDelta = targetHue - OriginalEffectHue;

                // Copies, so the other portals and the vanilla portal_wood keep their own materials.
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = RecolourMaterial(materials[i], tint, hueDelta, processed, prefab.name);
                }
                renderer.sharedMaterials = materials;

                // Trails have a material of their own.
                Material trail = renderer.trailMaterial;
                if (trail != null) { renderer.trailMaterial = RecolourMaterial(trail, tint, hueDelta, processed, prefab.name); }
            }

            if (recolourLight)
            {
                foreach (Light light in effect.GetComponentsInChildren<Light>(true)) { light.color = lightColour; }
            }
        }

        /// <summary>
        /// A copy of a particle material with its colour properties (and, if switched on, its textures) moved to the new colour.
        /// Copies are kept in processed so that a material that is used twice is changed only once.
        /// </summary>
        private static Material RecolourMaterial(Material source, Color tint, float hueDelta, HashSet<Material> processed, string portal)
        {
            if (source == null || processed.Contains(source)) { return source; }

            // The copy has a name of its own, so another mod that swaps materials by name does not take it for the original.
            Material copy = new Material(source) { name = "EPS_" + portal + "_" + source.name }; // another mod must not mistake it for the original
            processed.Add(copy);

            foreach (string property in TintProperties)
            {
                if (copy.HasProperty(property)) { copy.SetColor(property, Retint(copy.GetColor(property), tint)); }
            }

            if (PortalVisualSettings.RecolourEffectTextures)
            {
                foreach (string property in copy.GetTexturePropertyNames())
                {
                    Texture2D texture = copy.GetTexture(property) as Texture2D;
                    if (texture != null) { copy.SetTexture(property, GetShiftedTexture(texture, hueDelta)); }
                }
            }
            return copy;
        }

        /// <summary>Moves the colours of a particle colour setting (a colour, two colours, a gradient or two gradients) to the hue of the tint.</summary>
        private static ParticleSystem.MinMaxGradient RetintMinMax(ParticleSystem.MinMaxGradient value, Color tint)
        {
            switch (value.mode)
            {
                case ParticleSystemGradientMode.Color:
                    value.color = Retint(value.color, tint);
                    break;
                case ParticleSystemGradientMode.TwoColors:
                    value.colorMin = Retint(value.colorMin, tint);
                    value.colorMax = Retint(value.colorMax, tint);
                    break;
                case ParticleSystemGradientMode.Gradient:
                    value.gradient = RetintGradient(value.gradient, tint);
                    break;
                case ParticleSystemGradientMode.TwoGradients:
                    value.gradientMin = RetintGradient(value.gradientMin, tint);
                    value.gradientMax = RetintGradient(value.gradientMax, tint);
                    break;
                // RandomColor and anything else is left alone.
            }
            return value;
        }

        /// <summary>A copy of a gradient with the colours of its keys moved to the hue of the tint; the transparency keys stay as they are.</summary>
        private static Gradient RetintGradient(Gradient source, Color tint)
        {
            if (source == null) { return null; }

            GradientColorKey[] keys = source.colorKeys;
            for (int i = 0; i < keys.Length; i++) { keys[i].color = Retint(keys[i].color, tint); }

            Gradient copy = new Gradient { mode = source.mode };
            copy.SetKeys(keys, source.alphaKeys);
            return copy;
        }

        /// <summary>Takes the hue of <paramref name="target"/> and keeps the saturation, brightness and alpha of <paramref name="original"/>.</summary>
        private static Color Retint(Color original, Color target)
        {
            Color.RGBToHSV(target, out float hue, out _, out _);
            Color.RGBToHSV(original, out _, out float saturation, out float value);

            Color result = Color.HSVToRGB(hue, saturation, value, true);
            result.a = original.a;
            return result;
        }

        // ---- Hue shift of the effect textures (only when PortalVisualSettings.RecolourEffectTextures is on) ----

        // Hue-shifted copies of textures, by texture and shift.
        private static readonly Dictionary<string, Texture2D> ShiftedTextures = new Dictionary<string, Texture2D>();

        /// <summary>The hue-shifted copy of a texture for a given shift; made once and kept, so a texture used by several portals is made for each colour only once.</summary>
        private static Texture2D GetShiftedTexture(Texture2D source, float hueDelta)
        {
            // The same texture for two portals with different colours must give two different copies.
            string key = source.GetInstanceID() + ":" + Mathf.RoundToInt(hueDelta * 1000f);
            if (ShiftedTextures.TryGetValue(key, out Texture2D cached) && cached != null) { return cached; }

            Texture2D shifted = ShiftTextureHue(source, hueDelta);
            ShiftedTextures[key] = shifted;
            return shifted;
        }

        /// <summary>
        /// Makes a readable copy of any texture (a GPU blit, so it also works for textures the game marked as not readable)
        /// and rotates the hue of every coloured pixel. Grey and white pixels and the alpha channel stay as they are.
        /// </summary>
        private static Texture2D ShiftTextureHue(Texture2D source, float hueDelta)
        {
            int width = source.width;
            int height = source.height;

            // A blit to a render texture works for every texture; reading the original directly fails when the game marked it as not readable.
            RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            try
            {
                Graphics.Blit(source, target);
                RenderTexture.active = target;

                Texture2D copy = new Texture2D(width, height, TextureFormat.RGBA32, source.mipmapCount > 1);
                copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);

                Color32[] pixels = copy.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 pixel = pixels[i];
                    Color.RGBToHSV(pixel, out float hue, out float saturation, out float value);
                    // White and grey pixels have no hue to move.
                    if (saturation < 0.05f) { continue; } // white / grey: nothing to recolour

                    // Only the hue moves; the brightness and the saturation of the pixel stay.
                    Color shifted = Color.HSVToRGB(Mathf.Repeat(hue + hueDelta, 1f), saturation, value);
                    pixels[i] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(shifted.r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(shifted.g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(shifted.b * 255f), 0, 255),
                        pixel.a);
                }

                copy.SetPixels32(pixels);
                copy.Apply(true, false);
                copy.name = source.name + "_eps";
                copy.wrapMode = source.wrapMode;
                copy.filterMode = source.filterMode;
                copy.anisoLevel = source.anisoLevel;
                return copy;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
