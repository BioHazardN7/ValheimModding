using System;
using System.Reflection;
using UnityEngine;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// PNG loading and saving. These two Unity methods live in UnityEngine.ImageConversionModule, which is built
    /// for netstandard 2.1 and cannot be referenced from this project (it targets netstandard 2.0), so they are
    /// called through reflection. The module is always there in the game.
    /// </summary>
    internal static class ImageIO
    {
        // The class of Unity's image conversion module, found by name at run time (see the note above).
        private static readonly Type ImageConversion =
            Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule");

        // The methods, looked up once.
        private static MethodInfo _load;
        private static MethodInfo _encode;

        /// <summary>Texture2D.LoadImage(bytes, markNonReadable): false when the data is not a valid image.</summary>
        internal static bool LoadImage(Texture2D texture, byte[] data, bool markNonReadable)
        {
            if (_load == null)
            {
                _load = ImageConversion?.GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });
                if (_load == null) { throw new InvalidOperationException("ImageConversion.LoadImage was not found."); }
            }
            return (bool)_load.Invoke(null, new object[] { texture, data, markNonReadable });
        }

        /// <summary>Texture2D.EncodeToPNG().</summary>
        internal static byte[] EncodeToPNG(Texture2D texture)
        {
            if (_encode == null)
            {
                _encode = ImageConversion?.GetMethod("EncodeToPNG", new[] { typeof(Texture2D) });
                if (_encode == null) { throw new InvalidOperationException("ImageConversion.EncodeToPNG was not found."); }
            }
            return (byte[])_encode.Invoke(null, new object[] { texture });
        }
    }
}
