// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

// Test-basis: https://github.com/nowsprinting/test-helper.ui/issues/351

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using TestHelper.Attributes;
using TestHelper.Constraints;
using TestHelper.RuntimeInternals;
using TestHelper.UI.Extensions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Is = TestHelper.Constraints.Is;

namespace TestHelper.UI.Visualizers
{
    [TestFixture]
    public class DefaultDebugVisualizerTest
    {
        private const string TestScenePath = "../../Scenes/Canvas.unity";
        private const float TestTimeScale = 5.0f; // Speed up time to shorten the test duration
        private const string BuiltInBasePath = "com.nowsprinting.test-helper.ui";
        private const string NotExistPath = "TestHelper.UI.Tests/not_exist";
        private static readonly string[] s_builtInPictNames = { "eye", "eye_slash", "hand_slash", "lock", "ripple" };
        private readonly List<GameObject> _referenceObjects = new List<GameObject>();
        private DefaultDebugVisualizer _sut;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            _sut = new DefaultDebugVisualizer();
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            _sut.Dispose();
        }

        [SetUp]
        public async Task SetUp()
        {
            var finder = new GameObjectFinder(0.1d);
            var canvas = await finder.FindByNameAsync("Canvas", reachable: false);
            // Note: CanvasScaler settings: Scale With Screen Size, Reference Resolution: 640x480, Match Width Or Height: 0

            // Create reference images and screen points
            _referenceObjects.Clear();
            var anchoredPositions = new[]
            {
                new Vector2(-200, -100),
                new Vector2(-200, 100),
                new Vector2(200, -100),
                new Vector2(200, 100)
            };
            foreach (var anchoredPosition in anchoredPositions)
            {
                var image = new GameObject(null, typeof(Image));
                image.transform.SetParent(canvas.GameObject.transform, false);
                image.GetComponent<Image>().color = Color.gray;
                image.GetComponent<RectTransform>().anchoredPosition = anchoredPosition;
                image.GetComponent<RectTransform>().sizeDelta = new Vector2(160, 30); // same as a Button's default
                _referenceObjects.Add(image);
            }
        }

        [TearDown]
        public async Task TearDown()
        {
            await UniTask.WaitUntil(() => ObjectExtensions.FindObjectsByType<FadeOutBehaviour>().Length == 0)
                .Timeout(TimeSpan.FromSeconds(_sut.IndicatorLifetime * 3),
                    DelayType.UnscaledDeltaTime); // Not scaled time: it never fires at Time.timeScale = 0.
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public async Task ShowNotReachableIndicator_Horizontal(
            [Values(GameViewResolution.FullHD, GameViewResolution.WQVGA, GameViewResolution.VGA)]
            GameViewResolution resolution)
        {
            var (width, height, name) = resolution.GetParameter();
            GameViewControlHelper.SetResolution(width, height, name);
            await UniTask.NextFrame();

            foreach (var reference in _referenceObjects)
            {
                var screenPoint = RectTransformUtility.WorldToScreenPoint(null, reference.transform.position);
                _sut.ShowNotReachableIndicator(screenPoint, reference);
            }

            AssertShowsNotReachableIndicator();
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public async Task ShowNotReachableIndicator_Vertical(
            [Values(GameViewResolution.FullHD, GameViewResolution.WQVGA, GameViewResolution.VGA)]
            GameViewResolution resolution)
        {
            var (width, height, name) = resolution.GetParameter();
            GameViewControlHelper.SetResolution(height, width, $"{name} Portrait");
            await UniTask.NextFrame();

            foreach (var reference in _referenceObjects)
            {
                var screenPoint = RectTransformUtility.WorldToScreenPoint(null, reference.transform.position);
                _sut.ShowNotReachableIndicator(screenPoint, reference);
            }

            AssertShowsNotReachableIndicator();
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public void ShowNotReachableIndicator_IndicatorIsShown()
        {
            var screenPoint = RectTransformUtility.WorldToScreenPoint(null, _referenceObjects[0].transform.position);
            _sut.ShowNotReachableIndicator(screenPoint);

            AssertShowsNotReachableIndicator();
        }

        private static void AssertShowsNotReachableIndicator()
        {
            var indicator = GameObject.Find("Indicator");
            Assert.That(indicator, Is.Not.Null);

            var image = indicator.GetComponent<Image>();
            Assert.That(image, Is.Not.Null);
            Assert.That(image.sprite.name, Is.EqualTo("eye_slash"));
            Assert.That(image.raycastTarget, Is.False);
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public void ShowNotReachableIndicator_WithBlocker_BlockerIndicatorIsShown()
        {
            var blocker = _referenceObjects[0];
            var screenPoint = RectTransformUtility.WorldToScreenPoint(null, blocker.transform.position);
            _sut.ShowNotReachableIndicator(screenPoint, blocker);

            var indicator = GameObject.Find("Blocker Indicator");
            var image = indicator.GetComponent<Image>();
            Assert.That(image.raycastTarget, Is.False);
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public async Task ShowNotReachableIndicator_AfterLifetime_IndicatorIsDeactivated()
        {
            var screenPoint = RectTransformUtility.WorldToScreenPoint(null, _referenceObjects[0].transform.position);
            _sut.ShowNotReachableIndicator(screenPoint);

            var indicator = GameObject.Find("Indicator");
            await UniTask.WaitUntil(() => !indicator.activeInHierarchy)
                .Timeout(TimeSpan.FromSeconds(_sut.IndicatorLifetime * 3));
            Assert.That(indicator.activeInHierarchy, Is.False);
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public async Task ShowNotReachableIndicator_AfterLifetime_BlockIndicatorIsDeactivated()
        {
            var blocker = _referenceObjects[0];
            var screenPoint = RectTransformUtility.WorldToScreenPoint(null, blocker.transform.position);
            _sut.ShowNotReachableIndicator(screenPoint, blocker);

            var indicator = GameObject.Find("Blocker Indicator");
            await UniTask.WaitUntil(() => !indicator.activeInHierarchy)
                .Timeout(TimeSpan.FromSeconds(_sut.IndicatorLifetime * 3));
            Assert.That(indicator.activeInHierarchy, Is.False);
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public async Task ShowNotReachableIndicator_CalledAfterReturn_IndicatorIsReused()
        {
            var screenPoint = RectTransformUtility.WorldToScreenPoint(null, _referenceObjects[0].transform.position);
            _sut.ShowNotReachableIndicator(screenPoint);

            var firstIndicator = GameObject.Find("Indicator");
            await UniTask.WaitUntil(() => !firstIndicator.activeInHierarchy)
                .Timeout(TimeSpan.FromSeconds(_sut.IndicatorLifetime * 3)); // wait for return to the pool

            _sut.ShowNotReachableIndicator(screenPoint);
            var secondIndicator = GameObject.Find("Indicator");
            Assert.That(secondIndicator, Is.SameAs(firstIndicator)); // latest indicator is reused
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public async Task ShowNotReachableIndicator_CalledAfterReturn_BlockerIndicatorIsReused()
        {
            var blocker = _referenceObjects[0];
            var screenPoint = RectTransformUtility.WorldToScreenPoint(null, blocker.transform.position);
            _sut.ShowNotReachableIndicator(screenPoint, blocker);

            var firstIndicator = GameObject.Find("Blocker Indicator");
            await UniTask.WaitUntil(() => !firstIndicator.activeInHierarchy)
                .Timeout(TimeSpan.FromSeconds(_sut.IndicatorLifetime * 3)); // wait for return to the pool

            _sut.ShowNotReachableIndicator(screenPoint, blocker);
            var secondIndicator = GameObject.Find("Blocker Indicator");
            Assert.That(secondIndicator, Is.SameAs(firstIndicator)); // latest indicator is reused
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public void ShowNotInteractableIndicator_IndicatorIsShown()
        {
            var target = _referenceObjects[0];
            _sut.ShowNotInteractableIndicator(target);

            var indicator = GameObject.Find("Indicator");
            Assert.That(indicator.GetComponent<Image>().sprite.name, Is.EqualTo("hand_slash"));
            Assert.That(indicator.GetComponent<Image>().raycastTarget, Is.False);
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public async Task ShowNotInteractableIndicator_AfterLifetime_IndicatorIsDeactivated()
        {
            var target = _referenceObjects[0];
            _sut.ShowNotInteractableIndicator(target);

            var indicator = GameObject.Find("Indicator");
            await UniTask.WaitUntil(() => !indicator.activeInHierarchy)
                .Timeout(TimeSpan.FromSeconds(_sut.IndicatorLifetime * 3));
            Assert.That(indicator.activeInHierarchy, Is.False);
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public void ShowIgnoredIndicator_IndicatorIsShown()
        {
            var target = _referenceObjects[0];
            _sut.ShowIgnoredIndicator(target);

            var indicator = GameObject.Find("Indicator");
            Assert.That(indicator.GetComponent<Image>().sprite.name, Is.EqualTo("lock"));
            Assert.That(indicator.GetComponent<Image>().raycastTarget, Is.False);
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public async Task ShowIgnoredIndicator_AfterLifetime_IndicatorIsDeactivated()
        {
            var target = _referenceObjects[0];
            _sut.ShowIgnoredIndicator(target);

            var indicator = GameObject.Find("Indicator");
            await UniTask.WaitUntil(() => !indicator.activeInHierarchy)
                .Timeout(TimeSpan.FromSeconds(_sut.IndicatorLifetime * 3));
            Assert.That(indicator.activeInHierarchy, Is.False);
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public async Task ShowPointerOperationEffect_IndicatorIsShown(
            [Values(GameViewResolution.FullHD, GameViewResolution.WQVGA, GameViewResolution.VGA)]
            GameViewResolution resolution)
        {
            var (width, height, name) = resolution.GetParameter();
            GameViewControlHelper.SetResolution(width, height, name);
            await UniTask.NextFrame();

            _sut.ShowPointerOperationEffect(_referenceObjects[0]);

            var ripple = GameObject.Find("Ripple");
            Assert.That(ripple.GetComponent<Image>().sprite.name, Is.EqualTo("ripple"));
            Assert.That(ripple.GetComponent<Image>().raycastTarget, Is.False);
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public async Task ShowPointerOperationEffect_AfterLifetime_IndicatorIsDeactivated()
        {
            _sut.ShowPointerOperationEffect(_referenceObjects[0]);

            var ripple = GameObject.Find("Ripple");
            await UniTask.WaitUntil(() => !ripple.activeInHierarchy)
                .Timeout(TimeSpan.FromSeconds(_sut.IndicatorLifetime * 3));

            Assert.That(ripple.activeInHierarchy, Is.False);
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(0f)]
        public async Task ShowPointerOperationEffect_TimeScaleIsZero_IndicatorIsDeactivated()
        {
            _sut.ShowPointerOperationEffect(_referenceObjects[0]);

            var ripple = GameObject.Find("Ripple");
            await UniTask.WaitUntil(() => !ripple.activeInHierarchy)
                .Timeout(TimeSpan.FromSeconds(_sut.IndicatorLifetime * 3),
                    DelayType.UnscaledDeltaTime); // Not scaled time: it never fires at Time.timeScale = 0.

            Assert.That(ripple.activeInHierarchy, Is.False);
        }

#if UNITY_6000_4_OR_NEWER
        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        [Category("IgnoreCI")]
        public async Task ShowPointerOperationEffect_CalledAfterReturn_IndicatorIsReused()
        {
            _sut.ShowPointerOperationEffect(_referenceObjects[0]);
            await UniTask.WaitUntil(() => ObjectExtensions.FindObjectsByType<SpreadBehaviour>().Length == 0)
                .Timeout(TimeSpan.FromSeconds(_sut.IndicatorLifetime * 3)); // wait for return to the pool

            _sut.ShowPointerOperationEffect(_referenceObjects[1]);

            var rippleCount = GameObject.FindObjectsByType<SpreadBehaviour>(FindObjectsInactive.Include).Length;
            Assert.That(rippleCount, Is.EqualTo(3)); // reused (not 6)
        }
#endif

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public async Task ShowPointerOperationEffect_Disposed_ThrowsInvalidOperationException()
        {
            // Waiting for a condition is not possible here: Dispose must land while ripples are still scheduled,
            // and a scheduled ripple has no observable state until it throws. The fixed fractions of the lifetime
            // encode that window.
#pragma warning disable UTF4004
            using (var sut = new DefaultDebugVisualizer())
            {
                sut.ShowPointerOperationEffect(_referenceObjects[0]);
                await UniTask.Delay(TimeSpan.FromSeconds(sut.IndicatorLifetime * 0.5f)); // dispose midway
            }

            LogAssert.Expect(LogType.Exception, "InvalidOperationException: Visualizer instance has been disposed.");

            await UniTask.Delay(TimeSpan.FromSeconds(_sut.IndicatorLifetime * 0.5f)); // wait for end of life
#pragma warning restore UTF4004
        }

        private static void AssertSpriteCreatedFromEmbeddedData(Sprite sprite, string expectedName)
        {
            Assert.That(sprite.name, Is.EqualTo(expectedName), "name");
            Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(64, 64)), "size");
            Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Bilinear), "filter mode");
            Assert.That(sprite.texture.wrapMode, Is.EqualTo(TextureWrapMode.Clamp), "wrap mode");
            Assert.That(sprite.texture.mipmapCount, Is.EqualTo(1), "mipmap count");
            Assert.That(sprite.pixelsPerUnit, Is.EqualTo(100f), "pixels per unit");
            Assert.That(sprite.pivot, Is.EqualTo(new Vector2(32, 32)), "pivot");
        }

        [TestCaseSource(nameof(s_builtInPictNames))]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        [Category("Acceptance")]
        public void ShowNotReachableIndicator_BuiltInPath_ShowsSpriteCreatedFromEmbeddedData(string name)
        {
            using (var sut = new DefaultDebugVisualizer())
            {
                sut.NotReachablePictPath = $"{BuiltInBasePath}/{name}";
                sut.ShowNotReachableIndicator(Vector2.zero);

                var sprite = GameObject.Find("Indicator").GetComponent<Image>().sprite;
                AssertSpriteCreatedFromEmbeddedData(sprite, name);
            }
        }

        [TestCaseSource(nameof(s_builtInPictNames))]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        [Category("Acceptance")]
        public void ShowNotInteractableIndicator_BuiltInPath_ShowsSpriteCreatedFromEmbeddedData(string name)
        {
            using (var sut = new DefaultDebugVisualizer())
            {
                sut.NotInteractablePictPath = $"{BuiltInBasePath}/{name}";
                sut.ShowNotInteractableIndicator(_referenceObjects[0]);

                var sprite = GameObject.Find("Indicator").GetComponent<Image>().sprite;
                AssertSpriteCreatedFromEmbeddedData(sprite, name);
            }
        }

        [TestCaseSource(nameof(s_builtInPictNames))]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        [Category("Acceptance")]
        public void ShowIgnoredIndicator_BuiltInPath_ShowsSpriteCreatedFromEmbeddedData(string name)
        {
            using (var sut = new DefaultDebugVisualizer())
            {
                sut.IgnoredPictPath = $"{BuiltInBasePath}/{name}";
                sut.ShowIgnoredIndicator(_referenceObjects[0]);

                var sprite = GameObject.Find("Indicator").GetComponent<Image>().sprite;
                AssertSpriteCreatedFromEmbeddedData(sprite, name);
            }
        }

        [TestCaseSource(nameof(s_builtInPictNames))]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        [Category("Acceptance")]
        public void ShowPointerOperationEffect_BuiltInPath_ShowsSpriteCreatedFromEmbeddedData(string name)
        {
            using (var sut = new DefaultDebugVisualizer())
            {
                sut.RipplePictPath = $"{BuiltInBasePath}/{name}";
                sut.RippleCount = 1; // a ripple scheduled after Dispose throws
                sut.ShowPointerOperationEffect(_referenceObjects[0]);

                var ripple = GameObject.Find("Ripple");
                AssertSpriteCreatedFromEmbeddedData(ripple.GetComponent<Image>().sprite, name);

                // Dispose leaves the GameObject of the overlay canvas, and a leftover ripple breaks the test that counts ripples.
                UnityEngine.Object.Destroy(ripple.transform.parent.gameObject);
            }
        }

        [TestCase("eye")]
        [TestCase("eye_slash")]
        [TestCase("hand_slash")]
        [TestCase("lock")]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public void ShowNotReachableIndicator_BuiltInPath_ShowsSpriteKeepingTransparencyOfPng(string name)
        {
            using (var sut = new DefaultDebugVisualizer())
            {
                sut.NotReachablePictPath = $"{BuiltInBasePath}/{name}";
                sut.ShowNotReachableIndicator(Vector2.zero);

                var sprite = GameObject.Find("Indicator").GetComponent<Image>().sprite;
                Assert.That(sprite.texture.GetPixel(0, 0).a, Is.EqualTo(0f)); // fully transparent in the PNG file
            }
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public void ShowNotReachableIndicator_OtherPathWithoutSpriteInResources_LogsWarning()
        {
            using (var sut = new DefaultDebugVisualizer { NotReachablePictPath = NotExistPath })
            {
                sut.ShowNotReachableIndicator(Vector2.zero);
            }

            LogAssert.Expect(LogType.Warning, new Regex("InvalidOperationException"));
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public void ShowNotInteractableIndicator_OtherPathWithoutSpriteInResources_LogsWarning()
        {
            using (var sut = new DefaultDebugVisualizer { NotInteractablePictPath = NotExistPath })
            {
                sut.ShowNotInteractableIndicator(_referenceObjects[0]);
            }

            LogAssert.Expect(LogType.Warning, new Regex("InvalidOperationException"));
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        public void ShowIgnoredIndicator_OtherPathWithoutSpriteInResources_LogsWarning()
        {
            using (var sut = new DefaultDebugVisualizer { IgnoredPictPath = NotExistPath })
            {
                sut.ShowIgnoredIndicator(_referenceObjects[0]);
            }

            LogAssert.Expect(LogType.Warning, new Regex("InvalidOperationException"));
        }

        [Test]
        [LoadScene(TestScenePath)]
        [TimeScale(TestTimeScale)]
        [Category("Acceptance")]
        public async Task Dispose_SpritesCreatedFromEmbeddedData_DestroysSpritesAndTextures()
        {
            // RippleCount is 1 because a ripple scheduled after Dispose throws.
            var sut = new DefaultDebugVisualizer { RippleCount = 1 };
            sut.ShowNotReachableIndicator(Vector2.zero);
            sut.ShowNotInteractableIndicator(_referenceObjects[0]);
            sut.ShowIgnoredIndicator(_referenceObjects[0]);
            sut.ShowPointerOperationEffect(_referenceObjects[0]);
            var indicators = ObjectExtensions.FindObjectsByType<FadeOutBehaviour>();
            var sprites = indicators.Select(x => x.GetComponent<Image>().sprite).ToArray();
            var textures = sprites.Select(x => x.texture).ToArray();
            Assume.That(sprites, Has.Length.EqualTo(4));

            sut.Dispose();
            await UniTask.NextFrame(); // Object.Destroy takes effect at the end of the frame

            Assert.That(sprites, Has.All.Destroyed(), "sprites");
            Assert.That(textures, Has.All.Destroyed(), "textures");

            // Dispose leaves the GameObject of the overlay canvas, and a leftover ripple breaks the test that counts ripples.
            UnityEngine.Object.Destroy(indicators[0].transform.parent.gameObject);
        }
    }
}
