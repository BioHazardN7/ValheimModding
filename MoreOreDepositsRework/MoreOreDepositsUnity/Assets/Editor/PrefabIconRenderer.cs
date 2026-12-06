using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Renders an icon (transparent PNG) of a prefab.
//
//   1. Select one or more prefabs in the Project window.
//   2. Tools -> Render Prefab Icon   (window with preview and all settings)
//      or right click a prefab -> "Render Prefab Icon (PNG)" (uses the last window settings).
//   3. The PNG is written to the output folder (default Assets/Icon) as <prefab name>.png and imported as a Sprite.
//
// The prefab is shown on a transparent background with three lights. The camera is placed automatically and the result
// is cropped to the object, so it always fills the icon (margin is adjustable). Rendering is done in a big
// anti-aliased buffer and averaged down to the icon size, which gives smooth edges without dark halos.
public class PrefabIconRenderer : EditorWindow
{
    [Serializable]
    class Settings
    {
        public int size = 64;
        public float elevation = 25f;      // camera height above the horizon, degrees
        public float azimuth = -35f;       // camera rotation around the object, degrees
        public float roll = 0f;            // tilts the picture, degrees
        public float fieldOfView = 20f;    // small value = almost no perspective
        public bool orthographic = false;
        public float margin = 0.06f;       // empty border around the object, share of its size
        public float keyLight = 1.15f;
        public float fillLight = 0.45f;
        public float rimLight = 0.6f;
        public Color ambient = new Color(0.42f, 0.42f, 0.46f, 1f);
        public bool hideParticles = true;  // particle systems of item prefabs are not part of the icon
        public string outputFolder = "Assets/Icon";
    }

    const string PrefsKey = "PrefabIconRenderer.Settings.v1";
    static readonly int[] Sizes = { 32, 64, 128, 256, 512 };
    static readonly string[] SizeLabels = { "32", "64 (Valheim items)", "128", "256", "512" };

    Settings settings;
    Texture2D preview;
    bool previewDirty = true;
    Vector2 scroll;

    [MenuItem("Tools/Render Prefab Icon")]
    static void Open()
    {
        var window = GetWindow<PrefabIconRenderer>("Prefab Icon");
        window.minSize = new Vector2(330, 560);
    }

    [MenuItem("Assets/Render Prefab Icon (PNG)", true)]
    static bool ContextValidate()
    {
        return SelectedPrefabs().Count > 0;
    }

    [MenuItem("Assets/Render Prefab Icon (PNG)")]
    static void ContextRender()
    {
        RenderAll(LoadSettings(), SelectedPrefabs());
    }

    // ------------------------------------------------------------------ window

    void OnEnable()
    {
        settings = LoadSettings();
        previewDirty = true;
        Selection.selectionChanged += MarkDirty;
    }

    void OnDisable()
    {
        Selection.selectionChanged -= MarkDirty;
        SaveSettings(settings);
        if (preview != null) DestroyImmediate(preview);
    }

    void MarkDirty()
    {
        previewDirty = true;
        Repaint();
    }

    void OnGUI()
    {
        List<GameObject> prefabs = SelectedPrefabs();
        scroll = EditorGUILayout.BeginScrollView(scroll);

        EditorGUILayout.Space();
        if (prefabs.Count == 0)
        {
            EditorGUILayout.HelpBox("Select a prefab in the Project window.", MessageType.Info);
        }
        else
        {
            EditorGUILayout.LabelField(prefabs.Count == 1 ? "Prefab: " + prefabs[0].name : "Prefabs: " + prefabs.Count + " selected (preview shows the first)", EditorStyles.boldLabel);
        }

        EditorGUI.BeginChangeCheck();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Camera", EditorStyles.boldLabel);
        settings.elevation = EditorGUILayout.Slider("Elevation", settings.elevation, -89f, 89f);
        settings.azimuth = EditorGUILayout.Slider("Rotation", settings.azimuth, -180f, 180f);
        settings.roll = EditorGUILayout.Slider("Roll", settings.roll, -180f, 180f);
        settings.orthographic = EditorGUILayout.Toggle("Orthographic", settings.orthographic);
        using (new EditorGUI.DisabledScope(settings.orthographic))
        {
            settings.fieldOfView = EditorGUILayout.Slider("Field of view", settings.fieldOfView, 5f, 60f);
        }
        settings.margin = EditorGUILayout.Slider("Margin", settings.margin, 0f, 0.3f);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Light", EditorStyles.boldLabel);
        settings.keyLight = EditorGUILayout.Slider("Key light", settings.keyLight, 0f, 3f);
        settings.fillLight = EditorGUILayout.Slider("Fill light", settings.fillLight, 0f, 3f);
        settings.rimLight = EditorGUILayout.Slider("Rim light", settings.rimLight, 0f, 3f);
        settings.ambient = EditorGUILayout.ColorField("Ambient", settings.ambient);
        settings.hideParticles = EditorGUILayout.Toggle("Hide particle systems", settings.hideParticles);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Output", EditorStyles.boldLabel);
        int sizeIndex = Mathf.Max(0, Array.IndexOf(Sizes, settings.size));
        sizeIndex = EditorGUILayout.Popup("Size", sizeIndex, SizeLabels);
        settings.size = Sizes[sizeIndex];

        EditorGUILayout.BeginHorizontal();
        settings.outputFolder = EditorGUILayout.TextField("Folder", settings.outputFolder);
        if (GUILayout.Button("...", GUILayout.Width(28)))
        {
            string chosen = EditorUtility.OpenFolderPanel("Output folder (inside the project)", Application.dataPath, "");
            if (!string.IsNullOrEmpty(chosen))
            {
                string projectRoot = Path.GetDirectoryName(Application.dataPath).Replace('\\', '/');
                chosen = chosen.Replace('\\', '/');
                if (chosen.StartsWith(projectRoot + "/")) settings.outputFolder = chosen.Substring(projectRoot.Length + 1);
                else Debug.LogWarning("The folder must be inside the Unity project.");
            }
        }
        EditorGUILayout.EndHorizontal();

        if (EditorGUI.EndChangeCheck())
        {
            previewDirty = true;
            SaveSettings(settings);
        }

        // preview
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
        Rect rect = GUILayoutUtility.GetRect(192, 192, GUILayout.ExpandWidth(false));
        EditorGUI.DrawRect(rect, new Color(0.22f, 0.22f, 0.22f, 1f));
        if (preview != null) GUI.DrawTexture(rect, preview, ScaleMode.ScaleToFit, true);

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Update preview", GUILayout.Height(24))) previewDirty = true;
        using (new EditorGUI.DisabledScope(prefabs.Count == 0))
        {
            if (GUILayout.Button("Render PNG", GUILayout.Height(24))) RenderAll(settings, prefabs);
        }
        EditorGUILayout.EndHorizontal();

        if (GUILayout.Button("Reset settings"))
        {
            settings = new Settings();
            previewDirty = true;
        }

        EditorGUILayout.EndScrollView();

        if (previewDirty)
        {
            previewDirty = false;
            EditorApplication.delayCall += RefreshPreview; // never render inside OnGUI
        }
    }

    void RefreshPreview()
    {
        if (this == null) return;
        if (preview != null) DestroyImmediate(preview);
        preview = null;

        List<GameObject> prefabs = SelectedPrefabs();
        if (prefabs.Count > 0)
        {
            string error;
            preview = Render(prefabs[0], settings, 192, out error);
            if (preview != null) preview.hideFlags = HideFlags.HideAndDontSave;
        }
        Repaint();
    }

    // ------------------------------------------------------------------ settings

    static Settings LoadSettings()
    {
        var result = new Settings();
        string json = EditorPrefs.GetString(PrefsKey, "");
        if (!string.IsNullOrEmpty(json))
        {
            try { JsonUtility.FromJsonOverwrite(json, result); } catch (Exception) { /* use defaults */ }
        }
        return result;
    }

    static void SaveSettings(Settings value)
    {
        if (value != null) EditorPrefs.SetString(PrefsKey, JsonUtility.ToJson(value));
    }

    static List<GameObject> SelectedPrefabs()
    {
        var list = new List<GameObject>();
        foreach (UnityEngine.Object obj in Selection.objects)
        {
            var go = obj as GameObject;
            if (go != null && EditorUtility.IsPersistent(go) && PrefabUtility.GetPrefabAssetType(go) != PrefabAssetType.NotAPrefab)
            {
                list.Add(go);
            }
        }
        return list;
    }

    // ------------------------------------------------------------------ rendering to files

    static void RenderAll(Settings s, List<GameObject> prefabs)
    {
        if (prefabs.Count == 0)
        {
            Debug.LogWarning("Select a prefab in the Project window first.");
            return;
        }

        Directory.CreateDirectory(s.outputFolder);
        string lastPath = null;
        foreach (GameObject prefab in prefabs)
        {
            string error;
            Texture2D icon = Render(prefab, s, s.size, out error);
            if (icon == null)
            {
                Debug.LogError("Icon of '" + prefab.name + "' was not rendered: " + error);
                continue;
            }

            string path = s.outputFolder.TrimEnd('/') + "/" + prefab.name + ".png";
            File.WriteAllBytes(path, icon.EncodeToPNG()); // overwriting in place keeps the .meta (and so every reference)
            DestroyImmediate(icon);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.sRGBTexture = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            Debug.Log("Icon rendered: " + path + " (" + s.size + "x" + s.size + ")");
            lastPath = path;
        }

        AssetDatabase.Refresh();
        if (lastPath != null)
        {
            UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(lastPath);
            if (asset != null) EditorGUIUtility.PingObject(asset);
        }
    }

    // ------------------------------------------------------------------ the renderer

    /// <summary>Returns a transparent square icon of the prefab, or null (see error).</summary>
    static Texture2D Render(GameObject prefab, Settings s, int outputSize, out string error)
    {
        error = null;
        int renderSize = Mathf.Max(1024, outputSize * 8);

        Scene scene = EditorSceneManager.NewPreviewScene();
        var created = new List<GameObject>();
        RenderTexture target = null;
        RenderTexture previousActive = RenderTexture.active;
        UnityEngine.Rendering.AmbientMode oldAmbientMode = RenderSettings.ambientMode;
        Color oldAmbientLight = RenderSettings.ambientLight;

        try
        {
            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            instance.hideFlags = HideFlags.HideAndDontSave;
            instance.transform.position = Vector3.zero;
            instance.transform.rotation = Quaternion.identity;
            SceneManager.MoveGameObjectToScene(instance, scene);
            created.Add(instance);

            if (s.hideParticles)
            {
                foreach (ParticleSystemRenderer particles in instance.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    particles.enabled = false;
                }
            }

            bool hasBounds = false;
            Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(false))
            {
                if (!renderer.enabled || renderer is ParticleSystemRenderer) continue;
                if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            if (!hasBounds)
            {
                error = "the prefab has no visible renderers.";
                return null;
            }

            // camera
            var cameraObject = new GameObject("IconCamera");
            cameraObject.hideFlags = HideFlags.HideAndDontSave;
            Camera camera = cameraObject.AddComponent<Camera>();
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            created.Add(cameraObject);

            camera.enabled = false;
            camera.scene = scene;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 2000f;
            camera.orthographic = s.orthographic;
            camera.fieldOfView = s.fieldOfView;

            float radius = Mathf.Max(0.001f, bounds.extents.magnitude);
            Vector3 forward = Quaternion.Euler(s.elevation, s.azimuth, 0f) * Vector3.forward;
            Vector3 up = Quaternion.AngleAxis(s.roll, forward) * Vector3.up;
            float distance = s.orthographic ? radius * 2f + 1f : radius / Mathf.Sin(s.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
            camera.orthographicSize = radius * 1.05f;
            camera.transform.position = bounds.center - forward * distance;
            camera.transform.rotation = Quaternion.LookRotation(forward, up);

            // lights (relative to the camera)
            created.Add(CreateLight(scene, "KeyLight", camera.transform.rotation * Quaternion.Euler(40f, 30f, 0f), s.keyLight));
            created.Add(CreateLight(scene, "FillLight", camera.transform.rotation * Quaternion.Euler(-15f, -50f, 0f), s.fillLight));
            created.Add(CreateLight(scene, "RimLight", camera.transform.rotation * Quaternion.Euler(-35f, 160f, 0f), s.rimLight));

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = s.ambient;

            target = RenderTexture.GetTemporary(renderSize, renderSize, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 8);
            camera.targetTexture = target;
            camera.Render();
            camera.targetTexture = null;

            RenderTexture.active = target;
            var big = new Texture2D(renderSize, renderSize, TextureFormat.RGBA32, false);
            big.ReadPixels(new Rect(0, 0, renderSize, renderSize), 0, 0);
            Color32[] pixels = big.GetPixels32();
            DestroyImmediate(big);

            Texture2D result = Downscale(pixels, renderSize, outputSize, s.margin, out error);
            return result;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return null;
        }
        finally
        {
            RenderTexture.active = previousActive;
            if (target != null) RenderTexture.ReleaseTemporary(target);
            RenderSettings.ambientMode = oldAmbientMode;
            RenderSettings.ambientLight = oldAmbientLight;
            foreach (GameObject go in created)
            {
                if (go != null) DestroyImmediate(go);
            }
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static GameObject CreateLight(Scene scene, string name, Quaternion rotation, float intensity)
    {
        var go = new GameObject(name);
        go.hideFlags = HideFlags.HideAndDontSave;
        Light light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
        go.transform.rotation = rotation;
        SceneManager.MoveGameObjectToScene(go, scene);
        return go;
    }

    /// <summary>
    /// Crops the render to the object, centres it on a square canvas with a margin and averages it down to size x size.
    /// The anti-aliased render is treated as premultiplied (background is transparent black), so edges get no dark halo.
    /// </summary>
    static Texture2D Downscale(Color32[] src, int srcSize, int size, float margin, out string error)
    {
        error = null;
        int minX = srcSize, minY = srcSize, maxX = -1, maxY = -1;
        for (int y = 0; y < srcSize; y++)
        {
            int row = y * srcSize;
            for (int x = 0; x < srcSize; x++)
            {
                if (src[row + x].a > 2)
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }
        if (maxX < 0)
        {
            error = "nothing was rendered (the object may be outside of the camera view or fully transparent).";
            return null;
        }

        int cropW = maxX - minX + 1;
        int cropH = maxY - minY + 1;
        int side = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(cropW, cropH) * (1f + 2f * margin)));
        int offsetX = (side - cropW) / 2;
        int offsetY = (side - cropH) / 2;
        double scale = (double)side / size;

        var output = new Color32[size * size];
        for (int ty = 0; ty < size; ty++)
        {
            double y0 = ty * scale, y1 = (ty + 1) * scale;
            for (int tx = 0; tx < size; tx++)
            {
                double x0 = tx * scale, x1 = (tx + 1) * scale;
                double r = 0, g = 0, b = 0, a = 0;

                for (int cy = (int)Math.Floor(y0); cy < (int)Math.Ceiling(y1); cy++)
                {
                    double wy = Math.Min(y1, cy + 1) - Math.Max(y0, cy);
                    int sy = cy - offsetY + minY;
                    if (sy < minY || sy > maxY) continue;
                    for (int cx = (int)Math.Floor(x0); cx < (int)Math.Ceiling(x1); cx++)
                    {
                        int sx = cx - offsetX + minX;
                        if (sx < minX || sx > maxX) continue;
                        double w = wy * (Math.Min(x1, cx + 1) - Math.Max(x0, cx));
                        Color32 p = src[sy * srcSize + sx];
                        r += p.r * w; g += p.g * w; b += p.b * w; a += p.a * w;
                    }
                }

                double area = scale * scale;
                a /= area; r /= area; g /= area; b /= area;   // premultiplied average
                if (a > 0.5)
                {
                    double k = 255.0 / a;                       // back to straight alpha
                    output[ty * size + tx] = new Color32(
                        (byte)Math.Min(255, r * k), (byte)Math.Min(255, g * k), (byte)Math.Min(255, b * k), (byte)Math.Min(255, Math.Round(a)));
                }
                else
                {
                    output[ty * size + tx] = new Color32(0, 0, 0, 0);
                }
            }
        }

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.SetPixels32(output);
        texture.Apply();
        return texture;
    }
}
