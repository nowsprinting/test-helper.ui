// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

using System;
using System.IO;
using NUnit.Framework;
using TestHelper.UI.Visualizers;
using UnityEditor.PackageManager;

namespace TestHelper.UI.Editor.Visualizers
{
    [TestFixture]
    public class EmbeddedPictogramsTest
    {
        private static readonly TestCaseData[] s_pictograms =
        {
            new TestCaseData("eye.png", EmbeddedPictograms.Eye).SetName("{m}(eye.png)"),
            new TestCaseData("eye_slash.png", EmbeddedPictograms.EyeSlash).SetName("{m}(eye_slash.png)"),
            new TestCaseData("hand_slash.png", EmbeddedPictograms.HandSlash).SetName("{m}(hand_slash.png)"),
            new TestCaseData("lock.png", EmbeddedPictograms.Lock).SetName("{m}(lock.png)"),
            new TestCaseData("ripple.png", EmbeddedPictograms.Ripple).SetName("{m}(ripple.png)"),
        };

        private static void IgnoreUnlessPngFilesExist(string directory)
        {
            // Why not Assume.That? An inconclusive result reads as a failure, and an installed package lacks the folder by design.
            if (!Directory.Exists(directory))
            {
                Assert.Ignore("The published package includes Tests/ but not Resources~/, " +
                              "so an installed package has no PNG files to compare with.");
            }
        }

        [TestCaseSource(nameof(s_pictograms))]
        public void EmbeddedPictogramConstant_IsBase64OfPngFile(string fileName, string actual)
        {
            var packagePath = PackageInfo.FindForAssembly(typeof(EmbeddedPictograms).Assembly).resolvedPath;
            var directory = Path.Combine(packagePath, "Resources~");
            IgnoreUnlessPngFilesExist(directory);

            var expected = Convert.ToBase64String(File.ReadAllBytes(Path.Combine(directory, fileName)));
            Assert.That(actual, Is.EqualTo(expected));
        }
    }
}
