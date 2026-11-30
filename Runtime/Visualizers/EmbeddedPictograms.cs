// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

using System;
using System.IO;
using UnityEngine;

namespace TestHelper.UI.Visualizers
{
    /// <summary>
    /// Built-in pictograms of <see cref="DefaultDebugVisualizer"/>, embedded as base64 strings of the PNG files in the <c>Resources~</c> folder of this package.
    /// </summary>
    /// <remarks>
    /// Why not assets under a <c>Resources</c> folder? They ship in every player build, including release builds that exclude this assembly by its define constraints.
    /// </remarks>
    internal static class EmbeddedPictograms
    {
        internal const string BasePath = "com.nowsprinting.test-helper.ui";

        internal const string Eye =
            "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAQAAAAAYLlVAAAAbklEQVR42u3V0QnAIAwFQPefx/0s9K8gbTG2RriXAXIBTUora6sAAAAAAAAAAAAAAADsCujnB8C7fATopJ6JIALt6yWjhPD0N4A2D/DYfpwAsMkbSPALEuyBBJswxS1wjgEAAAAAAAAAAAAAptcBDSr1CmPhCVQAAAAASUVORK5CYII=";

        internal const string EyeSlash =
            "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAQAAAAAYLlVAAAAyElEQVR42u3YQQ6AIAxEUe5/Hu6niS6MiZo2nU9dDK5MSnzWgsDYRu81DDDAAAMMMMCAQNDWCzhbG+BqzRnACLEaAAmxMJAQDcQI8VCIkAlGCLlwgJDtICfku3y1pRkQQYoPn0erIMrvPucrApqIxFkoJF9DKH39t7tlgDuBBGRHgLwGHgkf9Q+Mgh/MAz+YCZE/gnJxsTQDMoJ6kYkXoZxAbDagiQgiUJvOMIHbeAcJ5OFDiMCefzRnIHS64kMqAwwwwAADDNgB4dRtr9V2+qAAAAAASUVORK5CYII=";

        internal const string HandSlash =
            "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAQAAAAAYLlVAAAA7ElEQVR42u3YQQ6FMAgEUO5/Hu833yWJFaEykp+MroxNeKW22Bps9jYBBBBAAAEEECDRCA9vwQUgDIGH968BWITwT3TAlRA9bQxJ7hvwYWJAOSO5Zp4wAnCE4wjyQQT4LOQHpHkhGgdYGYD+pTgCrCdsey3A7ZzYGo4ywM2CNaXU/71qGF+uzYltWoorANRmQ7a3FQDy/a8Uo2L47GqwW4qawlerIWYAxgv/NwCbBxgn/Lty/DnA5gE2+Q2QCDwAWABL10KwABHifkNH2J5HKQftl2yDN3ZAkSJwzz+GM5DamuiQSgABBBBAAAF+OYZCYWOZpRgAAAAASUVORK5CYII=";

        internal const string Lock =
            "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAQAAAAAYLlVAAAAc0lEQVR42u3XQQ6AIAwEQP7/aTybYEJBquhsj3voHAiEUsuzUwAAAAAAAAAAdgackwxoJw1wnRRAa90wYXx9pFkAiHc3AWoHoK4HjPcAABOAeAD+AZh+nOcAvS3Ad88AwAsAbsJEgM8pAAAAAAAAAMCiOQCmTaVKFiWI5wAAAABJRU5ErkJggg==";

        internal const string Ripple =
            "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAQAAAAAYLlVAAABpUlEQVR42u3WO2vCUBQH8HawCG5VkA6ii64uWlzcG6hDUQpZdRAHDdGCLmpBCIIgCBGKILTUwY+i+LgkKiFgUUM1UULFxcfWboroUrgphXPG8+fCj/u+uPzjugAAAAAAAAAAAAAAAAAAAPD7oWazzxePJ5MkabFoDnA6KxWExuPPn5Iknq9WnU4NAdEoxylKs8myT0+xWLHYaCwWHBePawSIRBRlOKRpnW7fo2lRVNVUSgOAzcZxonh3d9z3ens9UXS7sQNYdrN5fj6VUNRq9fqKGWAwdDo8fzj5h9VqIXR9jRVAELL89nYufXmZTh8esAJCIVVNp8+lND2fUxRWAEmqai53Lk0ksANcrtns/f1cWi7LMkFg3oTdbrttNJ7OGo3B4OYG8zEsFKZThjmVZDKSVC5jvwesVoQkKRg87j8+Tiadjt2uwVV8fy8IHx/5/H4h9PpsdjAYjUhSo8coEEDo64vna7VcjmHq9X5/vRaEcFjD59hkYhiOWy53u+1WVREqlRwOzT8kV1e3tz6f3+/xwJ8QAAAAAAAAAAAAAAAAAPjXgG9o4cAbIpMG8AAAAABJRU5ErkJggg==";

        /// <summary>
        /// Creates a sprite from the embedded pictogram of the built-in path.
        /// The caller owns the sprite and its texture, and must destroy both.
        /// </summary>
        /// <param name="path">Path given to a <c>*PictPath</c> property of <see cref="DefaultDebugVisualizer"/></param>
        /// <returns>The sprite, or <c>null</c> if the path is not a built-in path</returns>
        internal static Sprite CreateSprite(string path)
        {
            string base64;
            switch (path)
            {
                case BasePath + "/eye":
                    base64 = Eye;
                    break;
                case BasePath + "/eye_slash":
                    base64 = EyeSlash;
                    break;
                case BasePath + "/hand_slash":
                    base64 = HandSlash;
                    break;
                case BasePath + "/lock":
                    base64 = Lock;
                    break;
                case BasePath + "/ripple":
                    base64 = Ripple;
                    break;
                default:
                    return null;
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            // Why not markNonReadable? The tests read a pixel to verify that the transparency of the PNG file is kept.
            texture.LoadImage(Convert.FromBase64String(base64));
            texture.wrapMode = TextureWrapMode.Clamp;

            var rect = new Rect(0, 0, texture.width, texture.height);
            var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f);
            sprite.name = Path.GetFileName(path);
            return sprite;
        }
    }
}
