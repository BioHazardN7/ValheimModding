using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// The pictures for the loading screen of a journey through a portal.
    ///
    /// They are the files Assets/BG_&lt;Biome&gt;_&lt;Index&gt;.jpg, built into the DLL when the project is compiled, for example
    /// BG_DeepNorth_0.jpg or BG_DeepNorth_447.jpg. The biome is one of the masks Ashlands, BlackForest, DeepNorth, Meadows,
    /// Mountain, Swamp, Plains, Mistlands and Misk; Misk is for every other place (the ocean, the edge of the world) and is
    /// also used when a biome has no picture. The index only tells the files of a biome apart, so there can be one picture
    /// of a biome or a hundred, with any numbers. A random one is taken each time.
    /// </summary>
    internal static class LoadingBackgrounds
    {
        /// <summary>The mask for every place that is not one of the eight biomes, and for a biome that has no pictures.</summary>
        internal const string FallbackMask = "Misk";

        // The pictures that are kept decoded at the same time. The rest is decoded again when it is needed.
        private const int CacheSize = 8;

        // BG_<mask>_<index>.jpg
        private static readonly Regex NamePattern = new Regex(@"^BG_([A-Za-z]+)_(\d+)\.jpe?g$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // The files of every mask, found once among the built-in files.
        private static Dictionary<string, List<string>> _catalog;

        // The file taken last for a mask, so that the same picture does not come twice in a row (when there is a choice).
        private static readonly Dictionary<string, string> LastPicked = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // The decoded pictures, the longest unused first in CacheOrder.
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<string> CacheOrder = new List<string>();

        /// <summary>The name of the mask for a biome: one of the eight biomes, or Misk for everything else (also for several biomes at once).</summary>
        internal static string MaskOf(Heightmap.Biome biome)
        {
            switch (biome)
            {
                case Heightmap.Biome.AshLands: return "Ashlands";
                case Heightmap.Biome.BlackForest: return "BlackForest";
                case Heightmap.Biome.DeepNorth: return "DeepNorth";
                case Heightmap.Biome.Meadows: return "Meadows";
                case Heightmap.Biome.Mountain: return "Mountain";
                case Heightmap.Biome.Swamp: return "Swamp";
                case Heightmap.Biome.Plains: return "Plains";
                case Heightmap.Biome.Mistlands: return "Mistlands";
                default: return FallbackMask;
            }
        }

        /// <summary>
        /// A random picture of the mask, or of Misk when the mask has none. Null when there are no pictures at all,
        /// or the picked file cannot be read.
        /// </summary>
        internal static Sprite Pick(string mask)
        {
            Dictionary<string, List<string>> catalog = Catalog();
            if (!catalog.TryGetValue(mask, out List<string> files) || files.Count == 0)
            {
                mask = FallbackMask;
                if (!catalog.TryGetValue(mask, out files) || files.Count == 0) { return null; }
            }

            int index = UnityEngine.Random.Range(0, files.Count);
            if (files.Count > 1 && LastPicked.TryGetValue(mask, out string last) && files[index] == last)
            {
                // The same one again: take another one of the rest instead (adding 1..Count-1 never gives the same index).
                index = (index + 1 + UnityEngine.Random.Range(0, files.Count - 1)) % files.Count;
            }

            LastPicked[mask] = files[index];
            return Load(files[index]);
        }

        /// <summary>
        /// A round copy of a picture: the middle of it, cut to a square, at the given size, with its edge fading out over
        /// <paramref name="softEdge"/> (a fraction of the radius). It is made for the picture "inside the swirl".
        /// The caller destroys the sprite and its texture when it is done with them.
        /// </summary>
        internal static Sprite Circle(Sprite source, int size, float softEdge)
        {
            Texture2D texture = source.texture;
            int side = Mathf.Min(texture.width, texture.height);
            Vector2 scale = new Vector2((float)side / texture.width, (float)side / texture.height);
            Vector2 offset = new Vector2((1f - scale.x) / 2f, (1f - scale.y) / 2f);

            RenderTexture target = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            try
            {
                // A blit works for any texture, and takes just the middle square of the picture.
                Graphics.Blit(texture, target, scale, offset);
                RenderTexture.active = target;

                Texture2D copy = new Texture2D(size, size, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                Color32[] pixels = copy.GetPixels32();

                float edge = Mathf.Max(0.001f, softEdge);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        // The distance from the middle: 0 in the middle, 1 on the edge of the circle.
                        float dx = (x + 0.5f) / size * 2f - 1f;
                        float dy = (y + 0.5f) / size * 2f - 1f;
                        float distance = Mathf.Sqrt(dx * dx + dy * dy);

                        Color32 pixel = pixels[y * size + x];
                        pixel.a = (byte)Mathf.RoundToInt(Mathf.Clamp01((1f - distance) / edge) * 255f);
                        pixels[y * size + x] = pixel;
                    }
                }

                copy.SetPixels32(pixels);
                copy.Apply(false, true);
                copy.name = source.name + "_circle";
                return Sprite.Create(copy, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        // ---- Files --------------------------------------------------------------------------------

        // The built-in BG_ files by mask (letter case ignored), each list in the order of the indices.
        private static Dictionary<string, List<string>> Catalog()
        {
            if (_catalog != null) { return _catalog; }

            _catalog = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in PortalAssets.Files())
            {
                Match match = NamePattern.Match(file);
                if (!match.Success) { continue; }

                string mask = match.Groups[1].Value;
                if (!_catalog.TryGetValue(mask, out List<string> files))
                {
                    files = new List<string>();
                    _catalog[mask] = files;
                }
                files.Add(file);
            }

            foreach (List<string> files in _catalog.Values) { files.Sort(CompareByIndex); }
            return _catalog;
        }

        // BG_Meadows_2 comes before BG_Meadows_10 (numbers, not text).
        private static int CompareByIndex(string a, string b)
        {
            int indexA = int.Parse(NamePattern.Match(a).Groups[2].Value);
            int indexB = int.Parse(NamePattern.Match(b).Groups[2].Value);
            return indexA.CompareTo(indexB);
        }

        // The picture of a file, decoded once and kept for a while.
        private static Sprite Load(string file)
        {
            if (Cache.TryGetValue(file, out Sprite known) && known != null)
            {
                CacheOrder.Remove(file);
                CacheOrder.Add(file); // used now: the last to be dropped
                return known;
            }

            byte[] data = PortalAssets.Read(file);
            if (data == null) { return null; }

            // Not readable from the CPU afterwards: the picture only lives on the graphics card.
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            if (!ImageIO.LoadImage(texture, data, true))
            {
                UnityEngine.Object.Destroy(texture);
                return null;
            }

            texture.name = System.IO.Path.GetFileNameWithoutExtension(file);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            sprite.name = texture.name;

            Cache[file] = sprite;
            CacheOrder.Add(file);

            // Too many pictures kept: drop the one that has not been used for the longest time.
            while (CacheOrder.Count > CacheSize)
            {
                string oldest = CacheOrder[0];
                CacheOrder.RemoveAt(0);
                if (Cache.TryGetValue(oldest, out Sprite old))
                {
                    Cache.Remove(oldest);
                    if (old != null)
                    {
                        UnityEngine.Object.Destroy(old.texture);
                        UnityEngine.Object.Destroy(old);
                    }
                }
            }
            return sprite;
        }
    }
}
