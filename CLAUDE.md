# Lobito Dash (MagicVillageDash)

> **Lobito Dash** is the product/store name; `MagicVillageDash` is the original project name and still the
> local folder, namespace, asmdef and editor-menu name. Don't rename those to match.

## Purpose
A stylized **three-lane endless runner** for mobile, built in Unity 6. The player guides a character
(currently a **wolf**) through a procedurally streamed village, dodging hazards, collecting coins,
fighting/avoiding enemies, and chasing best runs. This is also the real-world **consumer/testbed** for
the `com.erccdev.foundation` package — game systems are built on top of that shared library.

- Repo: `https://github.com/ercc98/LobitoDash` (public, MIT licensed; renamed from `MagicVillageDash`)
- Company / Product: **ErccDev / Lobito Dash** · Android id `com.erccdev.lobitodash` · `bundleVersion 0.1.2`
  (pre-release, `AndroidBundleVersionCode 3`)
- Unity Editor: **6000.3.28f1** (Unity 6.3) · URP 17.3 rendering
- Sole author: Ernesto Refugio Cabrera Cerón

## Relationship to ErccDev Foundation
Game code depends on the Foundation package via UPM git URL:
```
"com.erccdev.foundation": "https://github.com/ercc98/Foundation.git"
```
Foundation provides the reusable base (EventBus, SaveService, audio toolkit, swipe/touch input, scene
loader, camera shaker, pause, tutorial, pooling/factories). Game scripts subclass/wire those bases.
Currently on **Foundation 2.9.0**: modules are split into asmdefs and `MagicVillageDash.asmdef` references the thirteen it uses
(`ErccDev.Foundation`, `.Shared` (EventBus, `GameContext`), `.Audio`, `.Save`, `.Input`, `.Tutorial`, `.Cameras`, `.Loader`,
`.Loader.UGUI`, `.UI.UGUI`, `.UI.Screens`, `.Haptics`, `.Bootstrap`); `.UI` exists but is not referenced. Types Foundation 2.0 dropped now live in the game,
**keeping their old script GUIDs** so assets/scenes stay linked: `Data/SettingsData` and `Data/PlayerProfileData`
(GUIDs `24a43b12…` / `053226bf…`), `Collectibles/ICollectible`, `Gameplay/GameEvents` (static `GameStarted`/`GameOver`).
Achievement/tutorial contexts use Foundation's `GameContext`. `TutorialManager` is a `TutorialRunnerBase` in
trigger-gated mode (pauses `timeScale` only while a step is active) with `cloneConditions` on: the running condition is
`CurrentCondition`, not the asset. The touch configs in `Assets/Settings/InputSystem/` use `ignorePressOverUI`, so any
raycast-target graphic blocks gameplay touches that start on it: keep `raycastTarget` off on decorative HUD art.
When a game feature needs a generic capability, prefer adding it to Foundation and consuming it here.
There is **no** `Assets/Scripts/ErccDev/` folder anymore — that tooling now comes from the package.

## Key dependencies
- `com.unity.addressables` 2.10.3
- `com.unity.cinemachine` 3.1.6 (3.1.5 silently drops Foundation's Cameras module)
- `com.unity.inputsystem` 1.20.1 (new Input System; `ISwipeInput` abstraction from Foundation)
- `com.unity.localization` 1.5.9 — locales: en, es, pt, fr, de
- `com.unity.pipeline` 1.1.0 (drives a running Editor from the command line) · `com.unity.test-framework` 1.6.0
- **Firebase** Analytics 13.6.0 and **Google AdMob** (interstitial ads)
- `MagicVillageDash.asmdef` also references **Feel** (`MoreMountains.Tools`, in `Assets/Feel/`). It and
  `Assets/GoogleMobileAds/` are gitignored: without them a fresh clone does **not compile**.

## Layout
- `Assets/Scripts/MagicVillageDash/` — all game-specific code, organized by module:
  - `Runner/` — `LaneRunner` + `ILaneMover` (CharacterController movement, lane snapping, jump/slide).
  - `Character/` — `CharacterControllerBase`, `IMovementController`, `ShadowMover`, and
    `CharacterAnimator/` (`CharacterAnimatorController` with `IMovement/IDeath/IExpression/IStunned` animator
    interfaces, `CharacterSoundEventController` for animation-event sounds). `IDefender` = holding the touch for
    `defendChargeTime` braces the character; `RunController` then repels a lane intruder instead of swapping lanes.
    `Interaction/WolfTapReaction` plays tap reactions and idle expressions in menus and the den
    (in `RunnerScene`, only on the start screen).
  - `Player/` — `PlayerController`.
  - `World/` — procedural streaming: `ChunkSpawner`, `ChunkFactory`, `ChunkRoot`, `WorldMover`,
    shared `GameSpeedController` (`Multiplier` scales the speed for a while), plus `Biomes/` (`BiomeDirector`, `BiomeDefinition`,
    `BiomeTransitionOption`, `ChunkFactoryInstaller`, `BiomeTracker` (+`ICurrentBiome`), which announces the biome the player is in,
    and its two listeners: `BiomeAmbienceController` + `BiomeAmbience` for the particles, and `BiomeAtmosphereController`, which blends
    sky, fog, light and the color of the mountains to `BiomeDefinition.atmosphere` with `AtmosphereBlend`) and `WorldReward3D`. `ChunkSpawnConfig` SOs switch between the
    normal and tutorial setups; `DeathDrift` lets a dead object coast away with the world.
  - `Enemy/` — `EnemyAI` (the "Hunter": chases the player's lane with telegraphed moves; one forward
    SphereCast handles all hazard look-ahead → jump/dodge/eat; it raises `IHunterDuelSource.Juked`, and flees while the
    player howls), `EnemyController` (+`IEnemyCrashSource`),
    `EnemySpawnManager`, `EnemyFactory`, `EnemyDeathReward`, spawn-permission gating (`IEnemySpawnPermission`).
    `EnemyController` pops its `CharacterSquash` on arrival and crash, and both win over a lane clash (`SquashFromClash`).
  - `Collectibles/` — `CoinFactory`, `CoinRailGenerator/Filler`, `CoinCollectible`, collected-coin variants.
    `CoinSegment` marks predefined coin lines on a chunk; chunks without one get the automatic full-length rail.
  - `Obstacles/` — `ObstacleHazard`, `ObstacleFactory`, rail generators, `IHazardReceiver`.
  - `Risk/` — `RiskTracker` (+`IRiskSource`): announces and scores close calls, Hunter jukes and crashes. The rules are plain
    classes, `NearMissTracker` and `RiskStreak`.
  - `Howl/` — `HowlController` (+`IHowlState`, rule in `HowlMeter`, numbers in `HowlSettings`): risk acts fill a bar, and a full bar
    howls, with a short grace after it. `CoinMagnet` and `HowlFeedback` sit on the player. React to `IHowlState`, don't time the
    Howl elsewhere. `HowlFeedback` starts the Howl with an FOV kick, a `CharacterSquash` and `MMF_HowlStart` (chromatic
    aberration, low because the HUD gets it too), and makes each smash felt.
  - `Missions/` — `MissionTracker` (+`IMissionService`, rule in `MissionBoard`): three active goals from `MissionCatalog`, saved in
    `MissionProgressData`. Loading the save overwrites that data, so the board keeps nothing of its own and is built from `Start` on.
  - `Score/` — `CoinCounter` (`Collect` = the player touched a coin, `Add` = any other coins), `DistanceTracker`, `RunScoreSystem` (persists high score/distance/coins
    via `GameDataService`; `Result` is the finished run and the records it beat). `BestRecordCelebrator` reacts to its new-best events (VFX, sound, optional toasts).
  - `Gameplay/` — `RunController` (run flow + player/enemy lane-clash reactions), `IHazardReceiver`, `GameEvents`.
    `RunController` announces each lane clash through `ILaneClashSource` (`Swapped`, `Repelled`).
  - `Input/` — `RunnerSwipeController` + `IRunnerInputController` (glue to Foundation swipe input).
  - `Audio/` — `AudioManager` + `IAudioManager`, `SoundIds`, `SceneAudioStarter` (music/ambience for scenes with no run).
  - `Camera/` — `CameraShaker`, `SpeedCameraFov` (FOV widens with run speed; the only writer of the FOV, and `IFovKick` for short
    pushes). Cinemachine writes the runner's camera last: never move it with Feel's camera shake or zoom.
  - `Feedback/` — `RunFeedback` makes the player's crash (once per run) and the lane clash felt; it only listens. `HitStop`
    (+`IHitStop`) is the only owner of slow motion: never write a slow `timeScale` elsewhere. `CharacterSquash` is the only owner
    of the scale of the visual child of the wolf and of the Hunter.
  - `VFX/` — `SpeedEmissionBySpeed` (particle emission ramps with run speed).
  - Scene changes: `Assets/Prefabs/SceneLoader.prefab` holds Foundation's `CurtainSceneLoader`, which ignores a request while
    another change is running. Always navigate through `SceneLoader.Instance.LoadSceneAsync`.
  - `UI/` — HUD texts (`Coin/Distance/Score`), `SimpleGameMenus` (start and results), `RunResultPresenter` (one star for
    each record beaten), `PauseMenuUI` (joins `IPauseService` to Foundation's `PauseScreen`), `PauseStats`, `RunQuestion` (asks before a
    run is lost), `RunningTime` (sets `timeScale` to 1 in scenes reached from a stopped run), `SettingsMenuUI`, `CoinComboUI`,
    `RiskPopupUI`, `HowlBarUI` (`Assets/UI/Prefabs/HowlBar.prefab`), `MissionListUI` (start and results), `MissionToast`,
    `HomeScreen` (the records on the main menu), the HUD counters (`Assets/UI/Prefabs/HudChip.prefab`), `BackButton` (On Click cannot call `ScreenNavigator.Back`), `DenEntryButton` (results and pause → den, badged when structures are unplaced), `DenSceneNav`.
    `RiskPopupUI` pops its text with `MMF_RiskPunch`, harder with the streak (`RiskPunch`), and owns the label's scale. `HudPulse`
    pulses the coin chip on `ICoinCounter.Touched` and the Howl bar when the Howl starts, and owns their scale.
    In `RunnerScene` one `ScreenNavigator` (`MenusCanvas`) drives `MenusCanvas`, `PauseCanvas` and `SettingsCanvas`. Keep the pause on
    an overlay canvas: camera effects freeze with the time and bend camera canvases.
    `UI/Gallery/` — the rewards/achievements gallery (shipped as `CollectionScene`): `RewardsGalleryController`
    fills a scrollable `UiColumnGrid` (up to three columns) from `AchievementCatalog` + `CollectionCatalog`, asking the live
    `IAchievementService`/`ICollectionService` for owned-vs-locked state (achievements also show 0..1
    progress); `GalleryItemView` is the reused card; `GallerySceneNav` routes in/out. Read-only.
    **MagicVillageDash ▸ Build Rewards Gallery Scene** (`Editor/RewardsGallerySceneBuilder`) generates a separate
    `RewardsGalleryScene.unity`, which is not in the build — it does not update `CollectionScene`; its screen keeps the old Wolfland
    style and uses the game's `GalleryItemCard` as it is. **MagicVillageDash ▸ Create Sample Rewards &
    Achievements** (`Editor/SampleRewardsBuilder`) authors new achievement→reward pairs whose 3D payoff
    is an IgnoreFolder prop, wiring them into both catalogs and the RunnerScene `AchievementManager`.
    **MagicVillageDash ▸ Generate Reward Icons** (`Editor/RewardIconGenerator`) bakes a transparent
    `<Prefab>_Icon.png` thumbnail for any prefab in `Prefabs/Rewards` missing one and assigns it to the
    matching collection entry (by shared name tokens) when that entry still uses the paw placeholder.
    **MagicVillageDash ▸ Test ▸ Reset Save Data** (`Editor/TestDataResetter`) wipes persistent test
    state — clears the `AchievementData`/`CollectionProgressData`/`DenPlacementData`/`MissionProgressData`/`RunStatsData`
    SO assets *and* deletes the shared `playerdata.json` in `persistentDataPath` (both are needed, else the
    next load re-hydrates the assets). Sub-items reset just the SOs or just the JSON. Run with Play mode
    stopped, or `GameDataService`'s save-on-quit re-writes the file.
  - `Tutorial/` — swipe-driven `TutorialManager`, `TutorialOverlayUI`, `TutorialTriggerStep`, context builders.
  - `Pause/` — `PauseApplier`, `PauseServiceBehaviour`.
  - `Settings/` — `GraphicsQualityManager`, `SettingsApplier` + `ISettingsApplier`: applies `SettingsData` at boot and after each
    change, and mirrors the vibration switch into `HapticsService.Enabled`. The screen is `Assets/UI/Prefabs/SettingsScreen.prefab`,
    shared by the menu and the run. `SettingsData` is the only store: never use the kit's `AudioSettingRow` or `DeviceSettingRow`.
  - `Data/` — `GameDataService`, `PlayerProfileData`, `SettingsData`, `RunStatsData`, `AchievementData`, `DenPlacementData` (slot↔entry
    placements for the den; ownership lives in the collection, this only records *where* each owned
    structure is built so the den rebuilds identically next session), `MissionProgressData`.
  - `Achievements/` — `AchievementManager` (on Foundation's `AchievementManagerBase`), `AchievementContextBuilder`,
    `Conditions/` (coins/distance/score reached, missions completed), `Rewards/` (`CoinReward`, `EventBusReward`); persisted via `GameDataService`.
    `AchievementCatalog` (SO mirroring `CollectionCatalog`) lists every achievement so read-only UI (the gallery) can enumerate locked+unlocked.
  - `Collections/` — `CollectionManager` (on Foundation's `CollectionManagerBase`, lives as a prefab —
    `Assets/Prefabs/CollectionManager.prefab`), `CollectionShowcase`, `ModelCollectionEntry`,
    `CollectionCatalog` (shared list of every entry); relics (`Collectibles/RelicCollectible`,
    `RelicFactory`, `RelicRailFiller`) and achievements feed discoveries. Discovering an entry makes it
    *owned* (recorded in `CollectionProgressData`); the den reads ownership from here.
  - `Den/Camera/` — `DenCameraController` (drag to pan, pinch to zoom).
  - `Den/Placement/` — the den's "earn it → place it" loop: `DenPlacementController` (builds the tray as
    owned − placed, runs the tap-item → tap-slot place flow, rebuilds saved placements on load), `DenSlot`
    (a buildable spot tagged `DenSlot`, with a tappable arrow indicator and stable `SlotId`),
    `DenTrayCarouselUI` + `DenTrayItemView` (swipeable bottom tray of unplaced structures), `DenTrayEmptyHint` (says when it is empty),
    `DenInventory` (the single "tray = owned − placed" query, shared with `DenEntryButton`). Reward-agnostic
    and read-only against the collection; placement persists via `DenPlacementData`.
  - `Den/Perks/` — `DenPerks` adds up the perks of the built structures (`perk`/`perkAmount` on each `ModelCollectionEntry`)
    and `DenPerkText` writes them for the tray and the gallery. `HowlController` and `RiskTracker` read them on `GameStarted`,
    from their serialized values. `DenPerkKind` is saved as a number in the entry assets: append only.
  - `Notifications/` — `NotificationManager` + `NotificationToastView` (game toasts on Foundation's
    `NotificationManagerBase`/`NotificationViewBase`; toasts never block raycasts), `NotificationTester` (dev-only harness). Achievement/Collection
    toasts come via Foundation's source bridges. Tintable toast art lives in `Assets/Images/Notifications/`.
  - `AdMobScripts/` — `IAdConsent`/`AdConsent` (UMP consent, gathered before any ad request) and `Interstitial` (one ad every `gamesPerAd` finished runs; the script's default unit id is
    Google's test id, the production id is a scene override). `FirebaseScripts/` — `FirebaseAnalyticsService`. `Boostrap/` — `LogoSceneController`.
- `Assets/Tests/EditMode/` — `ContentValidationTests` (achievement/collection/lane/biome wiring), `RunnerLogicTests`,
  `RiskRulesTests`, `RiskPunchTests`, `HowlMeterTests`, `MissionBoardTests`, `ObstacleSafeLaneTests`, `InterstitialConsentTests`, `SaveOrderTests`, `DenInventoryTests`, `DenPerksTests`, `BiomeDirectorTests`, `BiomeAtmosphereTests`, `BiomeChunkTests`,
  `LocalizationTests`, `FoundationMigrationTests` (legacy save loading, save reset, data assets keep their types,
  tutorial pausing), `RunnerHudTests` (only interactive HUD graphics catch touches), `UiThemeTests` (Toy theme, fonts cover every
  language), `MainMenuTests`, `RunResultTests`, `SettingsTests`, `ThemedScenesTests` (every built scene) and `DenTrayEmptyHintTests`. `Assets/Tests/PlayMode/` — `HitStopTests` loads no scene; `RunnerSceneTests`,
  `HudPulseTests`, `MainMenuSceneTests`, `GallerySceneTests` and `SceneCurtainTests` play
  the real scenes on `GameSceneFixture` (temp save folder, data assets restored, no ads). Run both from the Test Runner.
- `Assets/UI/` — the Toy look on Foundation's UI kit: `Resources/UiTheme` (with `UiPalette`, `UiStyle`, `UiArt`) and `Prefabs/`
  (variants of kit prefabs). Change colors, fonts and icons in the theme, not on each object. Fonts: Lilita One and Nunito Bold.
  Text over the world uses the `LilitaOne-Regular SDF Outline` material.
- `Assets/Scenes/` — enabled in the build: `IntroScene` (splash) → `MainMenuScene` (hub) → `RunnerScene` (gameplay),
  `DenScene` (meta-progression den, see below) and `CollectionScene` (gallery). `SampleScene` is listed but disabled;
  `DenScene_backup` is not in the build.
- `Assets/Settings/` — tuning SOs (`Biome/`, `Achievements/`, `Collection/`, `Rewards/`, `Tutorial/`, `InputSystem/`, `Feel/` for the camera shakes).
  `Assets/Data/` — the saved SOs and chunk spawn configs.
- `docs/privacy.html` — the store privacy policy, served by GitHub Pages from **`main:/docs`**: edits only go live
  with a release. Keep it in step with the SDKs in use.
- `docs/architecture.md` (how the parts connect), `docs/development.md` (save rules, UI and touches, adding content,
  updating Foundation, releasing) and `CHANGELOG.md`. Update them in the same PR as the change they describe.
- `Assets/IgnoreFolder/` — gitignored; holds **licensed third-party asset packs** not in the repo
  (wolf pack, low-poly environment, ambient effects, UI sound packs). The project won't fully open
  without these placed manually (see commit `a35daf4`). `Assets/Feel/`, `Assets/GoogleMobileAds/` and the
  `google-services` files are gitignored too.

## Conventions (match these when adding code)
- **Interface-driven, SOLID with personality** — mirror the Foundation style: `IThing` interface +
  concrete/base behaviour, factories for spawnable objects (`ChunkFactory`, `CoinFactory`,
  `EnemyFactory`, `ObstacleFactory`), terse helpers, null-guard early returns, concise XML summaries.
  Don't rewrite working code into generic textbook style — preserve the author's voice.
- **Build on Foundation, don't reinvent** — use `SaveService`, EventBus, the audio toolkit, swipe input,
  pause and tutorial bases from the package rather than duplicating them here.
- **Factory + rail/generator pattern** for streamed content (coins, obstacles, chunks, enemies).
- Namespaces follow the folder path under `MagicVillageDash`.

## Save rules
`GameDataService` persists a list of ScriptableObjects (`BuildObjects()`) in `playerdata.json`, matched **by key** (asset
name + full type name). Files from before Foundation 1.5 have no keys and load by index, so never reorder that list
(append only). Foundation keeps the previous good file as `.bak` and restores it when the main one
is missing, so delete saves with `SaveService.Delete`, never `File.Delete`. Renaming a saved SO, its class or its namespace changes its save key
in Foundation 2.x, so a rename needs a conversion step or the player's data is silently lost.

## Gameplay loop
1. Player spawns centered on the lane grid (`IntroScene` → `MainMenuScene` → `RunnerScene`).
2. `WorldMover`/`GameSpeedController` advance chunks toward the camera; `ChunkSpawner` recycles new
   chunks ahead, `BiomeDirector` controls biome (e.g. forest/town) transitions.
3. Coins and enemy/world rewards update the HUD and feed `RunScoreSystem`; distance adds points over time.
4. Hitting an `ObstacleHazard` ends the run; `RunScoreSystem` commits new records via `GameDataService`.
   Lane clashes with the enemy swap/repel lanes rather than ending it.
5. `SimpleGameMenus` / `PauseMenuUI` drive start ↔ gameplay ↔ results ↔ pause states.

## Working in this repo
- ⚠️ The `unity-mcp` MCP server no longer works — do not rely on it for driving the Unity editor.
- **Branches:** `develop` is the default and integration branch. Branch features from `develop` and open the PR
  against `develop`. `main` is for releases only: it receives a PR from `develop` when a version ships. A GitHub
  ruleset (`Protect main`) requires a PR and blocks force pushes and deletion.
- ⚠️ **Security:** history contains a branch named `GoogleAPIKeyLeaked` — a Google API key was likely
  committed at some point. If still live, rotate/revoke it and scrub it from history; never commit keys.
- When adding gameplay tuning knobs, expose them on the relevant controller (`GameSpeedController`,
  `RunScoreSystem`) rather than hardcoding.

## Den System (Built)
A cozy meta-progression layer on top of the runner loop. The MVP loop (earn → place) is functional;
remaining work is content (more structures/slots) and the post-MVP ideas below.

### Core Concept
Fixed view of a forest clearing ("Wolfland") that grows as the player earns rewards from races.
Race → earn a structure drop → place it in the den. No shop or currency conversion — the reward IS
the structure.

### How it's wired
The MVP plan's separate "DenResourceData inventory" was folded into the **collection** instead — there's
one source of ownership, not two:
- **Ownership = discovery.** Picking up a relic or unlocking an achievement discovers a `ModelCollectionEntry`
  (`CollectionProgressData.discoveredIds`). The entry carries the tray `icon` and the built `modelPrefab`.
  Every entry is listed in `CollectionCatalog`.
- **`DenPlacementData`** records only slot↔entry placements (`{slotId, entryId}`), so the den rebuilds
  identically each session. **Tray = owned − placed.**
- **`DenPlacementController`** (in `DenScene`) builds the tray from the catalog/collection, runs the place
  flow (tap a tray item → free `DenSlot` arrows light up → tap one → structure spawns from `modelPrefab`
  and saves), and rebuilds saved placements on load. `DenTrayCarouselUI`/`DenTrayItemView` are the tray;
  `DenSlot` (tag `DenSlot`) marks each buildable spot.
- Tapping a built structure with nothing armed tears it down and returns it to the tray (the placement is
  cleared and re-saved) — `DenPlacementController.TryPickUpAtPointer`.
- Persistence rides `GameDataService`'s SO save list (`collectionProgress` + `denPlacement` wired on the
  `GameDataService` prefab). `CollectionCatalog` is the source of truth for the structures that exist so far.
- **Perks.** A structure helps the run only while it is built. Its kind and amount are on its `ModelCollectionEntry`.

### Post-MVP Ideas
- Visiting wolves that react to built structures and leave rewards
- 4 territory growth stages (Wild Clearing → Settled Den → Pack Territory → Ancient Ground)
- Day/night cycle and weather events
- Cinematic cut of wolf returning to den after race
- Rival dens — challenge other players from the den screen
- Seasonal events (winter snow, holiday structures)
- Den biome skins (Dark Forest, Sunny Meadow, Misty Mountains)

### Placeable Structures
Built, with their perks: Campfire (+25 Howl at the start), Well (+1 s Howl), Tent (+0.5 s grace), Outlook Post (+0.05 s close
call window), Barrel (+2 magnet radius), Trailside Bench (+1 s streak time), Hay Seat (+20 % charge from the Hunter acts), Swing
(+20 % charge from close calls), Wooden Chair (+10 Howl at the start), Wooden Table (+1 s Howl).

Not made yet: Cave, Ancient Tree, Meat Rack, Herb Garden, Log Bridge, Lookout Rock, Creek
