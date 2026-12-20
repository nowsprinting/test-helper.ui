// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

// Test-basis: https://github.com/nowsprinting/test-helper.ui/issues/351

using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using TestHelper.Attributes;
using TestHelper.UI.Annotations;
using TestHelper.UI.TestDoubles;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TestHelper.UI.Operators
{
    [TestFixture]
    public class UguiDragAndDropOperatorTest
    {
        private const string TestScene = "../../Scenes/Canvas.unity";
        private const int RandomTestRepeatCount = 10;

        private readonly IOperator _sut = new UguiDragAndDropOperator();
        private Vector3 _objectPosition;

        [SetUp]
        public void SetUp()
        {
            _objectPosition = new Vector3(50, 50, 0);
        }

        private void SetOnCanvas(MonoBehaviour handler)
        {
            var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            Assume.That(canvas, Is.Not.Null, "Canvas not found in the scene.");

            handler.transform.SetParent(canvas.transform);
            handler.transform.position = _objectPosition;
            _objectPosition.x += ((RectTransform)handler.transform).sizeDelta.x;
            _objectPosition.y += ((RectTransform)handler.transform).sizeDelta.y;
        }

        private SpyOnDragHandler CreateSpyDragHandler()
        {
            var handler = new GameObject("SpyDragHandler").AddComponent<SpyOnDragHandler>();
            SetOnCanvas(handler);
            return handler;
        }

        private SpyOnDropHandler CreateSpyDropHandler()
        {
            var handler = new GameObject("SpyDropHandler").AddComponent<SpyOnDropHandler>();
            SetOnCanvas(handler);
            return handler;
        }

        [Test]
        public void CanOperate_NullGameObject_ReturnsFalse()
        {
            var actual = _sut.CanOperate(null);
            Assert.That(actual, Is.False);
        }

        [Test]
        [CreateScene]
        public void CanOperate_DestroyedGameObject_ReturnsFalse()
        {
            var gameObject = new GameObject(null, typeof(FakeDragHandler));
            GameObject.DestroyImmediate(gameObject);

            var actual = _sut.CanOperate(gameObject);
            Assert.That(actual, Is.False);
        }

        [Test]
        [CreateScene]
        public void CanOperate_InactiveGameObject_ReturnsFalse()
        {
            var gameObject = new GameObject(null, typeof(FakeDragHandler));
            gameObject.SetActive(false);

            var actual = _sut.CanOperate(gameObject);
            Assert.That(actual, Is.False);
        }

        [Test]
        [CreateScene]
        public void CanOperate_InactiveParentGameObject_ReturnsFalse()
        {
            var parent = new GameObject();
            var gameObject = new GameObject(null, typeof(FakeDragHandler));
            gameObject.transform.SetParent(parent.transform);
            parent.SetActive(false);

            var actual = _sut.CanOperate(gameObject);
            Assert.That(actual, Is.False);
        }

        [Test]
        [CreateScene]
        public void CanOperate_NoHandler_ReturnsFalse()
        {
            var gameObject = new GameObject();

            var actual = _sut.CanOperate(gameObject);
            Assert.That(actual, Is.False);
        }

        [Test]
        [CreateScene]
        public void CanOperate_WithEventTriggerNotIncludeDrag_ReturnsFalse()
        {
            var gameObject = new GameObject(null, typeof(EventTrigger));

            var actual = _sut.CanOperate(gameObject);
            Assert.That(actual, Is.False);
        }

        [Test]
        [CreateScene]
        public void CanOperate_WithEventTriggerIncludeDrag_ReturnsTrue()
        {
            var gameObject = new GameObject();
            var eventTrigger = gameObject.AddComponent<EventTrigger>();
            eventTrigger.triggers.Add(CreateDragEntry());

            var actual = _sut.CanOperate(gameObject);
            Assert.That(actual, Is.True);
        }

        [Test]
        [CreateScene]
        public void CanOperate_WithDisabledEventTriggerIncludeDrag_ReturnsFalse()
        {
            var gameObject = new GameObject();
            var eventTrigger = gameObject.AddComponent<EventTrigger>();
            eventTrigger.triggers.Add(CreateDragEntry());
            eventTrigger.enabled = false;

            var actual = _sut.CanOperate(gameObject);
            Assert.That(actual, Is.False);
        }

        private static EventTrigger.Entry CreateDragEntry() =>
            new EventTrigger.Entry
            {
                eventID = EventTriggerType.Drag,
                callback = new EventTrigger.TriggerEvent()
            };

        [Test]
        [CreateScene]
        public void CanOperate_WithPointerDragHandler_ReturnsTrue()
        {
            var gameObject = new GameObject(null, typeof(FakeDragHandler));

            var actual = _sut.CanOperate(gameObject);
            Assert.That(actual, Is.True);
        }

        [Test]
        [CreateScene]
        public void CanOperate_WithDisabledPointerDragHandler_ReturnsFalse()
        {
            var gameObject = new GameObject();
            var handler = gameObject.AddComponent<FakeDragHandler>();
            handler.enabled = false;

            var actual = _sut.CanOperate(gameObject);
            Assert.That(actual, Is.False);
        }

        [Test]
        public void LotteryComponent_Empty_ReturnsNull()
        {
            var components = Array.Empty<Component>();
            var sut = new UguiDragAndDropOperator();
            var actual = sut.LotteryComponent(components);

            Assert.That(actual, Is.Null);
        }

        [Test]
        [LoadScene(TestScene)]
        public async Task LotteryComponent_OnlyNotReachable_ReturnsNull()
        {
            var notReachableHandler = CreateSpyDropHandler();
            var notReachableAnnotation = notReachableHandler.gameObject.AddComponent<DropAnnotation>();
            var blocker = CreateSpyDropHandler();
            blocker.transform.position = notReachableHandler.transform.position;
            var components = new Component[] { notReachableAnnotation };

            await UniTask.NextFrame(); // wait ready for raycaster

            var sut = new UguiDragAndDropOperator();
            var actual = sut.LotteryComponent(components);

            Assert.That(actual, Is.Null);
        }

        [Test]
        [LoadScene(TestScene)]
        [Repeat(5)]
        public async Task LotteryComponent_IncludeValidComponent_ReturnsComponent()
        {
            var notReachableHandler = CreateSpyDropHandler();
            var notReachableAnnotation = notReachableHandler.gameObject.AddComponent<DropAnnotation>();
            var blocker = CreateSpyDropHandler();
            blocker.transform.position = notReachableHandler.transform.position;

            var reachableHandler = CreateSpyDropHandler();
            var reachableAnnotation = reachableHandler.gameObject.AddComponent<DropAnnotation>();
            var components = new Component[] { notReachableAnnotation, reachableAnnotation };

            await UniTask.NextFrame(); // wait ready for raycaster

            var sut = new UguiDragAndDropOperator();
            var actual = sut.LotteryComponent(components);

            Assert.That(actual, Is.EqualTo(reachableAnnotation));
        }

        [Test]
        [LoadScene(TestScene)]
        [Repeat(5)]
        public async Task OperateAsync_ExistDropAnnotation_DropOnTarget()
        {
            var dragHandler = CreateSpyDragHandler();
            var dropHandlerWithAnnotation = CreateSpyDropHandler();
            dropHandlerWithAnnotation.gameObject.AddComponent<DropAnnotation>();

            var disabledDropHandlerWithAnnotation = CreateSpyDropHandler(); // decoy 1
            disabledDropHandlerWithAnnotation.gameObject.AddComponent<DropAnnotation>().enabled = false;

            var dropHandler = CreateSpyDropHandler(); // decoy 2

            await UniTask.NextFrame(); // wait ready for raycaster

            var sut = new UguiDragAndDropOperator();
            await sut.OperateAsync(dragHandler.gameObject);

            Assert.That(dropHandlerWithAnnotation.WasDrop, Is.True);
            Assert.That(disabledDropHandlerWithAnnotation.WasDrop, Is.False);
            Assert.That(dropHandler.WasDrop, Is.False);
        }

        [Test]
        [LoadScene(TestScene)]
        public async Task OperateAsync_ExistDropHandlerObject_DropOnTarget()
        {
            var dragHandler = CreateSpyDragHandler();
            var dropHandler = CreateSpyDropHandler();

            var disabledDropHandler = CreateSpyDropHandler(); // decoy
            disabledDropHandler.enabled = false;

            await UniTask.NextFrame(); // wait ready for raycaster

            var sut = new UguiDragAndDropOperator();
            await sut.OperateAsync(dragHandler.gameObject);

            Assert.That(dropHandler.WasDrop, Is.True);
            Assert.That(disabledDropHandler.WasDrop, Is.False);
        }

        [Test]
        [LoadScene(TestScene)]
        [Repeat(RandomTestRepeatCount)]
        public async Task OperateAsync_NotExistDropTarget_DropOnRandomScreenPoint()
        {
            var dragHandler = CreateSpyDragHandler();
            var pointerDownHandler = dragHandler.gameObject.AddComponent<SpyOnPointerDownHandler>();
            var pointerUpHandler = dragHandler.gameObject.AddComponent<SpyOnPointerUpHandler>();

            await UniTask.NextFrame(); // wait ready for raycaster

            var sut = new UguiDragAndDropOperator();
            await sut.OperateAsync(dragHandler.gameObject);

            Assert.That(pointerDownHandler.WasOnPointerDown, Is.True);
            Assert.That(dragHandler.WasInitializePotentialDrag, Is.True);
            Assert.That(dragHandler.WasBeginDrag, Is.True);
            Assert.That(dragHandler.WasEndDrag, Is.True);
            Assert.That(dragHandler.LastDragPosition, Is.Not.EqualTo(SpyOnDragHandler.LastDragPositionInitialValue));
            Assert.That(pointerUpHandler.WasOnPointerUp, Is.True);
        }

        [Test]
        [LoadScene(TestScene)]
        public async Task OperateAsync_SpecifyDropTargetObject_DropOnTarget()
        {
            var dragHandler = CreateSpyDragHandler();
            var dropHandler = CreateSpyDropHandler();

            await UniTask.NextFrame(); // wait ready for raycaster

            var sut = new UguiDragAndDropOperator();
            await sut.OperateAsync(dragHandler.gameObject, dropHandler.gameObject);

            Assert.That(dropHandler.WasDrop, Is.True);
        }

        [Test]
        [LoadScene(TestScene)]
        public async Task OperateAsync_SpecifyDropTargetPoint_DropOnTarget()
        {
            var dragHandler = CreateSpyDragHandler();
            var dropHandler = CreateSpyDropHandler();

            await UniTask.NextFrame(); // wait ready for raycaster

            var sut = new UguiDragAndDropOperator();
            await sut.OperateAsync(dragHandler.gameObject, dropHandler.transform.position);

            Assert.That(dropHandler.WasDrop, Is.True);
        }

        [Test]
        [LoadScene(TestScene)]
        [TimeScale(0f)]
        [Timeout(10000)] // Not the default of 3 minutes: a drag that never arrives would hold the run until then.
        public async Task OperateAsync_TimeScaleIsZero_DropOnTarget()
        {
            var dragHandler = CreateSpyDragHandler();
            var dropHandler = CreateSpyDropHandler();
            await UniTask.NextFrame(); // wait ready for raycaster

            var sut = new UguiDragAndDropOperator();
            await sut.OperateAsync(dragHandler.gameObject, dropHandler.transform.position);

            Assert.That(dropHandler.WasDrop, Is.True);
        }

        [Test]
        [LoadScene(TestScene)]
        [Category("IgnoreCI")] // Flaky on CI: the frame after scene load can take seconds, and Time.unscaledDeltaTime is not clamped.
        public async Task OperateAsync_SpecifyDragSpeedInConstructor_DragSpecifiedAmountInOneFrame()
        {
            const int DragSpeed = 200;

            var dragHandler = CreateSpyDragHandler();
            var dropHandler = CreateSpyDropHandler();
            await UniTask.NextFrame(); // wait ready for raycaster

            var rectTransform = dragHandler.gameObject.GetComponent<RectTransform>();
            var beforePosition = rectTransform.position;

            var sut = new UguiDragAndDropOperator(dragSpeed: DragSpeed);
            var task = sut.OperateAsync(dragHandler.gameObject, dropHandler.gameObject);
            await UniTask.NextFrame();

            var frameSpeed = DragSpeed * Time.unscaledDeltaTime;
            var expectedPositionY = beforePosition.y - frameSpeed;
            Assert.That(rectTransform.position.y, Is.EqualTo(expectedPositionY).Within(10.0f));

            await task; // Ensure the task completes
        }

        [Test]
        [LoadScene(TestScene)]
        [Category("IgnoreCI")] // Flaky on CI: the frame after scene load can take seconds, and Time.unscaledDeltaTime is not clamped.
        public async Task OperateAsync_SpecifyDragSpeedInMethod_DragSpecifiedAmountInOneFrame()
        {
            const int ConstructorDragSpeed = 10000;
            const int MethodDragSpeed = 200;

            var dragHandler = CreateSpyDragHandler();
            var dropHandler = CreateSpyDropHandler();
            await UniTask.NextFrame(); // wait ready for raycaster

            var rectTransform = dragHandler.gameObject.GetComponent<RectTransform>();
            var beforePosition = rectTransform.position;

            var sut = new UguiDragAndDropOperator(dragSpeed: ConstructorDragSpeed);
            var task = sut.OperateAsync(dragHandler.gameObject, dropHandler.gameObject, dragSpeed: MethodDragSpeed);
            await UniTask.NextFrame();

            var frameSpeed = MethodDragSpeed * Time.unscaledDeltaTime;
            var expectedPositionY = beforePosition.y - frameSpeed;
            Assert.That(rectTransform.position.y, Is.EqualTo(expectedPositionY).Within(10.0f));

            await task; // Ensure the task completes
        }

        private class FakeDragHandler : MonoBehaviour, IDragHandler
        {
            public void OnDrag(PointerEventData eventData) { }
        }
    }
}
