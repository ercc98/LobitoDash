# Development guide

Rules and steps for changing Lobito Dash. Setup is in the [README](../README.md), and
[architecture.md](architecture.md) explains how the parts connect.

## Saved data

`GameDataService.BuildObjects()` returns the ScriptableObjects stored in `playerdata.json`.

- **Entries are matched by key**: asset name plus full type name. Renaming the asset, its class or its namespace changes
  the key, and that data is lost unless you convert the key before loading.
- **Keep the list order and only append.** Files written before Foundation 1.5 have no keys and load by position.
- **Delete saves with `SaveService.Delete`**, never `File.Delete`. Foundation restores a missing file from its `.bak`.
- A file that cannot be read is copied to `playerdata.json.corrupt`.

To start from zero in the Editor, stop Play Mode and use **MagicVillageDash → Test → Reset Save Data**. It clears the
assets and the file. Both are needed, because the game saves the values in the assets.

## UI and touches

Swipes, den panning and pinches ignore any touch that starts on a graphic with **Raycast Target** on.

- In the HUD, leave Raycast Target on only for interactive controls. `RunnerHudTests` checks this in `RunnerScene`.
- For an overlay that only shows information, turn off `blocksRaycasts` on its `CanvasGroup`, as `NotificationToastView`
  does.
- A `PhysicsRaycaster` in the scene would make its colliders count as UI.
- The den's tray panel catches touches on purpose, so a drag that starts on it does not pan the camera.

## Theme and screens

The look lives in `Assets/UI/Resources/UiTheme.asset`, which points to `UiPalette`, `UiStyle` and `UiArt`. Change a color, a
font or an icon there, not on each object.

- Use Foundation's kit prefabs as instances, or as variants in `Assets/UI/Prefabs`. Never unpack them.
- A screen has a `UiScreen` and a `CanvasGroup`, and a `ScreenNavigator` opens it. A button that goes back needs
  `BackButton`, because `ScreenNavigator.Back` returns a value and On Click cannot call it.
- In `RunnerScene` one `ScreenNavigator`, on `MenusCanvas`, drives the screens of three canvases. The start and the results are
  on `MenusCanvas`, a camera canvas, so the record particles show over them. The pause, its questions and the settings are on
  overlay canvases: camera effects such as the enemy's lens distortion freeze with the time and would bend them.
- Every screen over the HUD needs a full-size graphic that catches touches, or the pause button works under it.
- `RunQuestion` asks before a run is lost. `RunningTime` starts the time again in a scene that a stopped run can lead to.
- The settings are `Assets/UI/Prefabs/SettingsScreen.prefab`, used by the menu and the run. `SettingsData` is the only
  store: do not use the kit's `AudioSettingRow` or `DeviceSettingRow`, which save to `PlayerPrefs`. `SettingsApplier`
  applies it at boot and after each change, and mirrors the vibration switch into `HapticsService.Enabled`.
- `UiPoseLayout` moves and re-activates what it lists. A piece that code hides must not be in its list.
- `Assets/UI/Prefabs/HudChip.prefab` is the chip for a number with an icon, and `HowlBar.prefab` the bar of the Howl. Its paw
  is the theme's `paw` art.
- Text drawn over the world uses the `LilitaOne-Regular SDF Outline` material. Assign it after `ThemedText`, which resets
  the material when it changes the font.
- The fonts are static atlases. After adding a language or a new letter, run `UiThemeTests`. Lilita One has no capital ẞ.
- Art that comes from `UiArt` as a prefab only shows in Play Mode.
- The title and the app icons are the `lobito_*` files in `Assets/Images/Logos/`. The title is the `logo` art of `UiArt`,
  and the icons are set in the Player settings. The 512 px icon and the feature graphic are for the store listing.

## Adding content

**Obstacle.** Add a trigger collider and `ObstacleHazard` to a prefab, and spawn it through an `ObstacleFactory`.

**Biome**
1. Create a **MagicVillageDash → Biomes → Biome Definition** with its own `biomeId`, and assign its start and loop chunk
   factories.
2. Set its atmosphere: fog, ambient light, sun, the tint and exposure of the sky, and the color of the mountains. A new biome
   has the forest's. Fog must not hide an obstacle the player can still dodge, and its mode stays Exponential Squared so that
   builds keep the shader. The mountain color multiplies a teal picture: red above 1 makes it sandy, all above 1 pale.
3. Add a transition to it from an existing biome. The snow and the desert are never neighbors, and the
   swamp connects only with the forest and the river.
4. Add it to the `ChunkFactoryInstaller` list in `RunnerScene`. Without this its chunks cannot spawn.
5. Give it particles: a system under `BiomeParticleSystem` with `BiomeAmbience` and **Play On Awake** off, listed in
   `BiomeAmbienceController`. They must not hide the obstacles.

For its chunks, copy the snow ones: 40 units long, with nothing on the sides reaching the lanes. The terrain tiles paint the
path and its edge through the UVs, so a new ground is a small palette texture and not a flat color. `DesertPalette` is the
example: `DesertPath` and `DesertSand` share it with another offset. New materials go in `Assets/Images/Path`, never in the
licensed packs. A puddle of the swamp is a flat disc with `SwampWater`, beyond |x| = 6 and without collider.

**Den structure**
1. Create a **MagicVillageDash → Collection → Model Entry** with a unique `entryId`, an icon and the model prefab.
2. Add it to `CollectionCatalog`.
3. Make it obtainable, through a relic or an achievement reward.
4. Choose its perk and amount (percentages as fractions, `0.2` is 20 %), or leave `None`. A new kind of perk goes at the end
   of `DenPerkKind`, is read where it acts, and has its text in `DenPerkText` and in every language of `LocalizationTable1`,
   with a non-breaking space between an amount and its unit.

**Achievement**
1. Create a condition, the achievement and its rewards. To unlock a structure, use **ErccDev → Collection → Rewards →
   Unlock Collection Entry**. The gallery has no run in progress: a condition fills its bar there through `IBestRunProgress` or
   `IMissionCountProgress`.
2. Add the achievement to `AchievementCatalog`, which the gallery reads, and to the prefab
   `Assets/Prefabs/AchievementManager`, which unlocks it.

Write titles and descriptions in English in the asset, and add that same text as a key of `LocalizationTable1` with its
translations. `ContentText` looks them up in the gallery, the den tray and the toasts.

**MagicVillageDash → Create Sample Rewards & Achievements** shows the full wiring, and **Generate Reward Icons** bakes the
missing thumbnails. The shipped ones were redrawn as flat art on a colored card: match them. **ErccDev → Foundation → Validate Catalogs and Achievements** finds duplicate ids.

**Mission.** Add it to `Assets/Settings/Missions/MissionCatalog.asset`, in the position where it should come up, with an `id`
that never changes: the save keeps it. Its text is a key of `LocalizationTable1`, as above. A mission that leaves the
catalog is replaced in the saves that had it. Coins and distances only work per run, without `total`.

**Tutorial step.** Create the step and its condition, add the step to `TutorialManager` in `RunnerScene`, and place a
`TutorialTriggerStep` where it should start. The game stays paused until the condition completes. Conditions run on a
copy, so read `CurrentCondition` instead of the asset.

**Tuning.** Speed is on `GameSpeedController` and scoring on `RunScoreSystem`.

**Graphics options.** Low, Medium and High are the first three levels in **Project Settings → Quality**, each with its own
`Mobile_*RPAsset` in `Assets/Settings/` (Medium uses `Mobile_RPAsset`). Change render scale, antialiasing and shadows in that asset,
and distant detail and texture size in the level. The saved option is the index of the level, so keep their order and leave the
three enabled for Android and iOS. Only the den's light casts shadows: the menu and the run use blob shadows.

## Tests

Run them from **Window → General → Test Runner**, in both the EditMode and PlayMode tabs.

| Fixture | Covers |
| ------- | ------ |
| `FoundationMigrationTests` | Legacy saves load, deleting a save leaves no backup, data assets keep their types, the tutorial pauses only during a step |
| `RunnerHudTests` | Only interactive HUD graphics catch touches, menus cover the HUD while open and let touches through while closed, the HUD and toasts use the theme, large numbers fit their chips, the pause button sounds once |
| `ThemedScenesTests` | Every canvas and text of the built scenes uses the theme, the gallery card's states, the den tray, the back and collection buttons |
| `DenTrayEmptyHintTests` | The den tray's hint shows only when it has no cell |
| `ContentValidationTests` | No shared achievement conditions, rewards, titles or medals, every name, description and mission and record toast is in the translations, every structure is obtainable, one lane width, only reachable biomes are installed, each with its own id, atmosphere and particles, the first one looks like the scene, the snow and the desert are never neighbors, and the swamp touches only the forest and the river |
| `RunnerLogicTests` | The Hunter sees hazards in time, obstacles return to their own pool |
| `HowlMeterTests` | The Howl's bar, phases and restart, the speed multiplier, and which way the Hunter flees |
| `MissionBoardTests` | The rules of the missions: counting, completing, replacing, starting over, unknown missions |
| `ObstacleSafeLaneTests` | Every chunk keeps a lane without obstacles |
| `InterstitialConsentTests` | Nothing reaches the ads SDK without consent |
| `SaveOrderTests` | Saved objects keep their name, type and position |
| `DenInventoryTests` | The den tray is owned minus placed |
| `DenPerksTests` | Only built structures help, perks of a kind add up, each entry has its perk, and each perk a text in every language that keeps an amount with its unit |
| `BiomeDirectorTests` | Biome order, connectors without obstacles, no biome follows itself |
| `BiomeChunkTests` | Every chunk is 40 units long and has no missing piece, and no side prop or collider of the desert or the swamp reaches the lanes |
| `BiomeAtmosphereTests` | A new biome looks like the forest, and a blend lands on its target and never jumps |
| `LocalizationTests` | Every text has a translation in every locale |
| `UiThemeTests` | The project theme is Toy, its fonts have every letter of every language |
| `BrandTests` | The theme has the game title, and the app icon has its Android layers |
| `MainMenuTests` | The menu starts at home, its buttons go where they say, and its texts are localized |
| `RunResultTests` | The stars, numbers and best values of the results |
| `GraphicsQualityTests` | Every graphics option has its own level on a phone and looks better than the one below, new players start at Medium |
| `MainMenuSceneTests` (PlayMode) | The menu records, and opening and closing the settings |
| `BestRunProgressTests` | The progress of the single-run achievements, taken from the best run |
| `ContentTextTests` (PlayMode) | The gallery, the den tray and the toasts translate the names of achievements and structures, the tray's perks fit in every language, and the new record toasts are translated and show a star and no number |
| `GallerySceneTests` (PlayMode) | The gallery speaks the player's language, its cards stand in columns and show each perk without cutting it, and its bars show the best run and the completed missions |
| `RiskPunchTests` | The risk text pops harder with each step of the streak, up to its cap |
| `HudPulseTests` (PlayMode) | The coin chip pulses with touched coins only and the Howl bar when the Howl starts, pulses never add up, and reduced motion shows neither |
| `HitStopTests` (PlayMode) | The slow motion gives the speed back, and a pause or any other writer of the time scale wins |
| `SceneCurtainTests` (PlayMode) | Scene changes finish with time stopped, and a second request is ignored |
| `RunnerSceneTests` (PlayMode) | A real run: obstacle pools, start, pause and its questions, game over, how the crash feels, records, relics after a restart, the risk acts, the Howl and how it feels, the missions and the den perks |

PlayMode tests save to a temp folder, restore `Assets/Data` and deny ad consent before the ad starts. A new one that loads a game scene must derive from
`GameSceneFixture`, which does this and closes the scene before restoring `SaveService`, because the game saves when it closes.

There is no CI, so run them before opening a pull request. Touch gestures also need a check on a device.

## Updating Foundation

The manifest points to the Foundation repository without a version, so the commit in `Packages/packages-lock.json`
decides what you get.

1. Update the package in the Package Manager.
2. Read `CHANGELOG.md` and `MIGRATION.md` in the package.
3. Fix the asmdef references if a module moved. `MagicVillageDash`, `MagicVillageDash.Editor` and
   `MagicVillageDash.Tests.EditMode` each list the Foundation assemblies they use.
4. Run the tests, then play the tutorial, a full run and the den.
5. Commit `packages-lock.json` with the code changes, and update the version in `CLAUDE.md` and the changelog.

Cinemachine and Addressables must stay in the version ranges Foundation supports. Outside them, its Cameras, Loader and
Bootstrap modules are left out with no warning, and the game stops compiling with "type not found" errors.

## Releasing

1. Raise `bundleVersion` and `AndroidBundleVersionCode`.
2. Move the **Unreleased** notes in `CHANGELOG.md` to the new version.
3. Check that [privacy.html](privacy.html) matches the SDKs in use.
4. Check the ad unit id on the `Interstitial` in `IntroScene` and `RunnerScene`. The script default is Google's test id.
5. Check that the consent message is published in AdMob → **Privacy & messaging**. Without it no form is shown.
6. Build, and test on a device.
7. Open a pull request from `develop` to `main`. Merging it also publishes `docs/` on GitHub Pages.

Two things keep the Android build working with Android Gradle 9:

- `Editor/GradleRepoPathFixer` escapes the spaces of the project path in the generated `settings.gradle`. Editing
  `settingsTemplate.gradle` does not work, because the Google dependency resolver rewrites it on every build.
- `android.uniquePackageNames=false` in `gradleTemplate.properties` allows the two libraries of the AdMob plugin that share
  a namespace. Try removing it after updating that plugin.

A build also rewrites many `.png.meta` files and some render pipeline assets. Leave them out of commits.
