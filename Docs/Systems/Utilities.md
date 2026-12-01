# Utilities (`benjohnson`)

`Assets/Scripts/Utilities/` — reusable, game-agnostic infrastructure. **Never reference `ggo2026` code
from here.** Use these before writing new infrastructure.

| System | Files | Use it for |
|---|---|---|
| [Singleton](#singletont) | `Singleton.cs` | One global instance of a MonoBehaviour |
| [State machine](#state-machine) | `StateMachine/` | Behaviour modes on a MonoBehaviour |
| [Scenes](#scene-loading) | `SceneController.cs`, `PersistenceCheck.cs` | Loading utility and environment scenes |
| [Transitions](#transitions) | `Transitions/` | Screen fades/wipes during scene changes |
| [Input](#input) | `InputManager.cs` | Pointer press / move / release and back (Escape) events |
| [Audio](#audio) | `Sound/` | One-shot SFX and looping music |
| [Save/load](#saveload) | `SaveLoad/SaveLoadSystem.cs` | JSON files in `persistentDataPath` |
| [Menu panels](#menu-panels) | `MenuPanel.cs` | UI panels that slide in from a chosen canvas edge and back out to hide |
| [Tooltips](Tooltips.md) | `Tooltips/` | Hover tooltips made of cards; see its own doc |
| [Misc](#misc) | `Utilities.cs`, `CanvasCameraAssigner.cs`, `MatchWorldCanvasToCamera.cs`, `DisableOnStart.cs`, `RendererTint.cs`, `UISlide.cs`, `PixelOutline.cs`, `GraphicFlash.cs`, `ScrollingSprite.cs`, `Bob.cs`, `UIBob.cs` | Small helpers |

## Singleton<T>

```csharp
public class MyManager : Singleton<MyManager>
{
    protected override void Awake() { base.Awake(); if (instance != this) return; /* init */ }
    protected override void OnDestroy() { base.OnDestroy(); /* cleanup */ }
}
// MyManager.instance
```

- First instance to `Awake` wins; duplicates destroy their GameObject.
- Overrides **must** call `base.Awake()` / `base.OnDestroy()`. After `base.Awake()`, return early if
  `instance != this` (see `InputManager`).
- `dontDestroyOnLoad` is optional and only needed outside the additive persistent-scene setup.
- Instances in other additive scenes may not exist yet in your `Awake`/`OnEnable`; retry in `Start`.

## State machine

```csharp
public enum EDoorState { Closed, Open }

public class Door : StateMachine<EDoorState>
{
    private void Awake()
    {
        states.Add(EDoorState.Closed, new DoorClosedState(EDoorState.Closed, this));
        states.Add(EDoorState.Open,   new DoorOpenState(EDoorState.Open, this));
        TransitionToState(EDoorState.Closed);
    }
}

public class DoorClosedState : BaseState<EDoorState>
{
    public DoorClosedState(EDoorState key, StateMachine<EDoorState> ctx) : base(key, ctx) { }
    public override void Enter() { }
    public override void Update() { }
    public override void Exit() { }
}
```

- Register states before the first `TransitionToState`.
- `TransitionToState(key, time)` exits the current state, waits `time` seconds (or **one frame** when 0),
  then enters the new one. A new request cancels a pending one. During the gap `HasState` is false and
  `Update` is not forwarded.
- `currentStateKey`, `HasState` for queries. Tick `logState` in the inspector to log transitions.
- `StateMachine.Update` is `protected` and non-virtual — a subclass must not declare its own `Update`
  (it would hide the base one). Put per-frame work in the state's `Update`.
- Real example: `BoardView` with `BoardIdleState` / `BoardAnimatingState`.

## Scene loading

`SceneController` (in `PersistentScene`) distinguishes:

- **Utility scenes** — loaded additively and kept: `LoadUtility(name)`, `UnloadUtility(name)`.
  The inspector list `startupUtilityScenes` is loaded on `Start`.
- **Environment scene** — exactly one at a time, swapped behind a transition:
  `LoadEnvironment(name, transitionInfo = null, startClosed = false)`. Ignored while a transition is running.
  `startClosed` skips the close animation (the close behaviour runs with duration 0, so it snaps to
  covered) and only plays the open. `startupEnvironmentScene` is loaded on `Start` with `startClosed: true`.
- `LoadEnvironmentReloading(name, reloadUtilityScenes, transitionInfo = null)` does the same, but while the screen
  is covered it also unloads and loads again each listed utility scene (after the old environment unloads, before
  the new one loads). Used to start a new run by reloading the `UI` scene, where the run's state lives (see
  [Run End](RunEnd.md)).

`EnvironmentShown` (`Action<string>`) is raised with the scene's name once a new environment scene has loaded and
the transition has finished opening. `CurrentEnvironment` and `IsTransitioning` can be read at any time.

Always change gameplay scenes through `LoadEnvironment`, never `SceneManager` directly. Scenes must be
in Build Settings.

`PersistenceCheck` (prefab at `Assets/Scripts/Utilities/PersistenceCheck.prefab`): drop it in any scene
so pressing Play there reloads build index 0 (`PersistentScene`) when no `SceneController` exists.

## Transitions

```
SceneController.LoadEnvironment
  └─ TransitionController.Transition(info, switchScene)
        close behaviour (instantiate → Trigger(duration, colour) → …)
        switchScene coroutine (unload old env, load new env)
        destroy close; instantiate open → Trigger → destroy
```

- `TransitionController` is a `Singleton` on a `Canvas` (in `PersistentScene`). Behaviours are
  instantiated under it.
- `TransitionInfoSO` (**Create › Transition**) holds a `close` and an `open` entry, each with a
  `TransitionBehavior` prefab, colour and duration. The `SceneController` has a `defaultTransition`.
- Built-in behaviours (`Transitions/Prefabs/`): `FadeCloseTransition`, `FadeOpenTransition`,
  `WipeTransition` (open/close, horizontal/vertical). They use unscaled time, so they run while paused.
- New effect → subclass `TransitionBehavior`, implement `IEnumerator Trigger(float duration, Color color)`,
  make a prefab, reference it from a `TransitionInfoSO`.
- `TransitionTrigger` component: set `sceneName` + `transition`, call `TransitionToEnvironment()` from a
  UnityEvent (e.g. a UI Button).
- `try/finally` guarantees the overlay is destroyed and the lock released even if loading fails.

## Input

`InputManager` (in `GameUtilities`) wraps the Input System so gameplay never touches it directly.

```csharp
InputManager.instance.PointerPressed  += OnPressed;   // Action<Vector2> screen pixels
InputManager.instance.PointerMoved    += OnMoved;
InputManager.instance.PointerReleased += OnReleased;
InputManager.instance.BackPressed     += OnBack;      // Escape or gamepad east button
InputManager.instance.AutoplayPressed += OnAutoplay;  // Ctrl+K, toggles BoardView autoplay
InputManager.instance.MutePressed     += OnMute;      // M, toggles MusicManager mute
Vector2 pos = InputManager.instance.PointerPosition;
```

- Actions are created in code (`<Pointer>/press`, `<Pointer>/position`, back on `<Keyboard>/escape` and
  `<Gamepad>/buttonEast`, autoplay on a `ButtonWithOneModifier` composite of `<Keyboard>/ctrl` +
  `<Keyboard>/k`, mute on `<Keyboard>/m`), so mouse, touch and pen all work
  and no input asset needs wiring.
- Always unsubscribe in `OnDisable`. Because the manager lives in another scene, subscribe again in
  `Start` if it was null in `OnEnable` (pattern in `BoardView.TrySubscribe`).
- Only pointer input exists today. Add keyboard/gamepad actions here rather than reading devices elsewhere.

## Audio

Both are `Singleton`s. `SFXManager` is on the **SFX Manager** object in `GameUtilities`. `MusicManager`
needs an `AudioSource` assigned and **is not placed in a scene yet**; add it to `GameUtilities` before use.

```csharp
[SerializeField] private SoundProfileSO matchSound; // asset: clips[], volume, pitch range, min interval
SFXManager.instance.PlaySound(matchSound);
SFXManager.instance.PlaySound(matchSound, 1.2f);    // pitch multiplier, e.g. rising per pop in a chain
SFXManager.instance.PlaySoundAtPosition(matchSound, worldPos);

MusicManager.instance.PlayMusic(clip, 0.8f);  // loops; per-track volume × master volume
MusicManager.instance.PlayMusic(clip, 0.8f, loop: false); // plays once
MusicManager.instance.SetMusicVolume(0.5f);
// MusicManager.instance.CurrentClip / IsPlaying report the music source's state
MusicManager.instance.ToggleMute();           // also bound to M; SetMuted(bool), IsMuted
```

- **Mute.** `MusicManager` subscribes to `InputManager.MutePressed` (M key) and toggles `AudioSource.mute`.
  Muted music keeps playing silently, so `IsPlaying` stays true and `MusicPlaylist` still advances.
  Mute is separate from `Volume` and is not saved between sessions.

### MusicPlaylist

`Sound/MusicPlaylist.cs`. Add it to the same object as `MusicManager` (it requires one). It plays `tracks`
in order, each once at `trackVolume`, starting the next when the previous ends. `loopPlaylist` restarts
from the first track after the last; `playOnStart` starts it in `Start`. Empty slots are skipped.

- `Play(startIndex)` replaces whatever music is playing. `Stop()` stops the playlist and the music.
- If other code calls `PlayMusic` with a different clip, the playlist stops and leaves that music playing.
- Don't stop it with `MusicManager.StopMusic()`: the playlist reads that as the song ending and plays the
  next one. Call `MusicPlaylist.Stop()` instead.

### VolumeStepper

`Sound/VolumeStepper.cs`. A − / + control for one master volume (`channel`: Music or SFX), wired to a
minus and a plus `Button` and an optional `TMP_Text` showing the volume as a percentage. Each press moves
the volume by `step` (default 0.1), snapped to whole steps and clamped to 0–1; the button at either end is
disabled. The value is read from and written to the manager (`MusicManager.Volume` / `SFXManager.Volume`),
so it survives the control's scene reloading. If the manager is missing, the label shows `-` and both
buttons are disabled. Volumes are not saved between sessions yet.

### SFXManager

- **Voices.** In `Awake` it creates `voiceCount` (default 8) child objects named `Voice n`, each with an
  `AudioSource`. Every sound takes a free voice; when all are busy, the one that started longest ago is
  cut off and reused. Sounds played in quick succession therefore overlap, but never more than
  `voiceCount` at once.
- **`effectsSource`** is an optional template: each voice copies its output mixer group, priority and 3D
  distance settings. It is never played itself.
- **Pitch** is set per voice: a random value between the profile's `minPitch` and `maxPitch`, times the
  `pitch` argument.
- **`PlaySound`** is 2D (`spatialBlend` 0). **`PlaySoundAtPosition`** moves the voice to the point and
  plays fully 3D (`spatialBlend` 1).
- **Volume:** profile `volume` × master `volume` (`SetVolume`), applied when a sound starts.
- **Missing clips:** a null profile or one with no clips plays nothing and warns once (per profile).

### SoundProfileSO

`Sound/SoundProfileSO.cs`. **Create › Sound Profile**. One asset per sound, referenced by whatever plays it,
so the same sound can be reused (e.g. one pop sound for the board and a UI button). Check `HasClips`
before playing an optional sound to stay silent without a warning.

`MinInterval` is tracked **per asset**, so it applies across everything sharing that profile: two scripts
playing the same profile in the same frame play it once.

| Field | Default | Meaning |
|---|---|---|
| `clips` | – | One is picked at random per play |
| `volume` | 0.75 | Per-sound volume |
| `minPitch`, `maxPitch` | 1, 1 | Random pitch range per play |
| `minInterval` | 0 | Seconds before the profile can play again; sooner plays are skipped. Use it to thin out very rapid sounds such as pops |

## Save/load

Static `SaveLoadSystem`, JSON via `JsonUtility` in `Application.persistentDataPath/<name>.json`.

```csharp
SaveLoadSystem.Save(data, "run");                       // atomic: temp file then swap
if (SaveLoadSystem.TryLoad("run", out RunSave data)) { }
SaveLoadSystem.Exists("run"); SaveLoadSystem.Delete("run");
```

- Data must be a `[Serializable]` class/struct. No dictionaries, no top-level arrays/lists (wrap them).
  `ScriptableObject` references don't serialize meaningfully — store IDs/names instead.
- Prefer `TryLoad` over `Load` (which returns `null`/default silently on failure).
- File names are validated; invalid characters throw `ArgumentException`.
- On WebGL, `persistentDataPath` is IndexedDB-backed — test saving there if WebGL is chosen.

## Menu panels

`MenuPanel` goes on a UI panel object (it adds a `CanvasGroup`). Where the panel sits in the editor is where it
rests when shown.

```csharp
panel.Show();                    // activates, slides in from past the Slide From edge
panel.Hide(() => ClearRows());   // slides back out, deactivates, then calls back
MenuPanel.SetShown(go, false, onHidden); // animated if go has a MenuPanel, else SetActive
MenuPanel.GetShown(go);                  // IsShown, else activeSelf
```

- `slideFrom` (`Bottom` by default, or `Top`, `Left`, `Right`; also the `SlideFrom` property) picks the canvas
  edge it slides in from and back out to.
- The hidden position is worked out on every show and hide: the whole panel goes `extraDistance` past the
  `slideFrom` edge of the root canvas, so it stays correct when the canvas resizes.
- `duration` (0.35 s), `showCurve` (ease out), `hideCurve` (ease in), `useUnscaledTime` (on).
- `showDelay` (0 s): on a show from hidden, the panel waits this long just past its edge (clicks blocked) before
  sliding in. It is re-placed every frame while waiting, so it works on a child of a panel that is still sliding
  in, e.g. a Skip button that follows its screen up. Hides and a show that reverses a hide aren't delayed.
- Nested panels: a `MenuPanel` inside another `MenuPanel` (e.g. that Skip button) cancels out the slides of the
  panels above it while it slides itself, so it only ever moves towards or away from its own `slideFrom` edge,
  which can differ from the panel's. If it arrives before a parent panel, it holds still until the parent
  arrives too. Its hidden position is worked out as if the parents were at rest. When it isn't sliding, it
  moves with its parent as normal (e.g. when a covered panel slides back in with the button already shown).
- Clicks are blocked (`CanvasGroup.blocksRaycasts`) while it moves. `interactable` is left alone so buttons
  don't flash their disabled tint.
- Only the topmost panel takes clicks. Shown panels are kept in the order they were shown; every panel but
  the last has `blocksRaycasts` off until the ones above it start hiding (`IsTopmost`). E.g. the deck menu
  opened over the reward list makes the list's rows and Skip button unclickable until the deck closes.
- `hidesPanelsBelow` (off by default; on for the deck menu): when the panel shows, every other shown panel
  slides out, and when it starts hiding they slide back in, in their old order. While hidden this way a panel
  is `IsCovered`: `IsShown` is false but `GetShown` stays true, since its screen is still logically open. Other
  code calling `Show` or `Hide` on a covered panel takes it over, so it isn't brought back later. Only panels
  shown when it opens are covered (one shown on top of it afterwards stays), and activating it with
  `SetActive` covers nothing. Covered panels' `Shown` / `Hidden` events fire as they slide.
- `closeButton` (optional): the menu's close button. While the panel is the top one (`IsTopmost`), resting and
  the button can be clicked, back (`InputManager.BackPressed`, i.e. Escape) presses it with `onClick.Invoke()`,
  so whatever the button does (e.g. `DeckScreen.Close`) runs as if clicked. Back only ever reaches the top
  panel: if it has no close button, back does nothing, so it never skips a screen or closes a menu underneath.
  One press closes at most one menu. Leave it empty on screens back shouldn't close, e.g. the reward list,
  whose button skips the rewards. Also settable in code (`CloseButton`).
- `closeButtonHides` (on): clicking the close button also hides the panel, so a simple popup needs no script.
  It skips the hide if a script on the same button already hid it. Turn it off if the button doesn't always
  close the menu.
- Back needs the `InputManager` to exist when the panel shows (it subscribes in `OnEnable`).
- Use a `MenuPanel` on every popup screen, so they all stack, slide and block input the same way.
- `Show` during a hide slides back from where it is and drops the hide's callback; `Show` on a shown panel
  only brings it to the top. `HideImmediate` skips the slide. `Shown` / `Hidden` events fire when a slide finishes.
- Deactivating the object from outside stops the slide and drops the pending callback.
- Callers use `SetShown` / `GetShown` so a panel works with or without a `MenuPanel` on it.
- `blocksGameInput` (on by default): while the panel is active, the static `MenuPanel.IsInputBlocked` is true.
  Gameplay input checks it (`BoardView` ignores the pointer), so nothing happens behind an open menu. A panel
  left active in the scene with no script to hide it blocks the board until it is closed.
- `isMenu` (on by default): untick it for HUD pieces that only need the slide (e.g. the swap counter and End
  Turn button). They then don't block game input, join the stack, get hidden by **Hides Panels Below** or answer
  back, and take clicks whenever they aren't sliding.

## Misc

| Type | What it does |
|---|---|
| `Utilities.SpriteUtils.GetPixels(sprite)` | Pixels of a sprite slice (texture must be readable) |
| `Utilities.InputUtils.MouseScreenPosition / MouseWorldPosition` | Direct mouse reads. Prefer `InputManager` for gameplay |
| `Utilities.RandomUtils.RandomEnumValue<T>()` | Random enum value |
| `CanvasCameraAssigner` | Waits for `Camera.main` (which lives in the `Camera` scene) and assigns it to the canvas |
| `MatchWorldCanvasToCamera` | `[ExecuteAlways]` — sizes/centres a world-space canvas to fill the camera view |
| `DisableOnStart` | Deactivates its GameObject in `Start` (handy for editor-only helpers) |
| `RendererTint.Multiply(root, tint)` | Multiplies the RGB of sprites, trail gradients and single-colour particles under a freshly spawned object, keeping their alpha. Multiplies again if called again |
| `PixelOutline` | Component for a UI Graphic: a rounded pixel outline (`colour`, `thickness` 0–3 px, `pixelsPerUnit` 16) made of offset copies behind it. Needs no material or sprite margin. Exact on white art; on coloured art the outline is darkened by the art |
| `ScrollingSprite` | Component for a Tiled-mode SpriteRenderer: scrolls it along X at `speed` world units/s (negative = left; randomly varied by up to ±`speedVariance`, default 10%, picked once on Awake) forever, starting at a random point within one tile when `randomizeStartOffset` is on (default), snapping back by one tile width so the loop is seamless. The renderer's width must cover the camera view plus one tile. Used on the parallax background layers in the `Camera` scene |
| `Bob` | Component: bobs its object up and down on a sine wave around its starting local position (`amplitude` local units, `period` seconds per cycle, randomly varied by up to ±`periodVariance`, default 10%, picked once on Awake). `randomizePhase` (on by default) starts each object at a random point in the cycle so several don't move in sync. It overwrites `localPosition` every frame, so put it on a parent of anything other code moves. Disabling it puts the object back where it started. For UI use `UIBob` |
| `UISlide` | Static coroutine helpers for UI pieces that slide and fade in and out one after another (the shop's items). `SetHidden(rect, rest, offset)` puts it at `rest + offset`, invisible and not clickable; `SetShown(rect, rest)` puts it back. `In(rect, rest, duration, curve)` and `Out(rect, rest, offset, duration, curve)` slide from wherever it is and fade it (alpha through a `CanvasGroup`, added if missing), so a slide cut short can turn round. Run them with `StartCoroutine` or `yield return` them. Unscaled time. Turn off any layout group over the element first, or the layout may put it back mid-slide |
| `UIBob` | Component for a RectTransform: the UI version of `Bob`. Bobs `anchoredPosition` (captured on enable) by `amplitude` canvas units (default 4), with the same `period`, `periodVariance` and `randomizePhase`. `snap` (on by default) rounds the offset to multiples of `snapStep` (default 1 unit) so pixel art and text move in clean steps instead of shimmering. `useUnscaledTime` (on by default) keeps it bobbing while paused. Layout groups overwrite child positions, so put it on a child of a layout element, not the layout child itself. Disabling it puts the element back where it started |
| `GraphicFlash` | Component for a UI Graphic: `Flash()` turns it `flashColour` (default white; alpha sets the strength) for `holdDuration` (default 0.08 s, always at least one frame), then fades back over `fadeDuration` (default 0, which snaps straight back, as most pixel art games do). A new flash restarts it; disabling clears it. Needs `flashShader` set to a UI shader with `_FlashColor` and `_FlashAmount`, such as `GGO2026/UI Flash` (`Assets/Art/Shaders/UIFlash.shader`, UI/Default plus the flash, masks still work). It gives the Graphic its own material instance, replacing any it had, and logs an error if the shader is missing |
