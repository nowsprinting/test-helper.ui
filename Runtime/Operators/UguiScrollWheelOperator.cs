// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TestHelper.Random;
using TestHelper.UI.Extensions;
using TestHelper.UI.Operators.Utils;
using TestHelper.UI.Random;
using TestHelper.UI.Strategies;
using TestHelper.UI.Visualizers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Scripting;
using UnityEngine.UI;
// System.MathF requires .NET Standard 2.1 (Unity 2021.2 or newer); aliased so that call sites need no directives.
#if UNITY_2021_2_OR_NEWER
using MathF = System.MathF;

#else
using MathF = UnityEngine.Mathf;
#endif

namespace TestHelper.UI.Operators
{
    /// <summary>
    /// Scroll wheel operator for Unity UI (uGUI) components that implements IScrollHandler.
    /// </summary>
    /// <remarks>
    /// If no scroll destination is specified (e.g., in monkey testing), a random scroll destinations will be used.
    /// </remarks>
    public class UguiScrollWheelOperator : IScrollWheelOperator, IRandomizable, IScreenPointCustomizable
    {
        /// <inheritdoc/>
        public ILogger Logger { private get; set; }

        /// <inheritdoc/>
        public ScreenshotOptions ScreenshotOptions { private get; set; }

        /// <inheritdoc/>
        public IVisualizer Visualizer { get; set; }

        /// <inheritdoc/>
        public Func<GameObject, Vector2> GetScreenPoint { private get; set; }

        /// <inheritdoc/>
        public IRandom Random
        {
            private get
            {
                if (_random == null)
                {
                    _random = new RandomWrapper();
                }

                return _random;
            }
            set
            {
                _random = value;
            }
        }

        private IRandom _random;

        private readonly int _scrollSpeed;

        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="scrollSpeed">Scroll speed in units per second (must be positive). Ignores <c>Time.timeScale</c>.</param>
        /// <param name="getScreenPoint">Function returns the screen position of <c>GameObject</c></param>
        /// <param name="random">PRNG instance</param>
        /// <param name="logger">Logger, if omitted, use Debug.unityLogger</param>
        /// <param name="screenshotOptions">Take screenshot options set if you need</param>
        /// <exception cref="ArgumentException">Thrown when scrollPerFrame is zero or negative</exception>
        /// <param name="visualizer">Visualizer set if you need</param>
        [Preserve]
        public UguiScrollWheelOperator(int scrollSpeed = 1200, Func<GameObject, Vector2> getScreenPoint = null,
            IRandom random = null, ILogger logger = null, ScreenshotOptions screenshotOptions = null,
            IVisualizer visualizer = null)
        {
            if (scrollSpeed <= 0)
            {
                throw new ArgumentException("scrollSpeed must be positive", nameof(scrollSpeed));
            }

            _scrollSpeed = scrollSpeed;
            GetScreenPoint = getScreenPoint ?? DefaultScreenPointStrategy.GetScreenPoint;
            _random = random;
            Logger = logger ?? Debug.unityLogger;
            ScreenshotOptions = screenshotOptions;
            Visualizer = visualizer;
        }

        /// <inheritdoc />
        public bool CanOperate(GameObject gameObject)
        {
            if (gameObject == null)
            {
                return false;
            }

            return gameObject.HasEventHandlers<IScrollHandler>();
        }

        /// <inheritdoc />
        /// <remarks>
        /// If <c>raycastResult</c> is omitted, the pivot position of the <c>gameObject</c> will be used to start scrolling.
        /// Screen position is calculated using the <c>getScreenPoint</c> function specified in the constructor.
        /// </remarks>
        public async UniTask OperateAsync(GameObject gameObject, RaycastResult raycastResult = default,
            CancellationToken cancellationToken = default)
        {
            // Generate a random direction with respect to scrollable directions
            var direction = GenerateRandomScrollDirection(gameObject);

            // Generate random distance (10 to max distance)
            var maxDistance = CalcMaxScrollDistance(gameObject);
            var distance = Random.Next(maxDistance / 2, maxDistance);

            // Call the direction/distance overload
            await OperateAsync(gameObject, direction, distance, _scrollSpeed, raycastResult, cancellationToken);
        }

        private Vector2 GenerateRandomScrollDirection(GameObject gameObject)
        {
            // Check for scrollable components
            if (gameObject.TryGetEnabledComponent<ScrollRect>(out var scrollRect))
            {
                return GenerateDirectionForScrollable(scrollRect);
            }

            if (gameObject.TryGetEnabledComponent<Scrollbar>(out var scrollbar))
            {
                return GenerateDirectionForScrollable(scrollbar);
            }

            // Default to random direction for non-scrollable components
            return Random.insideUnitCircle;
        }

        private Vector2 GenerateDirectionForScrollable(UIBehaviour scrollable)
        {
            var x = GetRandomHorizontalDirection(scrollable);
            var y = GetRandomVerticalDirection(scrollable);
            return new Vector2(x, y);
        }

        private float GetRandomHorizontalDirection(UIBehaviour scroller)
        {
            if (scroller.CanScrollHorizontally())
            {
                return Random.value < 0.5 ? -1f : 1f;
            }

            return 0f;
        }

        private float GetRandomVerticalDirection(UIBehaviour scroller)
        {
            if (scroller.CanScrollVertically())
            {
                return Random.value < 0.5 ? -1f : 1f;
            }

            return 0f;
        }

        private static int CalcMaxScrollDistance(GameObject gameObject)
        {
            if (gameObject.TryGetEnabledComponent<RectTransform>(out var rectTransform))
            {
                return (int)Math.Max(rectTransform.rect.width, rectTransform.rect.height);
            }

            return Math.Max(Screen.width, Screen.height);
        }

        /// <inheritdoc />
        /// <remarks>
        /// If <c>raycastResult</c> is omitted, the pivot position of the <c>gameObject</c> will be used to start scrolling.
        /// Screen position is calculated using the <c>getScreenPoint</c> function specified in the constructor.
        /// </remarks>
        public async UniTask OperateAsync(GameObject gameObject, Vector2 direction, int distance, int scrollSpeed = 0,
            RaycastResult raycastResult = default, CancellationToken cancellationToken = default)
        {
            // Validate parameters
            if (direction.magnitude == 0f)
            {
                throw new ArgumentException("Direction must not be zero", nameof(direction));
            }

            if (distance <= 0)
            {
                throw new ArgumentException("Distance must be positive", nameof(distance));
            }

            // Log direction and distance
            var operationLogger = new OperationLogger(gameObject, this, Logger, ScreenshotOptions);
            operationLogger.Properties.Add("direction", direction);
            operationLogger.Properties.Add("distance", distance);
            await operationLogger.Log();

            // Calculate destination from direction and distance
            var flipped = direction * new Vector2(-1, 1); // flip X axis to match scroll wheel direction
            var destination = flipped.normalized * distance;

            // Call the common implementation
            await OperateCoreAsync(gameObject, destination, scrollSpeed, raycastResult, cancellationToken);
        }

        /// <inheritdoc />
        /// <remarks>
        /// If <c>raycastResult</c> is omitted, the pivot position of the <c>gameObject</c> will be used to start scrolling.
        /// Screen position is calculated using the <c>getScreenPoint</c> function specified in the constructor.
        /// </remarks>
        [Obsolete("Use OperateAsync with direction and distance parameters instead.")]
        public UniTask OperateAsync(GameObject gameObject, Vector2 destination, int scrollSpeed = 0,
            RaycastResult raycastResult = default, CancellationToken cancellationToken = default)
        {
            return OperateCoreAsync(gameObject, destination, scrollSpeed, raycastResult, cancellationToken, true);
        }

        private async UniTask OperateCoreAsync(GameObject gameObject, Vector2 destination, int scrollSpeed,
            RaycastResult raycastResult, CancellationToken cancellationToken, bool logDestination = false)
        {
            if (raycastResult.gameObject == null)
            {
                raycastResult = RaycastResultExtensions.CreateFrom(gameObject, GetScreenPoint);
            }

            scrollSpeed = scrollSpeed > 0 ? scrollSpeed : _scrollSpeed;

            // Show visual effect
            Visualizer?.ShowPointerOperationEffect(raycastResult.screenPosition);

            if (logDestination)
            {
                // Log destination (for obsolete methods)
                var operationLogger = new OperationLogger(gameObject, this, Logger, ScreenshotOptions);
                operationLogger.Properties.Add("destination", destination);
                await operationLogger.Log();
            }

            // Send pointer enter event
            var pointerEventData = new PointerEventData(EventSystem.current)
            {
                position = raycastResult.screenPosition
            };
            ExecuteEvents.ExecuteHierarchy(gameObject, pointerEventData, ExecuteEvents.pointerEnterHandler);

            // Perform scroll operation
            var remainingDistance = destination.magnitude;
            var direction = destination.normalized;

            while (remainingDistance > 0 && !cancellationToken.IsCancellationRequested)
            {
                var frameSpeed = scrollSpeed * Time.unscaledDeltaTime;
                var scrollDelta = direction * MathF.Min(frameSpeed, remainingDistance);
                pointerEventData.scrollDelta = scrollDelta;

                ExecuteEvents.ExecuteHierarchy(gameObject, pointerEventData, ExecuteEvents.scrollHandler);

                remainingDistance -= frameSpeed;

                await UniTask.Yield(cancellationToken);
            }

            // Send pointer exit event
            ExecuteEvents.ExecuteHierarchy(gameObject, pointerEventData, ExecuteEvents.pointerExitHandler);
        }
    }
}
