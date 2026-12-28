# Architecture

How the parts of Lobito Dash connect. For step-by-step tasks, see the [development guide](development.md).

## Layers

| Layer | Where | Role |
| ----- | ----- | ---- |
| Foundation | `com.erccdev.foundation` package | Reusable bases: save, audio, input, tutorial, pooling, achievements, collection, notifications, loader |
| Game | `Assets/Scripts/MagicVillageDash/` | Subclasses and wires those bases; holds all game rules |
| Content | `Assets/Settings/`, `Assets/Data/`, `Assets/Prefabs/` | ScriptableObjects and prefabs that tune and feed the game |

Components depend on interfaces (`ILaneMover`, `IRunScoreSystem`, `IBiomeDirector`...). The Inspector slot is usually a
`MonoBehaviour` named `...Provider`, cast to the interface in `Awake`, often with a `FindAnyObjectByType` fallback.

## Scenes and services

`IntroScene` → `MainMenuScene` → `RunnerScene`, `DenScene` or `CollectionScene`.

`GameDataService`, `AudioManager`, the scene loader, analytics, settings and pause are prefabs placed in every scene
except `CollectionScene`. In the Editor, reach the gallery from `MainMenuScene`, or those services will be missing.
`AchievementManager` and `CollectionManager` exist in `RunnerScene` and `CollectionScene`.

Change scenes with `SceneLoader.Instance.LoadSceneAsync(name)`, which covers the change with the curtain of
`UiTheme`. The loader is Foundation's `CurtainSceneLoader`, and it ignores a request while another change is running.

## A run, from start to finish

1. `SimpleGameMenus.OnPressStart` raises `GameEvents.GameStarted`.
2. `RunController` resets the counters and starts `ChunkSpawner`. If the tutorial is pending it starts `TutorialManager`;
   otherwise it spawns the enemy and activates the player's input.
3. `PlayerController` raises `GameEvents.GameOver` when the player hits an `ObstacleHazard`. `RunFeedback` makes it felt.
4. `RunController` stops the world, and `RunScoreSystem.CommitIfBest` saves new records. `AchievementManager` evaluates
   its conditions and `Interstitial` counts the finished run.
5. `SimpleGameMenus` offers the interstitial, then opens the results. `RunResultPresenter` fills them from
   `IRunScoreSystem.Result`, with one star for each record beaten.

`PauseMenuUI` joins `IPauseService` to the pause screen. It stops the time and, on resume, puts back the `timeScale` it
found, which is 0 inside a tutorial step. Leaving a run sets it to 0 until the next scene: `SimpleGameMenus` or
`RunningTime` takes it from there.

When the player and the enemy want the same lane, `RunController` resolves it: they swap, or a defending character
repels the intruder. It announces the reaction through `ILaneClashSource.LaneClashed`: `Swapped` or `Repelled`.

## Risk acts

```
player's ILaneMover (lane change, jump) → NearMissTracker ─┐
EnemyAI (IHunterDuelSource.Juked) ─────────────────────────┼→ RiskTracker (RiskStreak) → IRunScoreSystem.AddBonus
EnemyController (OnCrashed) ───────────────────────────────┘                           → IRiskSource.Acted → RiskPopupUI
```

`RiskTracker` works only between `GameStarted` and `GameOver`, tutorial included. The rules are plain classes, tested without
a scene. Listen to `IRiskSource` to reward the acts in another way.

- **Close call:** when the player leaves a lane or jumps, a SphereCast like the Hunter's finds the hazard ahead. If the
  impact was `closeCallWindow` seconds away or less, it pays once the whole hazard is behind the player.
- **Juke:** checked 0.1 s after a chase move of the Hunter, never after a hazard dodge. A lane changes when the character
  arrives, so a player who is still sliding away does not count yet.
- While the wolf is shielded by the Howl there are no close calls, not even for a hazard escaped just before it. Jukes and
  crashes still pay points.
- **Feedback:** `RiskPopupUI` shows the text and pops the label with `MMF_RiskPunch`, an additive `MMF_Scale`. `RiskPunch`
  gives its strength from the streak. Feel takes the scale of each play as the original, so the popup stops the player and
  restores the label's own scale before a new punch, on hide and on disable.

## Howl

```
IRiskSource.Acted → HowlController (HowlMeter: Charging → Howling → Grace) → IHowlState
                      ├→ IGameSpeedController.Multiplier
                      └→ PlayerController, CoinMagnet, EnemyAI, RiskTracker, HowlFeedback, HowlBarUI
```

`HowlMeter` is the rule, a plain class. `HowlController` runs it between `GameStarted` and `GameOver`, and every number is in
its `settings`. The rest only read `IHowlState`: `IsHowling` for the power, `IsShielded` for the power and the grace.

- **Obstacles:** a shielded player shrugs off the hit (`ShrugsOff`) and reports it (`IHowlState.Smashed`). `ObstacleHazard`
  still raises `Hit`. `ChunkRoot` turns its own hazards back on when the chunk returns to its pool.
- **Hunter:** a shielded player counts as defending, so a lane clash repels the Hunter. While the wolf howls, the Hunter moves
  away from its lane without an arrow, and a chase already announced is called off. Those moves are never jukes.
- **Coins:** `CoinMagnet` moves the coins in range without changing their parent, so a recycled chunk still returns them.
- **Speed:** `CurrentSpeed` includes the multiplier, and `ResetSpeed` clears it.
- **Feedback:** `HowlFeedback` starts the Howl with an `IFovKick`, a `CharacterSquash` and `MMF_HowlStart` (chromatic
  aberration, kept low because the HUD gets it too). Each `Smashed` vibrates and kicks a little, in the grace too, but close
  ones count as one, and the small kick waits for the big one to end.

## Missions

```
IRiskSource, IHowlState, ICoinCounter, IDistanceTracker → MissionTracker (MissionBoard) → IMissionService
                                                                                           ├→ MissionListUI, MissionToast
                                                                                           └→ AchievementManager
```

`MissionBoard` is the rule, a plain class over `MissionProgressData`. It keeps nothing of its own, because loading the save
overwrites that data. For the same reason `MissionTracker` builds it from `Start` on, not in `Awake`.

- **Replacing:** a completed mission stays ticked until the next run starts. Then its slot takes the next one of
  `MissionCatalog` that is not active, and the list starts over at the end.
- **Counting:** only between `GameStarted` and `GameOver`, tutorial included. A mission with `total` keeps its count between
  runs, the others start over.
- **Coins:** `ICoinCounter.Touched` tells the coins the player touches, the magnet's included. Only those restart the meters
  without coins, while a combo payout or a Hunter's coins still count for "Collect 100 coins".
- **Saving:** on each completion, at the game over and when a run is left. `Completed` is raised after the save, so
  `AchievementManager` unlocks the structure without waiting for the game over.

## World streaming

- `GameSpeedController` owns the speed, and the rest of the world reads it from there.
- `ChunkSpawner` keeps a number of chunks ahead of the player (`ChunkSpawnConfig`) and recycles the ones behind.
- `BiomeDirector` picks the next chunk: connectors first, then one start chunk, then a block of loop chunks, then a
  weighted transition to another biome.
- `ChunkFactoryInstaller` creates one pooled factory per prefab, only for the biomes in its list.
- `BiomeTracker` (`ICurrentBiome`) announces the biome the player enters, sampled 30 units ahead. It is not the one being
  spawned, which is `IBiomeDirector.CurrentBiome`. `BiomeAmbienceController` plays its particles and
  `BiomeAtmosphereController` blends sky, fog, light and mountains to its `BiomeAtmosphere` in 3 seconds of game time.
- The atmosphere is written to `RenderSettings`, the sun, and copies of the skybox and of the material of the mountains, so
  no asset changes. The mountains take no fog, which is why they have their own color. Loading the scene again brings back
  the forest, whose atmosphere is the one saved in the scene.
- Each chunk is filled in order: obstacles, coins, relics. Coins need the safe lanes that obstacles leave.

## Camera

```
CameraShaker (ICameraShaker) → Cinemachine noise ─┐
SpeedCameraFov (IFovKick) ───→ Cinemachine lens ──┴→ CinemachineBrain → Main Camera
```

- **Feel feedbacks:** in `RunnerScene` the Brain writes the pose and the lens last, so a Feel feedback that moves the camera
  or its FOV is never seen. The Hunter's `MMF_Start` and `MMF_End` call both components with an `MMF_Events` instead. The den
  has no Cinemachine, and Feel's shake works there.
- **FOV:** `SpeedCameraFov` is its only writer: the smoothed speed ramp plus the kick. A kick eases back to 0, a new one
  replaces the last, and nothing happens with `UiMotionSettings.Reduced`.
- **Shake:** `CameraShaker` keeps only the last shake, so a weak one cuts a strong one short.

## Run feedback

```
GameEvents.GameOver → RunFeedback ─→ ICameraShaker, HapticsService
                                  ├→ IHitStop (slow motion)
                                  └→ MMF_PlayerCrash → CrashFlash, chromatic aberration
ILaneClashSource ───→ RunFeedback ─→ CharacterSquash (wolf), EnemyController.SquashFromClash, HapticsService
```

- `RunFeedback` takes the moments of a run that no other object owns. It only listens, and plays the crash once per run. It
  repeats the shake of the crash in each frame until it ends, so a Hunter that arrives meanwhile does not cut it.
- **Slow motion:** `HitStop` is its only owner. It starts only at full speed, counts real seconds, and stops writing as soon
  as someone else changes `timeScale`. While the time is stopped it waits, because the pause gives back the slow value.
- `MMF_PlayerCrash` runs in real time. The flash is an overlay canvas under the toasts and the pause, and the aberration uses
  `MMChromaticAberrationShaker_URP` on `MMDefaultURPVolume(Clone)`.
- With `UiMotionSettings.Reduced` only the shake and the vibration play.
- **Squash:** `CharacterSquash` is the only owner of the scale of the visual child of the wolf and of the Hunter. A new
  squash gives the original scale back before it starts, and so do the end of the run and disabling it.
- **Lane clash:** nothing is felt after the crash. The Hunter refuses the squash of a clash while it pops on arrival and
  once it has crashed (`EnemyController.SquashFromClash`).
- **HUD:** `HudPulse` plays one additive `MMF_Scale` on a HUD element. `CoinHUDText` pulses its chip on
  `ICoinCounter.Touched`, so combos and resets stay still, and `HowlBarUI` pulses the bar on `PhaseChanged(Howling)`. It
  restores the element's own scale before each pulse and on disable, ignores calls closer than 0.08 s, and does nothing
  with `UiMotionSettings.Reduced`.

## Input

```
SwipeInputSystem (Foundation) → RunnerSwipeController → IMovementController (player)
                              → SwipeCondition (while a tutorial step is active)
SteeringTouchInputSystem + PinchInputSystem → DenCameraController
```

The configs in `Assets/Settings/InputSystem/` use `ignorePressOverUI`: a touch that starts on UI is ignored until it is
released. See [UI and touches](development.md#ui-and-touches) before adding UI to the runner or the den.

## Rewards and the den

```
Achievement unlocked ─┐
                      ├→ CollectionProgressData (owned) ─┐
Relic picked up ──────┘                                  ├→ den tray = owned − placed
                         DenPlacementData (placed) ──────┘
                                     └→ DenPerks (with each entry's perk) → HowlController, RiskTracker
```

Discovering a `ModelCollectionEntry` makes it owned. `DenPlacementData` only records which entry is in which slot.
`CollectionCatalog` and `AchievementCatalog` list everything that exists, so the gallery can show locked items too.

**Perks.** Each entry says what it gives the run (`perk`, `perkAmount`), and only the built ones count. `DenPerks` adds up
those of a kind. On `GameStarted`, `HowlController` makes the run's `HowlSettings` and `RiskTracker` its window and streak
time, always from their serialized values, so nothing piles up between runs. `IHowlState.Settings` is the run's copy.
There is no start charge in the tutorial. `DenPerkText` writes a perk for the den tray and the gallery.

## Ads and consent

`Interstitial` asks `IAdConsent` (Google UMP) first, and only starts the ads SDK and requests ads if consent allows it.
`PrivacyOptionsButton` in the main menu settings reopens the form, and is hidden where it is not required.

## Saving

`GameDataService` writes seven ScriptableObjects to one file, `playerdata.json`, in `Application.persistentDataPath`.
Achievements, the collection, the den and the missions all save through it. The rules to keep player data safe are in
[Saved data](development.md#saved-data).
