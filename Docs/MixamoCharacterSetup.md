# Mixamo character: textures, shared animations, Idle/Walk

## 1. Why the textures didn't show up

**Cause.** Mixamo's "FBX for Unity" **embeds** its 4 textures (Diffuse, Normal, Glossiness, Specular) inside the `.fbx`. Unity reads the material from the file, but embedded textures stay hidden inside the model until you extract them. On top of that, the FBX material slot `Ch46_body` had been remapped to `M_Toon_Parent`, and the ToonLit shader had no texture input at all, only a flat Base Color.

**Fix (done).**
- **Model Inspector > Materials > Extract Textures** wrote the PNGs to `Assets/Prefabs/Character/Textures/`. Max size is 1024, which is plenty on a phone and uses 4x less memory than 2048. The normal map is imported as *Normal Map* (linear, not sRGB).
- `M_Toon_PlayerPawn` is a **Material Variant** of `M_Toon_Parent` with `_BaseMap` = Diffuse. Changing the parent's toon settings (ramp, rim) updates every character, and each variant only overrides what differs. ToonLit now multiplies `_BaseMap` with Base Color.
- **Remapped Materials:** `Ch46_body` → `M_Toon_PlayerPawn`. The FBX stays untouched, and reimporting it never loses your material.

*Interview line:* "Imported materials are read-only, so I extract the textures, own the material as a project asset, and remap it. Variants keep a single source of truth for the art style."

## 2. Sharing animations between FBX files

You **don't** need the full character every time. On Mixamo, pick the animation, then **Download > Format FBX for Unity, Skin: Without Skin**. The file is small: skeleton plus animation only. For anything the NavMeshAgent moves, tick **In Place** too.

**Why clips can be shared: Humanoid retargeting.** With **Rig > Animation Type: Humanoid**, Unity maps the bones to a standard human body (the **Avatar**). A clip is stored as "muscle" values, not bone rotations, so **any humanoid clip plays on any humanoid model**. The clips live in the **Animator Controller**, not in the model, and every character using `AC_Player` shares them.

**Automated (done): `Assets/Scripts/Editor/AnimationImportRules.cs`** is an `AssetPostprocessor`. Drop an FBX into `Assets/Animation/Player/Clips/` and it is set up automatically:
- Humanoid, **Avatar Definition: Copy From Other Avatar** → the `Player Pawn` avatar (one shared bone mapping)
- no materials, no cameras or lights
- clip renamed from `mixamo.com` to the file name (`Idle.fbx` → `Idle`), Loop Time on, rotation and Y baked
- runs only on the **first** import: once you change the clip in the Inspector, your settings win.

*Interview line:* "Import settings are rules in code, not checklists in someone's head. A folder-scoped postprocessor makes every clip consistent, and artists just drop files in."

## 3. Idle / Walk: who owns what

```
PlayerController (brain)  ──TryMoveTo──▶  CharacterPawn (body)  ──LocomotionChanged──▶  CharacterAnimator (view)  ──▶ Animator
reads taps, knows nothing                 owns the NavMeshAgent,                          only shows the state,
about animation                           decides Idle/Walk                               writes Animator parameters
```

| File | Job |
|---|---|
| `LocomotionState.cs` | `enum LocomotionState { Idle, Walk }` + `LocomotionRules.Next(...)`, a **pure function** |
| `LocomotionStateMachine.cs` | Holds the current state, checks thresholds, `Tick(speed)` returns true on a change |
| `CharacterPawn.cs` | Ticks the machine from the agent's speed, exposes `Locomotion` + `event LocomotionChanged` |
| `CharacterAnimator.cs` | Listens to the event, writes the Animator parameters |

**Practices to talk about**
- **Separation of concerns:** gameplay state (pawn) vs presentation (animator). The pawn works with no Animator at all: an AI, tests, a server.
- **Hysteresis:** start walking at ≥ 0.2 m/s, stop at ≤ 0.1 m/s. With one threshold, an agent braking near its target flickers Idle/Walk every frame.
- **Event driven vs polled:** the discrete state is pushed only when it changes (event), and continuous values (speed) are pushed every frame.
- **`Animator.StringToHash` cached in `static readonly` fields:** no string hashing per call, and a single place for the names.
- **Pure, testable logic:** the rule has no `MonoBehaviour`, `Time` or `Animator`, so it is unit tested in milliseconds (`LocomotionRulesTests`, `LocomotionStateMachineTests`).
- **Root motion off:** the NavMeshAgent owns the position, and the clip only animates limbs.
- **Foot sliding:** `WalkPlaybackSpeed` = speed ÷ clip speed (1.6 m/s), clamped 0.6 to 1.6. It is used as the Walk state's speed multiplier.
- **Fail fast:** a missing Animator logs one clear error and disables the component, instead of throwing a null reference every frame. `OnValidate` keeps Inspector values valid.
- **Subscribe in `OnEnable`, unsubscribe in `OnDisable`:** no dangling listeners.

**Animator Controller `AC_Player`**
- Parameters: `IsWalking` (bool), `Speed` (float), `WalkPlaybackSpeed` (float, default 1)
- `Idle` (default) ⇄ `Walk`: conditions `IsWalking` true/false, **Has Exit Time off** (react right away), 0.15 s fixed blend
- `Walk` plays `Walking` from `Player Pawn.fbx`, with Multiplier = `WalkPlaybackSpeed`
- `Idle`: **empty until you add the idle clip** (see below)

## What you still do
1. Download your Idle from Mixamo (**Without Skin**), name it `Idle.fbx`, and drop it into `Assets/Animation/Player/Clips/`.
2. Open `AC_Player`, select the `Idle` state, and drag the `Idle` clip (inside `Idle.fbx`) into **Motion**.
3. Optional: the agent speed is 3.5 m/s and the walk clip is 1.6 m/s, so the playback caps at 1.6x and the feet slide a little. Lower the NavMeshAgent Speed to about 2.5, or add a Run clip later with a `Speed` blend tree.
