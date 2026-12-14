# Louna

A small 3D kids' game for phones, built in **Unity 6.6 (URP)** as a gameplay programming portfolio piece.

The child taps or drags on the screen to walk a character around a low-poly island, collects colour spheres that fill a progress bar, and sees a victory screen when the bar is full. There is no fail state and no reading needed to play.

![Systems overview](Docs/Diagrams/01_SystemsOverview.png)

## Features

- **Tap and drag to move** on a NavMesh, with a destination marker and a throttled re-path while dragging.
- **Controller / Pawn architecture** (borrowed from Unreal): the brain (input) is separate from the body (movement).
- **Idle / Walk state machine** with hysteresis, driving Mixamo animations whose playback speed matches the real speed.
- **Dead-zone follow camera.**
- **Colour sphere collectibles** with a pickup animation, sound, particle burst and progress bar.
- **Victory screen** over a blurred snapshot of the level, with Restart.
- **ColorTrail level tool**: lays sphere trails along a spline in the Editor, with live rebuild and gizmo preview.
- **Toon shader** (Wind Waker style) written in HLSL inside Shader Graph, plus a hand-written inverted-hull outline.
- **Mobile setup**: safe area, 60 FPS, no screen dimming, and a fix for Unity Remote touch input on Unity 6.6.
- **50 EditMode unit tests.**

## Getting started

1. Install **Unity 6000.6.0f1** with iOS and/or Android Build Support.
2. Install [Git LFS](https://git-lfs.com/), then clone:
   ```powershell
   git lfs install
   git clone https://github.com/emileveillette/Louna.git
   ```
3. Open the project in Unity Hub and open `Assets/Game/Scenes/Main Level.unity`.
4. Press Play. Click (or tap through Unity Remote 5) on the ground to move.

**Run the tests:** Window > General > Test Runner > EditMode > Run All.

## Architecture

The game is split into input, brain, body and presentation. Collectibles reach the UI only through events, so senders never know who is listening.

| Layer | Classes | Job |
|---|---|---|
| Input | `TapInputReader`, `TapDetector` | One `<Pointer>` action for touch and mouse; decides tap vs drag |
| Brain | `Controller`, `PlayerController` | Turns a screen point into a destination on Ground / Obstacle layers |
| Body | `Pawn`, `CharacterPawn`, `LocomotionStateMachine` | Only class that talks to the `NavMeshAgent`; raises `LocomotionChanged` |
| Presentation | `CharacterAnimator`, `CameraFollow`, `CollectionBar`, `VictoryScreen` | React to events, never poll |
| Collectibles | `ColorSphere`, `ColorCollector`, `CollectionProgress`, `ColorTrail` | Count pickups, raise `ProgressChanged` and `Completed` once |

**From a tap to the victory screen:**

![Event flow](Docs/Diagrams/02_EventFlow.png)

**Project layout:** the Editor assembly references Gameplay but never ships in a build, and the tests reference Gameplay without the game knowing they exist.

![Project layout](Docs/Diagrams/03_ProjectLayout.png)

```
Assets/
├── Game/                 Our own content
│   ├── Scripts/
│   │   ├── Gameplay/     Louna.Gameplay.asmdef (Framework, Player, Characters, Input,
│   │   │                 Cameras, Collectibles, Effects, UI, Core)
│   │   └── Editor/       Louna.Editor.asmdef (ColorTrailEditor, AnimationImportRules,
│   │                     UnityRemoteInputBridge)
│   ├── Shaders/          Toon (ToonLit, ToonLighting.hlsl, Outline), UI (KawaseBlur)
│   ├── Scenes/           Main Level + test scenes
│   └── Animation, Audio, Materials, Prefabs, Textures, VFX
├── Packs/                Third-party art (low poly rocks and vegetation)
└── Unity/                Engine content: URP template, settings, tests (EditMode)
Docs/                     Technical documentation, diagrams, guides
```

## Engineering practices

| Practice | Where it shows | Why it matters |
|---|---|---|
| Pure logic out of MonoBehaviours | `TapDetector`, `LocomotionRules`, `DeadZoneFollow`, `CollectionProgress`, `TrailLayout` | Tested in milliseconds without a scene |
| Unit tests | 50 EditMode tests in 7 files | Rules are locked before tuning starts |
| Assembly definitions | Gameplay, Editor, Tests | Faster recompiles, Editor code never ships |
| Namespaces by feature | `Louna.Gameplay.Player`, `.Characters`, `.Collectibles`... | Code is found by what it does |
| Events over polling | `Tapped`, `Dragged`, `LocomotionChanged`, `ProgressChanged`, `Completed` | Listeners react once; senders stay decoupled |
| Subscribe in `OnEnable`, unsubscribe in `OnDisable` | Every listener | No leaks or calls into destroyed objects |
| Encapsulation | `internal` possession hooks, `[SerializeField] private` fields | The controller/pawn link cannot get out of sync |
| Fail loudly | `Debug.Assert`, constructor checks, `OnValidate` clamps | Bad setup shows in the Editor, not as a later null reference |
| Cached hashes and components | `Animator.StringToHash`, `Shader.PropertyToID` | No string hashing per frame |
| Editor tooling | `ColorTrailEditor`, `AnimationImportRules` | Designers get repeatable results without code |

## Shaders

- **ToonLit** (Shader Graph + `ToonLighting.hlsl`): banded main light with shadows in the same tinted band, point and spot lights with hard falloff (Forward and Forward+), rim light, alpha and vertex colour support.
- **Outline.shader**: inverted hull drawn in the `SRPDefaultUnlit` pass, constant pixel width, SRP Batcher compatible.
- **KawaseBlur.shader**: 4 bilinear samples per pass, run once on a quarter-size snapshot for the victory background.

More detail: [Shaders/Toon/README.md](Assets/Game/Shaders/Toon/README.md) and [ToonLighting_Explained.pdf](Docs/ToonLighting_Explained.pdf).

## Performance

Measured with the Unity Profiler on the Mobile URP path (desktop Editor, Dec 2026):

| Metric | Mobile path |
|---|---|
| Draw calls / SetPass | 182 / 99 |
| Triangles | 146,000 |
| Game CPU (PlayerLoop, median) | 3.2 ms |
| All gameplay `Update` calls | ~0.07 ms |
| Gameplay GC allocations | 0 |

Putting sphere Animators to sleep until pickup cut animation time by about 75% (0.39 ms to 0.09 ms per frame). Next steps are listed in the [technical documentation](Docs/Louna_Technical_Documentation.pdf): shared materials so spheres keep the SRP Batcher, baking the colour grade to drop post-processing, and terrain and shadow tuning for a top-down camera.

## Roadmap

- Treasure chest broken with taps (`IInteractable`, pure `Health` class, VFX).
- Object pool for bursts and spawned spheres.
- Game state machine (Playing / Victory) and level data in a ScriptableObject.
- Stylized reflective water.
- iOS (TestFlight) and Android builds.

## Documentation

- [Technical documentation (PDF)](Docs/Louna_Technical_Documentation.pdf)
- [Mixamo character setup](Docs/MixamoCharacterSetup.md)
- [Toon lighting explained (PDF)](Docs/ToonLighting_Explained.pdf)

## Credits

- Character and animations: [Mixamo](https://www.mixamo.com/).
- Environment: Low Poly Rocks Pack and Low Poly Vegetation Pack, in `Assets/Packs` (see each pack's `_READ_ME` folder for its license).
