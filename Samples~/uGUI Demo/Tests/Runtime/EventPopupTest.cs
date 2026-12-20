// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

// Test-basis: https://github.com/nowsprinting/test-helper.ui/issues/351

using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using TestHelper.Attributes;
using TestHelper.UI.GameObjectMatchers;
using TestHelper.UI.Operators;
using UnityEngine.UI;

// ReSharper disable once CheckNamespace -- namespace mirrors the package's own scheme, not the Assets/Samples/<name>/<version> import path Unity generates locally
namespace TestHelper.UI.Samples.UguiDemo
{
    [TestFixture]
    public class EventPopupTest
    {
        private const string ScenePath = "../../Scenes/uGUIDemo.unity";
        private readonly GameObjectFinder _finder = new GameObjectFinder();

        [SetUp]
        public async Task SetUpAsync()
        {
            var matcher = new ComponentMatcher(componentType: typeof(Dropdown), name: "TabSwitcher");
            var dropdown = await _finder.FindByMatcherAsync(matcher);
            dropdown.GameObject.GetComponent<Dropdown>().value = 1; // ClickDemo
        }

        [Test]
        [LoadScene(ScenePath)]
        [TimeScale(0f)]
        public async Task TimeScaleIsZero_PopupIsDestroyedAfterLifetime()
        {
            var button = await _finder.FindByNameAsync("ClickButton");
            var root = button.GameObject.transform.root;
            await new UguiClickOperator().OperateAsync(button.GameObject);
            Assume.That(root.GetComponentsInChildren<EventPopup>(), Is.Not.Empty);

            await UniTask.WaitUntil(() => root.GetComponentsInChildren<EventPopup>().Length == 0)
                .Timeout(TimeSpan.FromSeconds(3), // three times the lifetime of the popup prefab
                    DelayType.UnscaledDeltaTime); // Not scaled time: it never fires at Time.timeScale = 0.

            Assert.That(root.GetComponentsInChildren<EventPopup>(), Is.Empty);
        }
    }
}
