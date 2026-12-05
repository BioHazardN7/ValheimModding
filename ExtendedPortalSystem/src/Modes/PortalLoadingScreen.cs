using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// The swirl of the loading screen that is shown while you travel takes the colour of the portal you entered.
    ///
    /// What the game shows (found with "EPS TeleportLog"): Hud.m_teleportingProgress, the object
    /// HUD/LoadingBlack/Teleporting, is switched on for a teleport. Under it, Swirl has seven Image layers
    /// (layer1 .. layer7) with the sprites teleport_1 .. teleport_7, drawn over a black background.
    ///
    /// When a teleport starts after the player entered a portal of this mod, the layers are recoloured:
    ///   - a layer whose picture is grey or white only needs its Image colour multiplied by the portal's colour (at full brightness);
    ///   - a layer whose picture has colours of its own gets a copy of the picture with its hues moved to the hue
    ///     of the portal (the brightness and the variety of shades of the original are kept), made once and kept.
    /// Only the hue (and a little of the saturation) of the portal's colour is used, never its darkness.
    /// When the loading screen has faded out, every layer is put back as it was, so a teleport that has nothing
    /// to do with a portal looks as it always does.
    ///
    /// The colour is LoadingScreenColour of the portal's Look, or its Colour (see PortalVisualSettings).
    /// The config setting "Use Recoloured Loading Screen" (client side) switches the recolouring on and off.
    ///
    /// With the config setting "Use New Loading Backgrounds" (client side) the black background is replaced by pictures of
    /// the biomes (see LoadingBackgrounds): the loading screen of a journey shows a random picture of the biome the player
    /// leaves, on the whole screen. When the portal leads to another biome, a round random picture of that biome shows
    /// in the middle of the swirl, as if the swirl were a window onto it. To let it be seen the layers of the swirl
    /// grow more transparent from the outermost to the innermost; the same fading is used within one biome, so that
    /// the swirl lies like a ring over the picture. A place that is not one of the eight biomes counts as "Misk".
    /// </summary>
    internal static class PortalLoadingScreen
    {
        private const float EnteredLifetime = 300f; // seconds a portal that was entered still counts for the next teleport
        private const float GreySaturation = 0.10f; // a picture with less colour than this is "grey"

        private const float DestinationLifetime = 10f; // seconds a destination still counts for the teleport that follows it

        // The objects of the game's loading screen (private fields of Hud): the swirl of a teleport, and the whole screen.
        private static readonly FieldInfo TeleportingField = AccessTools.Field(typeof(Hud), "m_teleportingProgress");
        private static readonly FieldInfo LoadingField = AccessTools.Field(typeof(Hud), "m_loadingScreen");

        /// <summary>A layer of the swirl as the game has it, kept to put it back.</summary>
        private sealed class Original
        {
            internal Color Colour;
            internal Sprite Sprite;
        }

        // The layers of the swirl that have been changed, with how they were.
        private static readonly Dictionary<Image, Original> Originals = new Dictionary<Image, Original>();
        // Whether a picture is grey (decided once per picture).
        private static readonly Dictionary<Sprite, bool> GreyCache = new Dictionary<Sprite, bool>();
        // The recoloured copies of pictures, by picture and colour.
        private static readonly Dictionary<string, Sprite> Coloured = new Dictionary<string, Sprite>();

        // What the mod adds to the loading screen while it is up: the picture over the black background (Bkg), and, for a journey
        // to another biome, the round picture of the destination under the swirl.
        private static GameObject _backgroundObject;
        private static GameObject _destinationObject;
        private static Sprite _destinationSprite;
        private static bool _backgroundApplied;

        private static PortalDefinition _entered; // the portal the player walked into, waiting for its teleport to start
        private static float _enteredAt;
        private static Vector3 _origin;           // where the last teleport started, where it leads, and when it was asked for
        private static Vector3 _destination;
        private static float _destinationAt = float.NegativeInfinity;
        // Whether a teleport was going on in the previous frame (to see when one starts).
        private static bool _wasTeleporting;
        // Whether the swirl / the background is changed now (so that it is put back when the loading screen is gone),
        // and with which settings (a change of a setting in the middle of a journey puts the swirl back at once).
        private static bool _swirlApplied;
        private static bool _appliedRecolour;
        private static bool _appliedFade;
        // The warning that the game's objects were not found is written once.
        private static bool _warned;

        /// <summary>The local player has walked into this portal; the next teleport is its journey.</summary>
        internal static void Entered(PortalDefinition portal, Player player)
        {
            if (portal == null || player == null || player != Player.m_localPlayer) { return; }

            _entered = portal;
            _enteredAt = Time.unscaledTime;
        }

        /// <summary>The player is being teleported from one place to another (called for every teleport of the local player).</summary>
        internal static void Destination(Vector3 origin, Vector3 destination)
        {
            _origin = origin;
            _destination = destination;
            _destinationAt = Time.unscaledTime;
        }

        /// <summary>Called every frame from the plugin's Update.</summary>
        internal static void Tick()
        {
            Player player = Player.m_localPlayer;
            bool teleporting = player != null && player.IsTeleporting();
            bool recolourSwirl = GeneralSettings.UseRecolouredLoadingScreen.Value;
            bool newBackgrounds = GeneralSettings.UseNewLoadingBackgrounds.Value;

            // What was switched off in the config is put back at once (also in the middle of a journey).
            if (_swirlApplied && (recolourSwirl != _appliedRecolour || newBackgrounds != _appliedFade)) { RestoreSwirl(); }
            if (!newBackgrounds && _backgroundApplied) { RemoveBackgrounds(); }

            if (!recolourSwirl && !newBackgrounds)
            {
                _entered = null;
                _wasTeleporting = teleporting;
                return;
            }

            // A teleport has just started: if it is the journey of a portal that was entered, change the loading screen.
            if (teleporting && !_wasTeleporting)
            {
                if (_entered != null && Time.unscaledTime - _enteredAt < EnteredLifetime)
                {
                    // The swirl: recoloured, and more transparent towards the middle when the new backgrounds are used.
                    ApplySwirl(_entered, recolourSwirl, newBackgrounds);
                    if (newBackgrounds) { ApplyBackgrounds(); }
                }
                _entered = null;
            }
            _wasTeleporting = teleporting;

            // Put everything back only when the loading screen is gone, or it would flash its old look while it fades out.
            if ((_swirlApplied || _backgroundApplied) && !teleporting && !SwirlVisible())
            {
                RestoreSwirl();
                RemoveBackgrounds();
            }
        }

        /// <summary>The game's object for the swirl of a teleport (Hud.m_teleportingProgress), or null.</summary>
        private static GameObject SwirlRoot()
        {
            Hud hud = Hud.instance;
            if (hud == null || TeleportingField == null) { return null; }

            return TeleportingField.GetValue(hud) as GameObject;
        }

        /// <summary>Whether the swirl is on screen now (it stays on while the loading screen fades out).</summary>
        private static bool SwirlVisible()
        {
            GameObject root = SwirlRoot();
            return root != null && root.activeInHierarchy;
        }

        // ---- The swirl ------------------------------------------------------------------------

        // Changes the layers of the swirl: recolours them in the colour of the portal (when asked for), and makes them more
        // transparent from the outermost layer to the innermost (when asked for), so that a picture under the swirl shows through.
        private static void ApplySwirl(PortalDefinition portal, bool recolour, bool fade)
        {
            GameObject root = SwirlRoot();
            if (root == null)
            {
                if (!_warned)
                {
                    _warned = true;
                    Log.Warn("Hud.m_teleportingProgress was not found in this game version: the loading screen is not changed.");
                }
                return;
            }

            // The colour: the portal's own loading screen colour, or its general colour; none means no recolouring.
            Color tint = Color.white;
            bool haveTint = false;
            if (recolour)
            {
                PortalVisualSettings.Look look = PortalVisualSettings.Find(portal.PrefabName);
                string text = look != null ? (!string.IsNullOrWhiteSpace(look.LoadingScreenColour) ? look.LoadingScreenColour : look.Colour) : null;
                if (!string.IsNullOrWhiteSpace(text))
                {
                    text = text.Trim();
                    if (!text.StartsWith("#")) { text = "#" + text; }
                    haveTint = ColorUtility.TryParseHtmlString(text, out tint);
                }
            }
            if (!haveTint && !fade) { return; }

            // Every layer of the swirl is an Image; the layers that are switched off now are changed too (the game switches them on and off).
            List<Image> layers = new List<Image>();
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                if (image != null && image.sprite != null) { layers.Add(image); }
            }

            // The biggest layer is the outermost one, the smallest the innermost.
            layers.Sort((x, y) => LayerSize(y).CompareTo(LayerSize(x)));

            for (int rank = 0; rank < layers.Count; rank++)
            {
                Image image = layers[rank];

                // The first time a layer is changed, how it was is kept, so that it can be put back (and a second change starts from the original, not from the first change).
                if (!Originals.TryGetValue(image, out Original original))
                {
                    original = new Original { Colour = image.color, Sprite = image.sprite };
                    Originals[image] = original;
                }

                Color colour = original.Colour;
                Sprite sprite = original.Sprite;

                if (haveTint)
                {
                    Sprite replacement = null;
                    // A picture with colours of its own gets a copy with its hues moved; a grey one needs only a tint.
                    if (!IsGrey(original.Sprite)) { replacement = ColouredCopy(original.Sprite, tint); }

                    if (replacement != null)
                    {
                        sprite = replacement;
                    }
                    else
                    {
                        // Multiplying by a dark colour would darken the swirl; the hue and the saturation are used at full brightness.
                        Color bright = BrightOf(tint);
                        colour = new Color(colour.r * bright.r, colour.g * bright.g, colour.b * bright.b, colour.a);
                    }
                }

                if (fade)
                {
                    // 0 for the outermost layer, 1 for the innermost: the transparency grows towards the middle.
                    float t = layers.Count > 1 ? rank / (layers.Count - 1f) : 0f;
                    colour.a *= Mathf.Lerp(PortalVisualSettings.LoadingSwirlOuterAlpha, PortalVisualSettings.LoadingSwirlInnerAlpha, t);
                }

                image.sprite = sprite;
                image.color = colour;
            }

            _swirlApplied = true;
            _appliedRecolour = recolour;
            _appliedFade = fade;
        }

        // The size of a layer on screen (its width, unrotated, in world units), to tell the outer layers from the inner ones.
        private static float LayerSize(Image image)
        {
            RectTransform rect = image.rectTransform;
            return rect.rect.width * Mathf.Abs(rect.lossyScale.x);
        }

        // Puts the layers of the swirl back as the game has them.
        private static void RestoreSwirl()
        {
            foreach (KeyValuePair<Image, Original> pair in Originals)
            {
                if (pair.Key == null) { continue; }

                pair.Key.sprite = pair.Value.Sprite;
                pair.Key.color = pair.Value.Colour;
            }
            Originals.Clear();
            _swirlApplied = false;
        }

        // ---- The backgrounds --------------------------------------------------------------------

        // Puts a random picture of the biome the player leaves on the whole screen, over the black background; and, when the portal
        // leads to another biome, a round random picture of that biome in the middle of the swirl, under it.
        private static void ApplyBackgrounds()
        {
            // The teleport that has just started: where it began and where it leads; without that the biomes are not known.
            if (Time.unscaledTime - _destinationAt > DestinationLifetime || WorldGenerator.instance == null) { return; }

            RectTransform loading = LoadingRect();
            if (loading == null)
            {
                if (!_warned)
                {
                    _warned = true;
                    Log.Warn("Hud.m_loadingScreen was not found in this game version: the new loading backgrounds are not shown.");
                }
                return;
            }

            string fromMask = LoadingBackgrounds.MaskOf(WorldGenerator.instance.GetBiome(_origin));
            string toMask = LoadingBackgrounds.MaskOf(WorldGenerator.instance.GetBiome(_destination));

            // The whole-screen picture is always one of the biome the player leaves.
            Sprite background = LoadingBackgrounds.Pick(fromMask);
            if (background == null) { return; } // no pictures built in: the black background stays

            _backgroundObject = NewPicture("EPS_Background", loading);
            RectTransform rect = (RectTransform)_backgroundObject.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;

            // Above the black background (Bkg), under everything else of the loading screen (including the swirl).
            Transform black = loading.Find("Bkg");
            if (black != null) { rect.SetSiblingIndex(black.GetSiblingIndex() + 1); }

            Image image = _backgroundObject.GetComponent<Image>();
            image.sprite = background;

            // The picture is never stretched. It is made as big as fills the whole screen with its own proportions, and what does not fit
            // is cut off by the edges of the screen (no bars); with LoadingBackgroundFill off it is made as big as fits inside the screen.
            AspectRatioFitter fitter = _backgroundObject.GetComponent<AspectRatioFitter>();
            fitter.aspectRatio = (float)background.texture.width / background.texture.height;
            fitter.aspectMode = PortalVisualSettings.LoadingBackgroundFill ? AspectRatioFitter.AspectMode.EnvelopeParent : AspectRatioFitter.AspectMode.FitInParent;

            _backgroundApplied = true;

            // Within one biome there is nothing more to add.
            if (fromMask == toMask) { return; }

            ApplyDestinationPicture(toMask);
        }

        // The round picture of the biome the portal leads to, in the middle of the swirl, under its layers.
        private static void ApplyDestinationPicture(string mask)
        {
            GameObject root = SwirlRoot();
            Transform swirl = root != null ? root.transform.Find("Swirl") : null;
            Sprite picture = LoadingBackgrounds.Pick(mask);
            if (swirl == null || picture == null) { return; }

            // As wide as the outermost layer of the swirl, times LoadingDestinationSize: it reaches no further than the swirl does.
            float outer = 0f;
            foreach (Image layer in swirl.GetComponentsInChildren<Image>(true)) { outer = Mathf.Max(outer, LayerSize(layer)); }
            if (outer <= 0f) { return; }

            _destinationSprite = LoadingBackgrounds.Circle(picture, 512, PortalVisualSettings.LoadingDestinationSoftEdge);

            _destinationObject = NewPicture("EPS_Destination", root.transform);
            RectTransform rect = (RectTransform)_destinationObject.transform;
            rect.SetAsFirstSibling(); // under the swirl
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.position = swirl.position; // the middle of the swirl

            float scale = Mathf.Max(0.0001f, Mathf.Abs(rect.lossyScale.x));
            float diameter = outer * PortalVisualSettings.LoadingDestinationSize / scale;
            rect.sizeDelta = new Vector2(diameter, diameter);

            Image image = _destinationObject.GetComponent<Image>();
            image.sprite = _destinationSprite;
            image.preserveAspect = true;
            image.color = new Color(1f, 1f, 1f, Mathf.Clamp01(PortalVisualSettings.LoadingDestinationAlpha));
        }

        // A new Image on its own object below a parent (with an AspectRatioFitter, used by the whole-screen picture only).
        private static GameObject NewPicture(string name, Transform parent)
        {
            GameObject picture = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(AspectRatioFitter));
            picture.transform.SetParent(parent, false);
            picture.GetComponent<Image>().raycastTarget = false;
            return picture;
        }

        // Takes away what ApplyBackgrounds added: the pictures, and the round copy made for the middle of the swirl.
        private static void RemoveBackgrounds()
        {
            if (_backgroundObject != null) { UnityEngine.Object.Destroy(_backgroundObject); }
            if (_destinationObject != null) { UnityEngine.Object.Destroy(_destinationObject); }
            if (_destinationSprite != null)
            {
                UnityEngine.Object.Destroy(_destinationSprite.texture);
                UnityEngine.Object.Destroy(_destinationSprite);
            }

            _backgroundObject = null;
            _destinationObject = null;
            _destinationSprite = null;
            _backgroundApplied = false;
        }

        // The whole loading screen (Hud.m_loadingScreen, the object LoadingBlack), or null.
        private static RectTransform LoadingRect()
        {
            Hud hud = Hud.instance;
            CanvasGroup loading = hud != null && LoadingField != null ? LoadingField.GetValue(hud) as CanvasGroup : null;
            return loading != null ? loading.transform as RectTransform : null;
        }

        // The hue and the saturation of the portal's colour at full brightness: a dark colour (#993300) must not make the swirl dark.
        private static Color BrightOf(Color tint)
        {
            Color.RGBToHSV(tint, out float hue, out float saturation, out _);
            return Color.HSVToRGB(hue, saturation, 1f);
        }

        // ---- Pictures -------------------------------------------------------------------------

        // The part of its texture that a sprite uses, as the offset and scale of a blit; false when the sprite cannot be cut out that way.
        private static bool Region(Sprite sprite, out Vector2 scale, out Vector2 offset, out int width, out int height)
        {
            Texture2D texture = sprite.texture;
            Rect rect = sprite.textureRect;
            scale = new Vector2(rect.width / texture.width, rect.height / texture.height);
            offset = new Vector2(rect.x / texture.width, rect.y / texture.height);
            width = Mathf.Max(1, Mathf.RoundToInt(rect.width));
            height = Mathf.Max(1, Mathf.RoundToInt(rect.height));
            return !sprite.packed || sprite.packingRotation == SpritePackingRotation.None;
        }

        // True when the picture has (almost) no colour of its own, so that multiplying it by a colour is enough.
        private static bool IsGrey(Sprite sprite)
        {
            // Decided once per picture.
            if (GreyCache.TryGetValue(sprite, out bool known)) { return known; }

            bool grey = true;
            if (sprite.texture != null && Region(sprite, out Vector2 scale, out Vector2 offset, out _, out _))
            {
                // A tiny copy of the picture is enough to tell whether it has colour; a blit also works for textures the game does not allow to be read.
                RenderTexture small = RenderTexture.GetTemporary(16, 16, 0, RenderTextureFormat.ARGB32);
                RenderTexture previous = RenderTexture.active;
                Texture2D sample = null;
                try
                {
                    Graphics.Blit(sprite.texture, small, scale, offset);
                    RenderTexture.active = small;
                    sample = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                    sample.ReadPixels(new Rect(0, 0, 16, 16), 0, 0);

                    float weight = 0f;
                    float colourful = 0f;
                    foreach (Color32 pixel in sample.GetPixels32())
                    {
                        Color.RGBToHSV(pixel, out _, out float saturation, out float value);
                        // Dark and transparent pixels hardly count: weight is brightness times opacity.
                        float w = value * (pixel.a / 255f);
                        weight += w;
                        colourful += w * saturation;
                    }
                    // The mean saturation under the weight: below the limit the picture is grey.
                    grey = weight <= 0.0001f || colourful / weight < GreySaturation;
                }
                finally
                {
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(small);
                    if (sample != null) { Object.Destroy(sample); }
                }
            }

            GreyCache[sprite] = grey;
            return grey;
        }

        // A copy of the picture with its colours moved to the hue of the portal. The brightness and the variety of
        // shades of the original are kept: the dominant hue of the picture becomes the hue of the portal, and every
        // other hue moves with it, by PortalVisualSettings.LoadingScreenHueSpread of its distance from the dominant one.
        // Half the size, because it is a soft swirl. Made once for every picture and colour.
        private static Sprite ColouredCopy(Sprite source, Color tint)
        {
            string key = source.GetInstanceID() + ":" + ColorUtility.ToHtmlStringRGB(tint);
            if (Coloured.TryGetValue(key, out Sprite cached) && cached != null) { return cached; }

            if (source.texture == null || !Region(source, out Vector2 scale, out Vector2 offset, out int width, out int height)) { return null; }

            Color.RGBToHSV(tint, out float targetHue, out float targetSaturation, out _);
            float saturationFactor = 0.5f + 0.5f * targetSaturation; // a pale colour gives a paler swirl
            float spread = Mathf.Clamp01(PortalVisualSettings.LoadingScreenHueSpread);

            int w = Mathf.Max(1, width / 2);
            int h = Mathf.Max(1, height / 2);
            RenderTexture target = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            try
            {
                Graphics.Blit(source.texture, target, scale, offset);
                RenderTexture.active = target;

                Texture2D copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                Color32[] pixels = copy.GetPixels32();

                // The dominant hue: the mean of the hues of the vivid pixels (a circular mean, since hue wraps around).
                float sumCos = 0f;
                float sumSin = 0f;
                for (int i = 0; i < pixels.Length; i += 5)
                {
                    Color.RGBToHSV(pixels[i], out float hue, out float saturation, out float value);
                    float weight = saturation * value * (pixels[i].a / 255f);
                    if (weight <= 0f) { continue; }

                    sumCos += weight * Mathf.Cos(hue * 2f * Mathf.PI);
                    sumSin += weight * Mathf.Sin(hue * 2f * Mathf.PI);
                }
                float dominant = Mathf.Repeat(Mathf.Atan2(sumSin, sumCos) / (2f * Mathf.PI), 1f);

                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 pixel = pixels[i];
                    Color.RGBToHSV(pixel, out float hue, out float saturation, out float value);
                    if (saturation < 0.02f) { continue; } // white and grey parts stay as they are

                    float distance = Mathf.Repeat(hue - dominant + 0.5f, 1f) - 0.5f; // -0.5 .. 0.5, round the colour wheel
                    float moved = Mathf.Repeat(targetHue + distance * spread, 1f);
                    Color result = Color.HSVToRGB(moved, Mathf.Clamp01(saturation * saturationFactor), value);
                    pixels[i] = new Color32(
                        (byte)Mathf.RoundToInt(result.r * 255f),
                        (byte)Mathf.RoundToInt(result.g * 255f),
                        (byte)Mathf.RoundToInt(result.b * 255f),
                        pixel.a);
                }
                copy.SetPixels32(pixels);
                copy.Apply(false, true);
                copy.name = source.name + "_eps";

                Vector2 pivot = new Vector2(source.pivot.x / source.rect.width, source.pivot.y / source.rect.height);
                Sprite sprite = Sprite.Create(copy, new Rect(0, 0, w, h), pivot, source.pixelsPerUnit / 2f);
                sprite.name = source.name + "_eps";
                Coloured[key] = sprite;
                return sprite;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }

    /// <summary>Every teleport of the player: where it leads is what tells the biome for the loading screen.</summary>
    [HarmonyPatch]
    internal static class LoadingScreenDestinationPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() => Patching.Overloads(typeof(Player), "TeleportTo");

        /// <summary>Runs after the game has accepted a teleport of the local player and tells the loading screen where it begins and where it leads.</summary>
        [HarmonyPostfix]
        private static void Postfix(Player __instance, object[] __args)
        {
            if (__instance != Player.m_localPlayer || __args == null || __args.Length == 0 || !(__args[0] is Vector3 position)) { return; }

            PortalLoadingScreen.Destination(__instance.transform.position, position); // the player has not moved yet: this is where they leave
        }
    }
}
