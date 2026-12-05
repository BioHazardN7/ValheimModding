using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Takes a picture of a portal for its build menu icon, with or without the objects of its effect.
    ///
    /// The portal is copied under an object that is switched off, so nothing in the copy wakes up (it never
    /// meets the network or the game logic); every script and sound is removed from the copy; the copy is then
    /// placed far away from the world and photographed by a camera of its own. The picture is taken twice, on
    /// a black and on a white background, and the transparency is worked out from the difference, so that the
    /// glowing (additive) particles come out right too.
    /// </summary>
    internal static class PortalIconRenderer
    {
        // The child of the portal that holds the particle effects and the light.
        private const string EffectRoot = "_target_found_red";

        // The game sets the glow of the runes on the model's material while the portal runs; the scripts are gone in the copy.
        private static readonly string[] EmissionProperties = { "_EmissionColor", "_EmissiveColor" };
        // A place far above the world, where the copy is photographed.
        private static readonly Vector3 Origin = new Vector3(0f, 30000f, 0f);

        /// <param name="rotation">How the model is turned; the camera looks at its +Z side (its front).</param>
        /// <param name="excluded">Normalised names of the effect objects to leave out (see PortalVisuals.NormaliseName), "light", or "effects" for all.</param>
        internal static Texture2D Render(GameObject prefab, Quaternion rotation, ICollection<string> excluded)
        {
            int size = PortalVisualSettings.IconSize;

            GameObject holder = new GameObject("EPS_icon_holder");
            holder.SetActive(false);
            GameObject rig = new GameObject("EPS_icon_rig");
            rig.transform.position = Origin;

            RenderTexture target = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            RenderTexture previous = RenderTexture.active;
            Texture2D onBlack = null;
            Texture2D onWhite = null;
            List<Material> glowMaterials = new List<Material>();

            try
            {
                // What the game would use for the glow of the runes (read before the scripts are removed).
                TeleportWorld teleport = prefab.GetComponent<TeleportWorld>();
                string glowModel = teleport != null && teleport.m_model != null ? teleport.m_model.name : null;
                Color glow = teleport != null ? teleport.m_colorTargetfound : Color.clear;

                // A copy under a switched-off object: its Awake methods do not run.
                GameObject model = UnityEngine.Object.Instantiate(prefab, holder.transform, false);
                Strip(model);
                SetUpEffect(model, excluded);
                if (teleport != null && !excluded.Contains("frameglow") && !excluded.Contains("all"))
                {
                    ApplyGlow(model, glowModel, glow, glowMaterials);
                }

                int layer = FindFreeLayer();
                SetLayer(model, layer);

                // Under the rig the copy wakes up, but only renderers, particles and lights are left in it.
                model.transform.SetParent(rig.transform, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = rotation;

                foreach (LODGroup group in model.GetComponentsInChildren<LODGroup>()) { group.ForceLOD(0); }

                foreach (ParticleSystem system in model.GetComponentsInChildren<ParticleSystem>(false))
                {
                    system.Simulate(PortalVisualSettings.IconEffectSeconds, false, true, true);
                }

                Bounds bounds = ModelBounds(model);

                GameObject lightObject = new GameObject("EPS_icon_light");
                lightObject.transform.SetParent(rig.transform, false);
                lightObject.transform.rotation = Quaternion.Euler(35f, 180f, 0f);
                lightObject.layer = layer;
                Light light = lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.1f;
                light.shadows = LightShadows.None;
                light.cullingMask = 1 << layer;

                GameObject cameraObject = new GameObject("EPS_icon_camera");
                cameraObject.transform.SetParent(rig.transform, false);
                cameraObject.transform.position = bounds.center + new Vector3(0f, 0f, 20f);
                cameraObject.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // looks towards -Z, at the front of the model
                cameraObject.layer = layer;
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.orthographic = true;
                camera.orthographicSize = Mathf.Max(0.1f, Mathf.Max(bounds.extents.x, bounds.extents.y) * PortalVisualSettings.IconPadding);
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 60f;
                camera.cullingMask = 1 << layer;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.allowHDR = false;
                camera.allowMSAA = true;
                camera.targetTexture = target;

                onBlack = Capture(camera, target, Color.black);
                onWhite = Capture(camera, target, Color.white);
                return Matte(onBlack, onWhite);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                if (onBlack != null) { UnityEngine.Object.DestroyImmediate(onBlack); }
                if (onWhite != null) { UnityEngine.Object.DestroyImmediate(onWhite); }
                foreach (Material material in glowMaterials) { UnityEngine.Object.DestroyImmediate(material); }
                UnityEngine.Object.DestroyImmediate(rig);
                UnityEngine.Object.DestroyImmediate(holder);
            }
        }

        // ---- The copy -----------------------------------------------------------------------

        /// <summary>Removes everything that is not a picture: scripts, sounds, colliders and bodies.</summary>
        private static void Strip(GameObject model)
        {
            foreach (MonoBehaviour behaviour in model.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour != null) { UnityEngine.Object.DestroyImmediate(behaviour); }
            }
            foreach (AudioSource source in model.GetComponentsInChildren<AudioSource>(true)) { UnityEngine.Object.DestroyImmediate(source); }
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true)) { UnityEngine.Object.DestroyImmediate(collider); }
            foreach (Rigidbody body in model.GetComponentsInChildren<Rigidbody>(true)) { UnityEngine.Object.DestroyImmediate(body); }
        }

        /// <summary>Switches the effect on, then switches off the objects that were asked to be left out.</summary>
        private static void SetUpEffect(GameObject model, ICollection<string> excluded)
        {
            Transform effect = model.transform.Find(EffectRoot);
            if (effect == null) { return; }

            // "-Effects" (and "-All") leaves the whole effect out.
            if (excluded.Contains("effects") || excluded.Contains("all"))
            {
                effect.gameObject.SetActive(false);
                return;
            }

            // The effect is switched off in the game until the portal is linked; for the picture it is switched on.
            effect.gameObject.SetActive(true);
            foreach (Transform child in effect.GetComponentsInChildren<Transform>(true))
            {
                // Objects named on the command line are switched off (a switched-off object takes its children with it).
                if (child != effect && excluded.Contains(PortalVisuals.NormaliseName(child.name))) { child.gameObject.SetActive(false); }
            }
            if (excluded.Contains("light"))
            {
                foreach (Light light in effect.GetComponentsInChildren<Light>(true)) { light.enabled = false; }
            }
        }

        /// <summary>
        /// Lights the runes the way the game does for a linked portal. The colour of the glow is brighter than a picture can
        /// hold (it is meant to bloom), so it is scaled down to keep its hue instead of turning yellow.
        /// </summary>
        private static void ApplyGlow(GameObject model, string modelName, Color glow, List<Material> created)
        {
            // The glow of the game is brighter than 1 (it blooms); a picture cannot hold that, so the colour is scaled down to keep its hue.
            float peak = Mathf.Max(glow.r, Mathf.Max(glow.g, glow.b));
            if (peak > 1f) { glow = new Color(glow.r / peak, glow.g / peak, glow.b / peak, 1f); }
            glow.a = 1f;

            bool lit = false;
            foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Only the model that the game itself makes glow (TeleportWorld.m_model), not the pieces of the destruction effect.
                if (modelName != null && renderer.name != modelName) { continue; }

                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null) { continue; }

                    // Which of the two names the game's shader uses for emission is not known, so both are tried.
                    foreach (string property in EmissionProperties)
                    {
                        if (!materials[i].HasProperty(property)) { continue; }

                        Material copy = new Material(materials[i]);
                        copy.EnableKeyword("_EMISSION");
                        copy.SetColor(property, glow);
                        created.Add(copy);
                        materials[i] = copy;
                        changed = true;
                        lit = true;
                        break;
                    }
                }
                if (changed) { renderer.sharedMaterials = materials; }
            }

            if (!lit) { Log.Warn("The model of the portal has no emission colour property I know (_EmissionColor, _EmissiveColor): the runes are not lit in the icon."); }
        }

        /// <summary>The box of the solid model (not of the effect, whose bounds jump around).</summary>
        private static Bounds ModelBounds(GameObject model)
        {
            bool found = false;
            Bounds bounds = new Bounds(model.transform.position + Vector3.up, new Vector3(3f, 2f, 1f));
            foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!renderer.enabled) { continue; }

                if (!found) { bounds = renderer.bounds; found = true; }
                else { bounds.Encapsulate(renderer.bounds); }
            }
            return bounds;
        }

        // A layer without a name is not used by the game; only our copy and our camera and light use it.
        private static int FindFreeLayer()
        {
            for (int layer = 31; layer >= 8; layer--)
            {
                if (string.IsNullOrEmpty(LayerMask.LayerToName(layer))) { return layer; }
            }
            return 31;
        }

        /// <summary>Puts the object and all its children on the given layer.</summary>
        private static void SetLayer(GameObject root, int layer)
        {
            foreach (Transform transform in root.GetComponentsInChildren<Transform>(true)) { transform.gameObject.layer = layer; }
        }

        // ---- The picture --------------------------------------------------------------------

        /// <summary>Renders the scene with a camera on a plain background colour and reads the picture back into a texture.</summary>
        private static Texture2D Capture(Camera camera, RenderTexture target, Color background)
        {
            camera.backgroundColor = background;
            camera.Render();

            RenderTexture.active = target;
            Texture2D picture = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            picture.Apply();
            return picture;
        }

        /// <summary>
        /// Works out colour and transparency from the same picture on black and on white:
        /// the more a pixel changes between the two, the more transparent it is.
        /// </summary>
        private static Texture2D Matte(Texture2D onBlack, Texture2D onWhite)
        {
            Color32[] black = onBlack.GetPixels32();
            Color32[] white = onWhite.GetPixels32();
            Color32[] result = new Color32[black.Length];

            for (int i = 0; i < black.Length; i++)
            {
                float br = black[i].r / 255f, bg = black[i].g / 255f, bb = black[i].b / 255f;
                float wr = white[i].r / 255f, wg = white[i].g / 255f, wb = white[i].b / 255f;

                // A fully see-through pixel is black on black and white on white (the difference is 1); a solid one is the same on both (0).
                float alpha = Mathf.Clamp01(1f - ((wr - br) + (wg - bg) + (wb - bb)) / 3f);
                if (alpha < 0.004f)
                {
                    result[i] = new Color32(0, 0, 0, 0);
                    continue;
                }

                result[i] = new Color32(
                    // The colour of the pixel is what it looked like on black, divided by its opacity.
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(br / alpha) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(bg / alpha) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(bb / alpha) * 255f),
                    (byte)Mathf.RoundToInt(alpha * 255f));
            }

            Texture2D icon = new Texture2D(onBlack.width, onBlack.height, TextureFormat.RGBA32, false);
            icon.SetPixels32(result);
            icon.Apply();
            return icon;
        }
    }
}
