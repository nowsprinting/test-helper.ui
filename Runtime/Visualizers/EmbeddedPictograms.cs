// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

using UnityEngine;

namespace TestHelper.UI.Visualizers
{
    /// <summary>
    /// Built-in pictograms of <see cref="DefaultDebugVisualizer"/>, embedded as base64 strings of the PNG files in the <c>Resources~</c> folder of this package.
    /// </summary>
    internal static class EmbeddedPictograms
    {
        internal const string Eye = "";
        internal const string EyeSlash = "";
        internal const string HandSlash = "";
        internal const string Lock = "";
        internal const string Ripple = "";

        /// <summary>
        /// Creates a sprite from the embedded pictogram of the built-in path.
        /// The caller owns the sprite and its texture, and must destroy both.
        /// </summary>
        /// <param name="path">Path given to a <c>*PictPath</c> property of <see cref="DefaultDebugVisualizer"/></param>
        /// <returns>The sprite, or <c>null</c> if the path is not a built-in path</returns>
        internal static Sprite CreateSprite(string path)
        {
            return null;
        }
    }
}
