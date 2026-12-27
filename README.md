# benjohnson.scenemanagement

Additive scene management for Unity, with screen transitions.

A persistent scene stays loaded while **environment scenes** (levels, menus) are swapped behind a transition. **Utility scenes** (camera, object pooling and so on) can be loaded alongside them.

## Features

- One environment scene at a time, loaded additively
- Close, switch, open transition flow, with Fade and Wipe Right included
- Transitions still play when `Time.timeScale` is 0
- Utility scenes loaded at startup or on demand
- An event for when a new environment becomes visible
- A helper for pressing Play from any scene in the editor

## Requirements

- Unity with Unity UI (uGUI)
- The `benjohnson.singleton` package (**not included**). It provides the `Singleton<T>` base class for `SceneController` and `TransitionController`.

## Install

In Unity: **Window > Package Manager > + > Add package from git URL...** and paste:

    https://github.com/benjohnson000/SceneManagement.git

Or add it to your project's `Packages/manifest.json`:

    "com.benjohnson.saveload": "https://github.com/benjohnson000/SceneManagement.git"

## Setup

1. **Create a persistent scene** and put it at build index 0.
2. **Add the transition canvas.** Create a Canvas (Screen Space - Overlay, with a high sort order) and add `TransitionController`. Keep its Graphic Raycaster if transitions should block clicks.
3. **Add a `SceneController`** to an object in the persistent scene and set its fields:

   | Field | Purpose |
   |---|---|
   | Default Transition | Used when a load doesn't specify one. Assign `Fade` or `Wipe Right`. |
   | Startup Utility Scenes | Names of utility scenes to load at startup |
   | Startup Environment Scene | First environment scene. It plays only the "open" half of the transition. |

4. **Add every scene to Build Settings.**
5. **Optional:** to press Play from any scene in the editor, put an object with the `PersistenceCheck` component in each non-persistent scene. It loads scene 0 if no `SceneController` exists. Tag the object `EditorOnly` to strip it from builds.

## Usage

### From code

```csharp
using benjohnson.scenemanagement;

// Change environment using the default transition
SceneController.instance.LoadEnvironment("Level2");

// Or choose one (a TransitionInfoSO reference)
SceneController.instance.LoadEnvironment("Level2", wipeRight);

// Utility scenes
SceneController.instance.LoadUtility("ObjectPooling");
SceneController.instance.UnloadUtility("ObjectPooling");
```

### From a door, portal or button

Add `TransitionTrigger` to an object, set **Scene Name** and optionally **Transition**, then call `TransitionToEnvironment()` from a UnityEvent.

### Reacting to a new environment

```csharp
void OnEnable()  => SceneController.instance.EnvironmentShown += OnShown;
void OnDisable() => SceneController.instance.EnvironmentShown -= OnShown;

void OnShown(string sceneName)
{
    // The transition has finished opening; the player can see the scene.
}
```

## API

### `SceneController`

| Member | Description |
|---|---|
| `LoadEnvironment(sceneName, transitionInfo = null, startClosed = false)` | Swaps the environment scene. **Ignored if a transition is already running.** |
| `LoadUtility(sceneName)` | Loads a utility scene additively if it isn't loaded |
| `UnloadUtility(sceneName)` | Unloads a utility scene. Won't unload the current environment. |
| `CurrentEnvironment` | Current environment scene name, or `null` if none |
| `IsTransitioning` | `true` while an environment change is running |
| `EnvironmentShown` | Raised with the scene name after the transition opens |

## Custom transitions

A transition asset (**Create > Transition**) has a `close` and an `open` half, each with a behavior prefab, a color and a duration.

To make a new effect:

1. Subclass `TransitionBehavior`:

   ```csharp
   public override IEnumerator Trigger(float duration, Color color)
   ```

2. Handle `duration == 0` by jumping straight to the end state. This is used at startup.
3. Use `Time.unscaledDeltaTime` so it plays while the game is paused.
4. Make a full-screen UI prefab with your component and assign it to a transition asset. The controller instantiates it under its canvas and destroys it afterwards.

## Structure

```
Runtime/
├── SceneController.cs
├── PersistenceCheck.cs / .prefab
├── benjohnson.scenemanagement.asmdef
└── Transitions/
    ├── TransitionController.cs
    ├── TransitionBehavior.cs
    ├── TransitionInfoSO.cs
    ├── TransitionTrigger.cs
    ├── Fade.asset
    ├── Wipe Right.asset
    └── Prefabs/        # TC_ = close, TO_ = open, plus their scripts
```