# UI Test Helper

[![Meta file check](https://github.com/nowsprinting/test-helper.ui/actions/workflows/metacheck.yml/badge.svg)](https://github.com/nowsprinting/test-helper.ui/actions/workflows/metacheck.yml)
[![Test](https://github.com/nowsprinting/test-helper.ui/actions/workflows/test.yml/badge.svg)](https://github.com/nowsprinting/test-helper.ui/actions/workflows/test.yml)
[![openupm](https://img.shields.io/npm/v/com.nowsprinting.test-helper.ui?label=openupm&registry_uri=https://package.openupm.com)](https://openupm.com/packages/com.nowsprinting.test-helper.ui/)
[![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/nowsprinting/test-helper.ui)

A Unity library for UI testing including object-based monkey testing.
(Formerly known as "Monkey Test Helper")

This library can be used in runtime code because it does **NOT** depend on the [Unity Test Framework](https://docs.unity3d.com/Packages/com.unity.test-framework@latest).  
Required Unity 2019 LTS or later.



## Features

### Find GameObject

`GameObjectFinder` is a class that finds `GameObject` by name, path, or custom matcher.

Constructor arguments:

- **timeoutSeconds**: Seconds to wait until `GameObject` appears. The default is 1 second.
- **reachableStrategy**: Strategy to examine whether `GameObject` is reachable from the user. The default implementation returns true if a raycast (`EventSystem.RaycastAll`) at the pivot position hits the `GameObject`. If that point is blocked, it retries at up to 4 points inside the visible rect of the `RectTransform` that avoid the blocking object.
- **isInteractable**: Function returns whether the `Component` is interactable or not. The default implementation returns true if the component is a uGUI compatible component and its `interactable` property is true.

> [!WARNING]\
> A `GameObjectFinder` instance reuses internal buffers across find calls for performance. Running multiple finds concurrently on the same instance corrupts their results; use a separate instance per concurrent find.

> [!TIP]\
> How `DefaultReachableStrategy` decides "reachable":
> the pivot position (or the point given by [annotation components](#control-reachablestrategy)) is always raycast first with `EventSystem.RaycastAll`, the same path the input module uses, and when it hits the `GameObject` or one of its children, that point becomes the operating point.
> If the first raycast is blocked, it retries inside the visible rect of the `RectTransform` (its corners projected to screen, clipped by the screen and by ancestor `RectMask2D`/`Mask` rects):
>
> 1. If the first point lies outside the visible rect (off-screen or masked), the center of the visible rect is tried next.
> 2. Each miss subtracts the blocking object's screen rect from the remaining rect, and the next raycast targets the center of the largest remaining strip.
> 3. At most 5 raycasts are made in total. The search stops early when nothing was hit, the blocker is an ancestor of the target, or the blocker is not a `RectTransform` (e.g., a 3D object).
>
> Any fallback hit is a real hit on the target, so this adds no false positives. The hit point becomes the operating point (`RaycastResult.screenPosition`). If every attempt fails, the first (pivot) miss is reported in verbose logs and the visualizer.


#### Find GameObject by name

Find a `GameObject` by name; if not found, poll until a timeout.
If the timeout, a `TimeoutException` is thrown.

Arguments:

- **name**: Find `GameObject` name
- **reachable**: Find only reachable object. Default is true
- **interactable**: Find only interactable object. Default is false

Usage:

```csharp
using NUnit.Framework;
using TestHelper.UI;

[TestFixture]
public class MyIntegrationTest
{
    [Test]
    public async Task MyTestMethod()
    {
        var finder = new GameObjectFinder();
        var result = await finder.FindByNameAsync("ConfirmDialog", reachable: true, interactable: false);
        var dialog = result.GameObject;
    }
}
```

> [!TIP]\
> When you can identify the component type, using `FindByMatcherAsync` is more advantageous in both execution speed and memory usage.


#### Find GameObject by path

Find a `GameObject` by path; if not found, poll until a timeout.
If the timeout, a `TimeoutException` is thrown.

Arguments:

- **path**: Find `GameObject` hierarchy path separated by `/`. Can specify wildcards of [glob](https://en.wikipedia.org/wiki/Glob_(programming)) pattern (`?`, `*`, and `**`).
- **reachable**: Find only reachable object. Default is true
- **interactable**: Find only interactable object. Default is false

Usage:

```csharp
using NUnit.Framework;
using TestHelper.UI;

[TestFixture]
public class MyIntegrationTest
{
    [Test]
    public async Task MyTestMethod()
    {
        var finder = new GameObjectFinder(5d); // 5 seconds timeout
        var result = await finder.FindByPathAsync("/**/Confirm/**/Cancel", reachable: true, interactable: true);
        var cancelButton = result.GameObject;
    }
}
```

> [!TIP]\
> When you can identify the component type, using `FindByMatcherAsync` is more advantageous in both execution speed and memory usage.


#### Find GameObject by matcher

Find a `GameObject` by custom `IGameObjectMatcher`; if not found, poll until a timeout.
If the timeout, a `TimeoutException` is thrown.

Arguments:

- **matcher**: Custom `IGameObjectMatcher` implementation
- **reachable**: Find only reachable object. Default is true
- **interactable**: Find only interactable object. Default is false

Built-in matchers:

- `ComponentMatcher`: Matches by `name`, `path`, and component type
- `ButtonMatcher`: Matches `UnityEngine.UI.Button` components by `name`, `path`, `text`, and `texture`
- `ToggleMatcher`: Matches `UnityEngine.UI.Toggle` components by `name`, `path`, and `text`

Usage:

```csharp
using NUnit.Framework;
using TestHelper.UI;
using TestHelper.UI.GameObjectMatchers;

[TestFixture]
public class MyIntegrationTest
{
    [Test]
    public async Task MyTestMethod()
    {
        var finder = new GameObjectFinder();
        var matcher = new ButtonMatcher(text: "Click Me");
        var result = await finder.FindByMatcherAsync(matcher, reachable: true, interactable: false);
        var button = result.GameObject;
    }
}
```

> [!TIP]\
> A matcher that can specify a component type is more advantageous in both execution speed and memory usage than a matcher based only on `name` or `path`.


#### Find GameObject in pageable component

Find a `GameObject` on pageable or scrollable UI components (e.g., `ScrollRect`, Carousel, Paged dialog) using the paginator.
A paginator provides step-by-step navigation through pageable content, allowing users to find objects that are not currently visible in the viewport.

Built-in paginators:

- `UguiScrollbarPaginator`: Used to find `GameObjects` that are on a scrollable component with a `ScrollBar`
- `UguiScrollRectPaginator`: Used to find `GameObjects` that are on `ScrollRect`

Usage:

```csharp
using NUnit.Framework;
using TestHelper.UI;
using TestHelper.UI.GameObjectMatchers;
using TestHelper.UI.Paginators;

[TestFixture]
public class MyIntegrationTest
{
    [Test]
    public async Task FindButtonInScrollView()
    {
        var finder = new GameObjectFinder();

        var scrollViewMatcher = new NameMatcher("Scroll View");
        var scrollViewResult = await finder.FindByMatcherAsync(scrollViewMatcher);
        var scrollRect = scrollViewResult.GameObject.GetComponent<ScrollRect>();
        var paginator = new UguiScrollRectPaginator(scrollRect);

        var matcher = new NameMatcher("Button_10");
        var result = await finder.FindByMatcherAsync(matcher, paginator: paginator);
        var button = result.GameObject;
    }
}
```

Paginators can also be reused via `PaginatorPool`.
`Rent` assigns the target component (the pageable component to be controlled) to the paginator; if omitted, the paginator has no target component.
`Return` clears the target component.

```csharp
var pool = new PaginatorPool()
    .Register<UguiScrollRectPaginator>();

var paginator = pool.Rent<UguiScrollRectPaginator>(scrollRect);

try
{
    var result = await finder.FindByMatcherAsync(matcher, paginator: paginator);
}
finally
{
    pool.Return(paginator);
}
```

Alternatively, you can specify the constructor argument `requireRegistration: false` to rent a paginator without registration.

You can also rent a paginator by the target component alone.
`Rent(targetComponent)` selects the registered (or pooled) paginator implementing `IPaginator<TComponent>` whose `TComponent` exactly matches the type of the target component.
It throws `InvalidOperationException` if no paginator or multiple paginators match.

```csharp
var pool = new PaginatorPool()
    .Register<UguiScrollbarPaginator>()
    .Register<UguiScrollRectPaginator>();

var paginator = pool.Rent(scrollRect); // returns UguiScrollRectPaginator
```

`CanRent(targetComponent)` returns whether the pool has exactly one paginator for the target component, using the same rule as `Rent(targetComponent)`.
It returns `false` instead of throwing, so you can use it in runtime checks separate from renting, such as determining whether a component is pageable.



### Operate GameObject

You can perform any operation on [Unity UI](https://docs.unity3d.com/Packages/com.unity.ugui@latest) (uGUI) 2D, 3D, and UI elements.

Operators implement the `IOperator` interface. It has an `OperateAsync` method that operates on the component.
For example, `UguiClickOperator` implementation will perform the click.

#### Built-in Operators

The following operators are implemented as built-ins:

- `UguiClickOperator`: Performs the click.
- `UguiClickAndHoldOperator`: Performs the click and hold; hold time can be specified. The hold time ignores `Time.timeScale`.
- `UguiDoubleClickOperator`: Performs the double click; interval between clicks can be specified. The interval ignores `Time.timeScale`.
- `UguiDragAndDropOperator`: Performs the drag and drop; drag speed and destination can be specified. The drag speed and the delay before drop ignore `Time.timeScale`. If omitted, drop positions are determined in the following order:
    1. Drop to the position that `GameObject` with `DropAnnotation` component if it exists. It will be random if there are multiple.
    2. Drop to the position that `GameObject` with implement `IDropHandler` component if it exists. It will be random if there are multiple.
    3. Drop to the random screen position.
- `UguiScrollWheelOperator`: Performs the scroll; scroll speed, direction, and distance can be specified. If direction and/or distance is omitted, it will be random. The scroll speed ignores `Time.timeScale`.
- `UguiSwipeOperator`: Performs the swipe (including flick); swipe speed, distance, and direction can be specified. If direction is omitted, it will be random. The swipe speed ignores `Time.timeScale`.
- `UguiTextInputOperator`: Inputs text into `InputField` and `TMP_InputField`; text can be specified. If omitted, it will be randomized text.
- `UguiToggleOperator`: Toggles the `Toggle` component; target value can be specified. If omitted, it will always be flipped (same as click).

Usage:

```csharp
using NUnit.Framework;
using TestHelper.UI;

[TestFixture]
public class MyIntegrationTest
{
    [Test]
    public async Task SendMessage()
    {
        var finder = new GameObjectFinder();

        var message = await finder.FindByNameAsync("Message", interactable: true);
        var inputOperator = new UguiTextInputOperator();
        await inputOperator.OperateAsync(message.GameObject, "Hello, Hurry?");

        var submit = await finder.FindByNameAsync("SubmitButton", interactable: true);
        var clickOperator = new UguiClickOperator();
        await clickOperator.OperateAsync(submit.GameObject);
    }
}
```

> [!TIP]\
> You can set the `Logger` and `ScreenshotOptions` instance via the constructor arguments or properties if needed.

> [!TIP]\
> All operators implement an overload method that takes only a `GameObject` for monkey testing.

> [!TIP]\
> If a flick operation is required, create a `UguiSwipeOperator` instance with arguments, for example, `swipeSpeed: 2000, swipeDistance: 80f`.



#### OperatorPool

`OperatorPool` manages the lifecycle of operator instances, providing instance pooling and dependency injection capabilities.

##### Registering, Renting, and Returning Operators

You can register operator types for pooling using the `Register<T>()` method.

```csharp
var pool = new OperatorPool();
pool.Register<UguiClickOperator>();

var op = pool.Rent<UguiClickOperator>();

try
{
    if (op.CanOperate(gameObject))
    {
        await op.OperateAsync(gameObject);
    }
}
finally
{
    pool.Return(op);
}
```

Alternatively, you can specify the constructor argument `requireRegistration: false` to rent an operator without registration.

```csharp
var pool = new OperatorPool(requireRegistration: false);

var op = pool.Rent<UguiClickOperator>();  // rent without registration
```

##### Dependency Injection

If your operator requires constructor arguments (e.g., custom configuration, logger, screenshot options), you can pass them to `Register<T>()`:
The pool will inject these arguments when creating operator instances.

```csharp
var logger = new MyCustomLogger();
var pool = new OperatorPool();
pool.Register<UguiClickAndHoldOperator>(500, null, logger, null, null);

var op = pool.Rent<UguiClickAndHoldOperator>(); // get an instance with injected hold-time and logger
```

Alternatively, it can be specified as an `OperatorPool` constructor argument.

```csharp
var pool = new OperatorPool(
    logger: new MyCustomLogger(),
    screenshotOptions: new ScreenshotOptions(),
    visualizer: new DebugVisualizer(),
    random: new MyCustomRandom());
pool.Register<UguiClickOperator>();

var op = config.OperatorPool.Rent<UguiClickOperator>(); // get an instance with injected logger, screenshot options, visualizer, and forked random instance
```

> [!NOTE]\
> For `IRandom` arguments, a forked instance is injected.



### Monkey Testing

#### Monkey.Run

You can run monkey testing for [Unity UI](https://docs.unity3d.com/Packages/com.unity.ugui@latest) (uGUI) 2D, 3D, and UI elements.
`Monkey.Run` method operates on a randomly selected `GameObject`. It does not use screen points.

The target `GameObject` and `Operator` will be determined by lottery in the following order:

1. List all interactable `GameObjects` on the screen (including those that are ignored and not reachable)
2. Join the `Operators` that can operate each `GameObject`
3. Lottery from the list of `GameObjects` and `Operators`
4. Check if the `GameObject` is ignored; If ignored, a re-lottery will be held
5. Check if the `GameObject` is reachable; If not reachable, a re-lottery will be held

Usage:

```csharp
using System;
using System.Threading.Tasks;
using NUnit.Framework;
using TestHelper.UI;

[TestFixture]
public class MyIntegrationTest
{
    [Test]
    public async Task MonkeyTesting()
    {
        var config = new MonkeyConfig
        {
            Lifetime = TimeSpan.FromMinutes(2),
            DelayMillis = 200,
            SecondsToErrorForNoInteractiveComponent = 5,
        };

        await Monkey.Run(config);
    }
}
```


#### MonkeyConfig

Configurations in `MonkeyConfig`:

- **Lifetime**: Running time
- **DelayMillis**: Delay time between operations
- **SecondsToErrorForNoInteractiveComponent**: Seconds after which a `TimeoutException` is thrown if no interactive component is found; default is 5 seconds
- **BufferLengthForDetectLooping**: An `InfiniteLoopException` is thrown if a repeating operation is detected within the specified buffer length; default length is 10
- **Random**: Pseudo-random number generator
- **Logger**: Logger
- **Verbose**: Output verbose log if true
- **Gizmos**: Show Gizmos on `GameView` during running monkey test if true
- **Screenshots**: Take screenshots during running the monkey test if set a `ScreenshotOptions` instance.
    - **Directory**: Directory to save screenshots. If omitted, the directory specified by command line argument "-testHelperScreenshotDirectory" is used. If the command line argument is also omitted, `Application.persistentDataPath` + "/TestHelper/Screenshots/" is used.
    - **FilenameStrategy**: Strategy for file paths of screenshot images. Default is test case name and four digit sequential number.
    - **SuperSize**: The factor to increase resolution with. Default is 1.
    - **StereoCaptureMode**: The eye texture to capture when stereo rendering is enabled. Default is `LeftEye`.
- **IsInteractable**: Function returns whether the `Component` is interactable or not. The default implementation returns true if the component is a uGUI compatible component and its `interactable` property is true.
- **IgnoreStrategy**: Strategy to examine whether `GameObject` should be ignored. The default implementation returns true if the `GameObject` or any of its ancestors has an enabled `IgnoreAnnotation` attached, or matches any of the configured ignore matchers (including their children).
- **GetScreenPoint**: Function to get the screen point from `GameObject` used in the operators. The default implementation returns the pivot position of the `GameObject` in screen space.
- **ReachableStrategy**: Strategy to examine whether `GameObject` is reachable from the user. The default implementation returns true if a raycast (`EventSystem.RaycastAll`) at the pivot position hits the `GameObject`. If that point is blocked, it retries at up to 4 points inside the visible rect of the `RectTransform` that avoid the blocking object.
- **OperatorPool**: An `OperatorPool` instance that manages `IOperator` creation and reuse. The default registers `UguiClickOperator` and `UguiTextInputOperator`. See [OperatorPool](#operatorpool) section below for details.

Operators used by the Monkey must be registered in the `MonkeyConfig.OperatorPool` beforehand.

```csharp
var config = new MonkeyConfig();
config.OperatorPool.Register<UguiClickOperator>();
config.OperatorPool.Register<UguiTextInputOperator>();
```

Class diagram for default strategies:

```mermaid
classDiagram
    class MonkeyConfig {
        +Func&lt;Component, bool&gt; IsInteractable
        +IIgnoreStrategy IgnoreStrategy
        +IReachableStrategy ReachableStrategy
        +OperatorPool OperatorPool
    }

    MonkeyConfig --> DefaultComponentInteractableStrategy

    class DefaultComponentInteractableStrategy {
        +IsInteractable(Component) bool$
    }

    MonkeyConfig --> IIgnoreStrategy
    IIgnoreStrategy <|-- DefaultIgnoreStrategy

    class IIgnoreStrategy {
        +IsIgnored(GameObject, ILogger) bool*
    }

    MonkeyConfig --> IReachableStrategy
    IReachableStrategy <|-- DefaultReachableStrategy
    DefaultReachableStrategy --> DefaultScreenPointStrategy
    DefaultScreenPointStrategy --> DefaultTransformPositionStrategy

    class IReachableStrategy {
        +IsReachable(GameObject, out RaycastResult, ILogger) bool*
    }

    class DefaultReachableStrategy {
        +DefaultReachableStrategy(Func&lt;GameObject, Vector2&gt;, ILogger, List&lt;IGameObjectMatcher&gt;)
        +IsReachable(GameObject, out RaycastResult, ILogger) bool
    }

    class DefaultScreenPointStrategy {
        +GetScreenPoint(GameObject) Vector2$
    }

    class DefaultTransformPositionStrategy {
        +GetScreenPoint(GameObjct) Vector2$
        +GetScreenPointByWorldPosition(GameObject, Vector3) Vector2$
    }

    MonkeyConfig --> OperatorPool
    OperatorPool --> "*" IOperator

    class OperatorPool {
        +Register&lt;T&gt;(params object[]) OperatorPool
        +RentAll(List<IOperator>) IReadOnlyList<IOperator>
        +Rent<T>() T
        +Return(IOperator) void
    }

    class IOperator {
        +CanOperate(GameObject) bool*
        +OperateAsync(GameObject, RaycastResult, CancellationToken) UniTask*
    }

    IOperator <|-- IClickOperator
    IClickOperator <|-- UguiClickOperator

    IOperator <|-- ITextInputOperator
    ITextInputOperator <|-- UguiTextInputOperator
```



### Annotation Components

Use the `TestHelper.UI.Annotations` assembly by adding it to the Assembly Definition References.
Please note that this will be included in the release build due to the way it works.

> [!TIP]\
> Even if the annotations assembly is removed from the release build, the link to the annotation component will remain Scenes and Prefabs in the asset bundle built.
> Therefore, a warning log will be output during instantiate.
> To avoid this, annotations assembly are included in release builds.


#### Control ReachableStrategy

You can control the `DefaultReachableStrategy` behavior by attaching the annotation components to the `GameObject`.
The annotations decide the first raycast point; the fallback described in [IReachableStrategy interface](#ireachablestrategy-interface) only runs when that point misses.

##### NonBlockingAnnotation

Excludes the `GameObject` (and its children) from blocking reachability checks in `DefaultReachableStrategy`.
When this component is attached, the object will not interfere with raycasts to other objects, but will still be considered reachable if it is the target object itself.

This is useful for overlay panels, dialogs, or other UI elements that should not block interaction with underlying content.

##### ScreenOffsetAnnotation

Specifies the screen position offset from the pivot position when raycast by `DefaultReachableStrategy`.
Respects `CanvasScaler` but does not calculate the aspect ratio.

##### ScreenPositionAnnotation

Specifies the screen position when raycast by `DefaultReachableStrategy`.
Respects `CanvasScaler` but does not calculate the aspect ratio.

##### WorldOffsetAnnotation

Specifies the world position offset from the pivot position when raycast by `DefaultReachableStrategy`.

##### WorldPositionAnnotation

Specifies the world position when raycast by `DefaultReachableStrategy`.


#### Control Monkey

You can control the random behavior of the operator during the monkey testing by attaching the annotation components to the `GameObject`.

##### DropAnnotation

`UguiDragAndDropOperator` will preferentially drop onto `GameObject` with `DropAnnotation` attached.

##### IgnoreAnnotation

Monkey will not operate objects with `IgnoreAnnotation` attached.
When attached to a parent GameObject, all child objects will also be ignored.

##### InputFieldAnnotation

The `InputFieldAnnotation` can specify the kind and the length of characters that the `UguiTextInputOperator` will enter into the `InputField`.



### Editor Extensions

#### Copy Hierarchy Path to Clipboard

Select any `GameObject` in the Hierarchy window and right-click to open the context menu, then select **Copy to Clipboard > Hierarchy Path**.

#### Copy Instance ID to Clipboard

Select any `GameObject` in the Hierarchy window and right-click to open the context menu, then select **Copy to Clipboard > Instance ID**.



## Customization

### Functions for the strategy pattern

If your game title uses a custom UI framework that is not uGUI compatible and/or requires special operating, you can customize the `GameObjectFinder` and `Monkey` behavior using the following:


#### IsInteractable function

Returns whether the `Component` is interactable or not.
`DefaultComponentInteractableStrategy.IsInteractable` method returns true if the component is a uGUI-compatible component and its `interactable` property is true.

You should replace this when you want to control special components that comprise your game title.


#### IIgnoreStrategy interface

`IsIgnored` method returns whether the `GameObject` is ignored or not from `Monkey`.
`DefaultIgnoreStrategy.IsIgnored` method returns true if the `GameObject` or any of its ancestors has an enabled `IgnoreAnnotation` component attached, or matches any of the configured ignore matchers (including their children).

If you want to ignore it for other conditions, you must replace it.


#### IReachableStrategy interface

`IsReachable` method returns whether the `GameObject` is reachable from the user or not.
`DefaultReachableStrategy.IsReachable` method returns true if a raycast (`EventSystem.RaycastAll`) at the pivot position hits the `GameObject`. If that point is blocked, it retries at up to 4 points inside the visible rect of the `RectTransform` that avoid the blocking object.
See the note in the [Operate GameObject](#operate-gameobject) section for details.

You should replace this when you want to customize the raycast point (e.g., randomize position, specify camera).



### IGameObjectMatcher interface

If your game title uses a custom UI framework that is not uGUI compatible and/or requires custom conditions for searching, you can implement the `IGameObjectMatcher` interface.
The custom matcher can be specified as an argument to the `GameObjectFinder.FindByMatcherAsync` method.

A matcher must implement the following members:

- `ComponentType` property to return the component type that `GameObjectFinder` uses to collect candidate `GameObjects` before evaluating `IsMatch`. Return `typeof(Transform)` if the matcher has no component criterion. An interface or other non-`Component` type is also allowed; `GameObjectFinder` then falls back to `typeof(Transform)` for candidate collection and `IsMatch` does the filtering
- `IsMatch` method to determine whether the specified `GameObject` matches the criteria

For example, the built-in `ButtonMatcher` class's `IsMatch` method returns `true` for `GameObjects` that match the specified button element `name`, `path`, `text`, and `texture`.



### IPaginator interface

If your game title uses a custom pageable or scrollable UI components (e.g., Scroller, Carousel, Paged dialog), you can implement the `IPaginator` interface.
The custom paginator can be specified as an argument to the `GameObjectFinder.FindByMatcherAsync` method.

A paginator must implement the following methods:

- `ResetAsync` method to navigate to the top page
- `NextPageAsync` method to navigate to the next page
- `HasNextPage` property to return whether there is a next page

> [!IMPORTANT]\
> `NextPageAsync` must eventually return `false`. Callers (e.g., `GameObjectFinder`) loop on the return value, so when the page position cannot advance (e.g., the layout has not been calculated yet), it must return `false` instead of `true`; otherwise the caller loops forever.

In addition, a paginator must meet the following requirements:

- The `TargetComponent` property setter accepts the pageable component to be controlled. It must accept `null`, reset the internal state tied to the previous target component (`PaginatorPool` reassigns pooled instances), and throw `ArgumentException` for an unsupported component type
- `ResetAsync`, `NextPageAsync`, and `HasNextPage` throw `InvalidOperationException` when the target component is not set
- Implement `IPaginator<TComponent>` instead of `IPaginator` to make the paginator selectable by `PaginatorPool.Rent(targetComponent)`
- `PaginatorPool` creates instances by invoking the public constructor via reflection. Annotate every public constructor with `[UnityEngine.Scripting.Preserve]` so that managed code stripping does not remove it from the Player build; for the implicit default constructor, annotate the class instead
- A paginator must have a public constructor; `PaginatorPool` cannot invoke a non-public constructor, even with registered constructor arguments
- A paginator must have exactly one public constructor whose parameters all have default values. If it has multiple public constructors or a parameter without a default value, register it with explicit constructor arguments via `PaginatorPool.Register<T>(args)`; without them, `PaginatorPool.Rent` throws `InvalidOperationException`



### IOperator interface

If your game title uses a custom UI framework that is not uGUI compatible, you can implement the `IOperator` interface.

A sub-interface of the `IOperator` (e.g., `IClickOperator`) must be implemented to represent the type of operator.
An operator must implement the `CanOperate` method to determine whether an operation, such as a click, is possible and the `OperateAsync` method to execute the operation.

[OperatorPool](#operatorpool) creates operator instances by invoking the public constructor via reflection, so the constructor must meet the following:

- Annotate every public constructor with `[UnityEngine.Scripting.Preserve]` so that managed code stripping does not remove it from the player build; for the implicit default constructor, annotate the class instead.
- The operator must have a public constructor; `OperatorPool` cannot invoke a non-public constructor, even with registered constructor arguments.
- Each parameter of the public constructor must have a default value, unless its value is passed to the `OperatorPool` constructor (see [Dependency Injection](#dependency-injection)).
- If the operator has multiple public constructors or a parameter that cannot be resolved as above, register it with constructor arguments (see [Dependency Injection](#dependency-injection)); otherwise, `OperatorPool.Rent` throws `InvalidOperationException`.

> [!IMPORTANT]\
> Until test-helper.monkey v0.14.0, it took screenshots and output logs in the caller. However, this has been changed to `OperateAsync` responsible.

> [!TIP]\
> All operators implement an overload method that takes only a `GameObject` for monkey testing.



## Run on player build

The "Define Constraints" is set to `UNITY_INCLUDE_TESTS || INCLUDE_COM_NOWSPRINTING_TEST_HELPER` in this package's assembly definition files, so it is generally excluded from player builds.

To use the feature in player builds, add `INCLUDE_COM_NOWSPRINTING_TEST_HELPER` to the scripting symbols at build time.

> [!TIP]\
> How to set custom scripting symbols, see below:  
> [Manual: Custom scripting symbols](https://docs.unity3d.com/Manual/custom-scripting-symbols.html)



## Roslyn analyzers

This package includes Roslyn analyzers that diagnose the usage of this package's APIs.
They apply to assemblies that reference the `TestHelper.UI` assembly.

> [!NOTE]\
> The analyzers require Unity 2022.3.12f1 or later.
> Unity 2020.2 through 2022.3.11 cannot load them and reports warning CS8032. Unity 2019.4 through 2020.1 ignores them.

Diagnostic IDs use the `TestHelperUI` prefix with the category encoded in the first digit.

### Usage (TestHelperUI1xxx)

Rules about how to use this package's APIs.

| Id | Title | Severity |
|----|-------|----------|

### Alternative (TestHelperUI2xxx)

Rules to use this package's APIs instead of the Unity standard APIs.

| Id | Title | Severity |
|----|-------|----------|

### Performance (TestHelperUI3xxx)

Rules about usage to avoid at runtime.

| Id | Title | Severity |
|----|-------|----------|
| [TestHelperUI3002](Documentation~/rules/TestHelperUI3002.md) | OperatorPool.RentAll is called without a list | ℹ️ |

### Extensibility (TestHelperUI4xxx)

Rules for authors of custom operators, matchers, and paginators.

| Id | Title | Severity |
|----|-------|----------|
| [TestHelperUI4001](Documentation~/rules/TestHelperUI4001.md) | IOperator registered to OperatorPool has no usable public constructor | ❌ |
| [TestHelperUI4002](Documentation~/rules/TestHelperUI4002.md) | Constructor parameter of IOperator registered without arguments cannot be resolved | ❌ |
| [TestHelperUI4003](Documentation~/rules/TestHelperUI4003.md) | Constructor of IOperator registered to OperatorPool is not preserved | ⚠️ |
| [TestHelperUI4004](Documentation~/rules/TestHelperUI4004.md) | IOperator with multiple public constructors is registered without arguments | ❌ |
| [TestHelperUI4005](Documentation~/rules/TestHelperUI4005.md) | IOperator implementation does not implement a sub-interface | ℹ️ |
| [TestHelperUI4006](Documentation~/rules/TestHelperUI4006.md) | IPaginator registered to PaginatorPool has no usable public constructor | ❌ |
| [TestHelperUI4007](Documentation~/rules/TestHelperUI4007.md) | Constructor parameter of IPaginator registered without arguments cannot be resolved | ❌ |
| [TestHelperUI4008](Documentation~/rules/TestHelperUI4008.md) | Constructor of IPaginator registered to PaginatorPool is not preserved | ⚠️ |
| [TestHelperUI4009](Documentation~/rules/TestHelperUI4009.md) | IPaginator with multiple public constructors is registered without arguments | ❌ |
| [TestHelperUI4010](Documentation~/rules/TestHelperUI4010.md) | IPaginator implementation does not implement IPaginator&lt;TComponent&gt; | ⚠️ |
| [TestHelperUI4011](Documentation~/rules/TestHelperUI4011.md) | No public constructor of IOperator matches the arguments of OperatorPool.Register | ❌ |
| [TestHelperUI4012](Documentation~/rules/TestHelperUI4012.md) | No public constructor of IPaginator matches the arguments of PaginatorPool.Register | ❌ |



## Troubleshooting

### GameObjectFinder

#### Thrown TimeoutException

##### Not found

If no `GameObject` is found that matches the specified name, path, or matcher, throws a `TimeoutException` with the following message:

By name:

```
GameObject (name=Button) is not found.
```

By path:

```
GameObject (path=Path/To/Button) is not found.
```

By matcher:

```
GameObject (type=UnityEngine.UI.Button, text=START) is not found.
```

##### Not reachable

If `GameObject` is found that matches the specified name, path, or matcher but not reachable, throws a `TimeoutException` with the following message:

```
GameObject (name=CloseButton) is found, but not reachable.
```

If you need more details, pass an `ILogger` instance to the constructor of `DefaultReachableStrategy`, like this:

```
var reachableStrategy = new DefaultReachableStrategy(verboseLogger: Debug.unityLogger);
var finder = new GameObjectFinder(reachableStrategy: reachableStrategy);
var result = await finder.FindByNameAsync("StartButton", reachable: true);
```

If the following message is printed, the specified object is off-screen:

```
Not reachable to CloseButton(-2278), position=(515,-32). Raycast is not hit.
```

If the following message is printed, other object is hiding the pivot position of the specified object:

```
Not reachable to BehindButton(-2324), position=(320,240). Raycast hit other objects: [BlockScreen, FrontButton]
```

When the object is only partially hidden, `DefaultReachableStrategy` retries automatically at unblocked points inside its visible rect (one message is printed per miss).
This retry works only when both the target and the blocking object are uGUI elements (`RectTransform`); if either is a 2D/3D object hit through `PhysicsRaycaster`/`Physics2DRaycaster`, only the pivot position is checked.
The solutions below apply when the object is fully hidden, off-screen, or a 2D/3D object.

Solutions will be considered in the following order of priority:

1. Adjust the pivot position of the target GameObject to be in-screen and not hidden by other objects.
2. Adjust the location where the raycast is sent using annotation components such as `ScreenOffsetAnnotation`.
3. Customize `IReachableStrategy` to make special decisions for specific GameObjects

If the cause is hidden by other objects, you can choose the following solutions:

1. If the raycast hit object is not the interactable, turn off the `raycastTarget` property.
2. Makes the raycast hit object a child of the target object, so bubbles up.

##### Not interactable

If `GameObject` is found that matches the specified name, path, or matcher but not interactable, throws a `TimeoutException` with the following message:

```
GameObject (name=Button) is found, but not interactable.
```

#### Thrown MultipleGameObjectsMatchingException

If multiple `GameObjects` matching the condition are found, throw `MultipleGameObjectsMatchingException` with the following message:

```
Multiple GameObjects matching the condition (name=Button) were found.
```

#### Visualizer

Using the `IVisualizer` can help you investigate why a `GameObject` cannot be found.

`DefaultDebugVisualizer` shows visual indicators when "not reachable" or "not interactable" occurs.
"not reachable" is indicated by a red eye icon with a slash, and "not interactable" is indicated by a red hand icon with a slash.

To use it, simply pass an instance to the `GameObjectFinder` constructor, like this:

```csharp
using var visualizer = new DefaultDebugVisualizer();
var finder = new GameObjectFinder(visualizer: visualizer);
```



### Operators

#### Log messages

Built-in operators output log messages such as the following immediately before an operation:

```
UguiClickOperator operates to StartButton(-12345), screenshot=UguiMonkeyAgent01_0001.png
```

This log message is output just before the operator `UguiClickOperator` operates on the `GameObject` named `StartButton`.
"UguiMonkeyAgent01_0001.png" is the screenshot file name taken just before the operation.

#### Visualizer

Using the `IVisualizer` can help visualize the operator's operation.

`DefaultDebugVisualizer` shows a ripple effect on the screen position of the operation.

To use it, simply pass an instance to the operator's constructor, like this:

```csharp
using var visualizer = new DefaultDebugVisualizer();
var clickOperator = new UguiClickOperator(visualizer: visualizer);
```

If you use operators with `OperatorPool`, you can inject the visualizer into the operator instance via the constructor arguments or properties when registering the operator type in the pool, like this:

```csharp
using var visualizer = new DefaultDebugVisualizer();
var operatorPool = new OperatorPool(visualizer: visualizer);
```



### Monkey

#### Thrown TimeoutException

If thrown `TimeoutException` with the following message:

```
Interactive component not found in 5 seconds
```

This indicates that no `GameObject` with an interactable component appeared in the scene within specified seconds.
`GameObject` determined to be Ignored will be excluded, even if they are interactable.
`GameObject` that are not reachable by the user are excluded, even if they are interactable.

More details can be output using the verbose option (`MonkeyConfig.Verbose`).

The waiting seconds can be specified in the `MonkeyConfig.SecondsToErrorForNoInteractiveComponent`.
If you want to disable this feature, specify `0`.


#### Thrown InfiniteLoopException

If thrown `InfiniteLoopException` with the following message:

```
Found loop in the operation sequence: [44030, 43938, 44010, 44030, 43938, 44010, 44030, 43938, 44010, 44030]
```

This indicates that a repeating operation is detected within the specified buffer length.
The pattern `[44030, 43938, 44010]` is looped in the above message.
Numbers are the instance ID of the operated `GameObject`.

The detectable repeating pattern max length is half the buffer length.
The buffer length can be specified in the `MonkeyConfig.BufferLengthForDetectLooping`.
If you want to disable this feature, specify `0`.


#### Verbose log messages

You can output details logs when the `MonkeyConfig.Verbose` is true.

##### Lottery entries

```
Lottery entries: [
  StartButton(30502):Button:UguiClickOperator,
  StartButton(30502):Button:UguiClickAndHoldOperator,
  MenuButton(30668):Button:UguiClickOperator,
  MenuButton(30668):Button:UguiClickAndHoldOperator
]
```

Each entry format is `GameObject` name (instance ID) : `Component` type : `Operator` type.

This log message shows the lottery entries that the monkey can operate.
Entries are made by the `IsInteractable` and `Operator.CanOperate` method.
`IsIgnore` and `IsReachable` are not used at this time.

If there are zero entries, the following message is output:

```
No lottery entries.
```

##### Ignored GameObject

If the lotteries `GameObject` is ignored, the following message will be output and lottery again.

```
Ignored QuitButton(30388).
```

##### Not reachable GameObject

If the lotteries `GameObject` is not reachable by the user, the following messages will be output and lottery again.

```
Not reachable to CloseButton(-2278), position=(515,-32). Raycast is not hit.
```

Or

```
Not reachable to BehindButton(-2324), position=(320,240). Raycast hit other objects: [BlockScreen, FrontButton]
```

The former output is when the object is off-screen, and the latter is when other objects hide the pivot position.
The position to send the raycast can be arranged using annotation components such as `ScreenOffsetAnnotation`.

##### No GameObjects that are operable

If all lotteries `GameObject` are not operable, the following message is displayed.
If this condition persists, a `TimeoutException` will be thrown.

```
Lottery entries are empty or all of not reachable.
```

#### Visualizer

Using the `IVisualizer` can help you investigate why a `GameObject` cannot be operated on.

`DefaultDebugVisualizer` shows visual indicators when "not reachable" or "ignored" occurs.
"not reachable" is indicated by a red eye icon with a slash, and "ignored" is indicated by a yellow lock icon.

To use it, simply set an instance to the `MonkeyConfig`, like this:

```csharp
using var visualizer = new DefaultDebugVisualizer();
var config = new MonkeyConfig()
{
    Visualizer = visualizer,                                // for use by GameObjectFinder and Monkey
    OperatorPool = new OperatorPool(visualizer: visualizer) // for use by operators
        .Register<UguiClickOperator>()
};
await Monkey.Run(config);
```



## Installation

### 1. Install via Package Manager window

1. Open the Project Settings window (**Editor > Project Settings**) and select **Package Manager** tab (figure 1)
2. Click **+** button under the **Scoped Registries** and enter the following settings:
    1. **Name:** `package.openupm.com`
    2. **URL:** `https://package.openupm.com`
    3. **Scope(s):** `com.nowsprinting` and `com.cysharp`
3. Open the Package Manager window (**Window > Package Manager**) and select **My Registries** tab (figure 2)
4. Select **UI Test Helper** and click the **Install** button

> [!NOTE]\
> Do not forget to add `com.cysharp` into scopes. These are used within this package.

**Figure 1.** Scoped Registries setting in Project Settings window

![](Documentation~/ScopedRegistries_Dark.png#gh-dark-mode-only)
![](Documentation~/ScopedRegistries_Light.png#gh-light-mode-only)

**Figure 2.** My Registries in Package Manager window

![](Documentation~/PackageManager_Dark.png#gh-dark-mode-only)
![](Documentation~/PackageManager_Light.png#gh-light-mode-only)


### 2. Add assembly reference

1. Open your test assembly definition file (.asmdef) in **Inspector** window
2. Add **TestHelper.UI** into **Assembly Definition References**



## License

MIT License



## How to contribute

Open an issue or create a pull request.

Be grateful if you could label the PR as `enhancement`, `bug`, `chore`, and `documentation`.
See [PR Labeler settings](.github/pr-labeler.yml) for automatically labeling from the branch name.



## How to development

### Clone repo as a embedded package

Add this repository as a submodule to the Packages/ directory in your project.

```bash
git submodule add git@github.com:nowsprinting/test-helper.ui.git Packages/com.nowsprinting.test-helper.ui
```

> [!WARNING]\
> Required installation packages for running tests (when embedded package or adding to the `testables` in manifest.json), as follows:
> - [Unity Test Framework](https://docs.unity3d.com/Packages/com.unity.test-framework@latest) package v1.3.4 or later
> - [TextMesh Pro](https://docs.unity3d.com/Packages/com.unity.textmeshpro@latest) package or [Unity UI](https://docs.unity3d.com/Packages/com.unity.ugui@latest) package v2.0.0 or later


### Run tests

Generate a temporary project and run tests on each Unity version from the command line.

```bash
make create_project
UNITY_VERSION=2019.4.40f1 make -k test
```

> [!WARNING]\
> You must select "Input Manager (Old)" or "Both" in the **Project Settings > Player > Active Input Handling** for running tests.


### Build and test analyzers

The analyzers are developed in the `TestHelper.UI.Analyzers~` .NET solution, not in Unity.

```bash
cd TestHelper.UI.Analyzers~
dotnet build -c Release TestHelper.UI.Analyzers  # Copies the dll into Runtime/
dotnet test
```

> [!IMPORTANT]\
> Commit the built `Runtime/TestHelper.UI.Analyzers.dll` once per pull request, right before pushing, after rebuilding it from the final source.
> CI does not build or commit the dll.


### Release workflow

The release process is as follows:

1. Run **Actions > Create release pull request > Run workflow**
2. Merge created pull request

Then, will do the release process automatically by [Release](.github/workflows/release.yml) workflow.
After tagging, [OpenUPM](https://openupm.com/) retrieves the tag and updates it.

> [!CAUTION]\
> Do **NOT** manually operation the following operations:
> - Create a release tag
> - Publish draft releases

> [!CAUTION]\
> You must modify the package name to publish a forked package.

> [!TIP]\
> If you want to specify the version number to be released, change the version number of the draft release before running the "Create release pull request" workflow.
