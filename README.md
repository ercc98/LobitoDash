# Lobito Dash

Lobito Dash is a stylized three-lane endless runner for mobile, built with Unity 6. Guide a wolf through a village and wild biomes that stream endlessly toward the camera, dodge hazards, hold off a rival hunter, collect coins, and bring structures home to your den.

> The project started as **Magic Village Dash**. That name lives on in the code (`MagicVillageDash` namespace, assembly and editor menu).

## Project Highlights

- **Responsive lane running** – `LaneRunner` combines CharacterController movement with lane snapping and jumping, driven by swipes.
- **The Hunter** – `EnemyAI` chases the player's lane with telegraphed moves. Hold the screen to brace and repel it.
- **Procedural world streaming** – `ChunkSpawner` recycles chunks while a shared `GameSpeedController` sets the pace and `BiomeDirector` handles biome transitions.
- **Collectible economy** – Coins spawn on automatic rails or on predefined `CoinSegment` lines, and feed `CoinCounter` and `RunScoreSystem`.
- **Collections & achievements** – Achievement unlocks and relic pickups discover entries in a shared `CollectionCatalog`, shown in the collection gallery.
- **Den meta-progression** – Structures earned in a run are placed in a forest clearing (`DenScene`) and persist between sessions.
- **Persistence** – `GameDataService` saves records, settings, achievements, collection and den to `playerdata.json`.
- **Localization** – English, Spanish, Portuguese, French and German.

## Repository Structure

```
Assets/
  Animations/, Images/, Models/,   Art, audio and effects.
  Sounds/, VFX/, Shaders/
  Data/                Saved ScriptableObjects and chunk spawn configs.
  Localization/        Locales and string tables.
  Prefabs/             Chunks, collectibles, rewards, UI and service prefabs.
  Scenes/              See "Scenes" below.
  Scripts/
    MagicVillageDash/  Game-specific scripts, organized by module.
  Settings/            Biomes, achievements, collection, tutorial, input and URP assets.
  Tests/EditMode/      Edit mode tests.
docs/                  Privacy policy, published with GitHub Pages from `main`.
Packages/              Unity package manifest and lock file.
ProjectSettings/       Project-wide Unity configuration.
```

Shared, reusable systems (EventBus, `SaveService`, audio toolkit, swipe input, scene loader, pause/tutorial bases, pooling/factories) live in the [`com.erccdev.foundation`](https://github.com/ercc98/Foundation) package, pulled in via its git URL. Game scripts subclass and wire those bases.

### Scenes

| Scene | Purpose |
| ----- | ------- |
| `IntroScene` | Splash screen; first scene in the build |
| `MainMenuScene` | Hub that leads to the run, the den and the collection |
| `RunnerScene` | Core gameplay |
| `DenScene` | Place earned structures |
| `CollectionScene` | Gallery of achievements and rewards |

## Requirements

- **Unity 6000.3.28f1** (see `ProjectSettings/ProjectVersion.txt`), with Android or iOS Build Support to build for a device.
- **Git** available on the PATH, so Unity can fetch the Foundation package.
- **Third-party assets that are not in this repository.** They are gitignored because of their licenses or size:

| Asset | Location | Without it |
| ----- | -------- | ---------- |
| Feel (More Mountains) | `Assets/Feel/` | Scripts don't compile |
| Easy Transition (PixeLadder) | `Assets/IgnoreFolder/Easy Transition/` | Scripts don't compile |
| Google Mobile Ads Unity plugin | `Assets/GoogleMobileAds/` | Scripts don't compile |
| Art, VFX and sound packs | `Assets/IgnoreFolder/` | Missing models, effects and sounds |
| Firebase `google-services.json` | `Assets/Settings/FirebaseFiles/` | Analytics is not configured |

## Getting Started

1. **Clone the repository.** The default branch is `develop`.
   ```bash
   git clone https://github.com/ercc98/LobitoDash.git
   ```
2. **Add the third-party assets** listed above, keeping their `.meta` files so references stay linked.
3. **Open the folder in Unity Hub** with the editor version above. Unity resolves the packages in `Packages/manifest.json`.
4. **Open a scene**: `IntroScene` for the full flow, or `RunnerScene` to iterate on gameplay.
5. **Enter Play Mode.**

## Controls

Input goes through Foundation's `SwipeInputSystem`, wired to the player by `RunnerSwipeController`. In the editor, use the mouse as the finger.

| Action | Gesture |
| ------ | ------- |
| Change lane | Swipe left / right |
| Jump | Swipe up |
| Crouch | Swipe down |
| Defend | Touch and hold; the shield rises after a short charge |
| Den camera | Drag to pan, pinch to zoom (mouse wheel in the editor) |

## Gameplay Loop

1. The player starts centered on the lane grid. The first run plays the tutorial.
2. Chunks move toward the camera and are recycled ahead as the speed increases.
3. Coins and distance add to the score. The Hunter fights for the player's lane.
4. Hitting an `ObstacleHazard` ends the run, and `RunScoreSystem.CommitIfBest()` saves new records.
5. Earned structures wait in the den tray, ready to be placed.

## Building a Player

1. In **File → Build Profiles**, select Android or iOS and switch to it.
2. Check that `IntroScene` is the first enabled scene.
3. Press **Build** or **Build And Run**.

## Tests

Run the edit mode tests from **Window → General → Test Runner**. They cover loading legacy saves, the saved data assets, and tutorial pausing.

## Extending the Project

- **Obstacles**: add a trigger collider and the `ObstacleHazard` component to a prefab, then spawn it through an `ObstacleFactory`.
- **Biomes**: create a `BiomeDefinition` (**Create → MagicVillageDash → Biomes**) and wire its chunk factories and transitions.
- **Rewards and achievements**: create the entry, condition and achievement assets, and list them in `CollectionCatalog` and `AchievementCatalog`.
- **Scoring**: tweak `pointsPerMeter` and `pointsPerCoin` on `RunScoreSystem`.
- **Saved data**: only append to `GameDataService.BuildObjects()`. Reordering the list or renaming a saved type can lose player data.

The **MagicVillageDash** editor menu generates reward icons and sample rewards. **MagicVillageDash → Test → Reset Save Data** clears the saved progress; run it with Play Mode stopped.

## Branches and Releases

- `develop` is the default branch. Create feature branches from it and open pull requests against it.
- `main` holds releases only. It is protected, and changes reach it through a pull request from `develop`.

## Licensing

This project is licensed under the MIT License. See [LICENSE](LICENSE) for the full text. Art assets and third-party packages remain subject to their respective licenses; verify terms before redistributing them outside this repository.

[Privacy policy](https://ercc98.github.io/LobitoDash/privacy.html)
