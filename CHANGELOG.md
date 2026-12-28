# Changelog

Notable changes to Lobito Dash. The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and
versions match `bundleVersion` in the project settings. For anything before 0.1.1, see the git history.

## [Unreleased]

### Added
- The Toy theme for the interface: Lilita One and Nunito Bold, with its palette, style and art.
- Vibration on the buttons, with a switch for it in the settings.
- The main menu shows the best distance and the most coins of a run.
- The results give one star for each record beaten in the run: distance, coins and score.
- Restarting, replaying the tutorial, opening the den and quitting from the pause ask before the run is lost.
- The pause shows the distance and coins of the run, and its den button shows how many structures are waiting.
- The den tray says when there is nothing left to place.
- EditMode tests for the theme, the main menu, the results, the HUD, every themed scene, the empty den tray and the
  graphics levels, and PlayMode tests for the menu, scene changes, the start screen, the pause and the gallery.
- The gallery shows the achievements before the structures, with a bar for how close the best run came to each one.
- The names and descriptions of achievements and structures are translated in the gallery, the den and the toasts.
- The new record toasts of a run are translated and show the star of the results screen.
- Taking risks pays points: escaping an obstacle at the last moment (25), making the Hunter jump to the wrong side (50) and
  making it crash (100). Acts less than 4 seconds apart multiply them, up to x5. Each one shows a translated text, sounds
  and vibrates.
- The Howl: the same acts fill a bar (10, 15 and 25 out of 100), and a full bar makes the wolf howl for 5 seconds. The world
  runs 25% faster, obstacles break, coins of every lane fly to the wolf and the Hunter flees. One second of grace follows,
  with the bar blinking. The bar starts empty in each run and does not fill in the tutorial.
- Missions: three short goals are always active, on the start and results screens. Some add up between runs and some must be
  done in one. Completing one shows a toast, and the next run replaces it. The missions follow a list that starts over.
- Two den structures and two achievements for completing missions: a wooden chair at 5 and a wooden table at 15.
- Den perks: a structure built in the den gives the next runs a small help, such as part of the Howl bar at the start, a
  longer Howl or a wider close call window. The den tray and the gallery say what each one gives, and it stops helping
  when it is taken down. An empty den plays as before.
- Each biome has its own atmosphere: sky, fog, light and the color of the mountains change smoothly when the wolf enters the
  river or the snow. The forest looks as before.
- The desert, a new biome with cacti, dry trees, palms and a light sandstorm. The run reaches it from the forest or the river,
  and never from the snow.
- The swamp, a new biome with dead trees, giant mushrooms, fallen logs, puddles and bubbles, under a thick green fog. The
  run reaches it from the forest or the river, and never from the snow or the desert.
- Crashing is felt: a strong shake and vibration, a short slow motion, and one soft flash with a color fringe. Reduced motion
  leaves out the slow motion and the flash.
- The Howl starts with a punch: the camera widens, the wolf stretches and a faint color fringe passes. Each obstacle it breaks
  vibrates and pushes the camera a little. Reduced motion leaves only the vibration, the voice and the glow.
- The text of a risk act pops, and more with each step of the streak. Reduced motion shows it still.
- A lane clash with the Hunter is felt: the wolf and the Hunter squash and the phone vibrates, more when the intruder is
  shoved back. Reduced motion leaves only the vibration.
- The coin counter pulses with each coin picked up, and the Howl bar pulses when it fills. Reduced motion shows both still.

### Changed
- The main menu is rebuilt with Foundation's UI kit, and its buttons are translated. Back closes the settings.
- The start, pause and results screens are rebuilt with the same kit, and Back works on them. The wolf that reacts to taps
  shows only on the start screen, because the results have their buttons where it stood.
- The settings are rebuilt with the same kit, translated, and are one screen for the menu and the run.
- The HUD, the toasts, the gallery and the den use the Toy theme and stay inside the safe area. Coins and distance are
  chips, and the gallery's cards stand in up to three columns.
- The gallery's summary and buttons are translated, and the den's tray is titled "Den" instead of "Collection".
- Each graphics option is now a quality level of its own. High is sharper than before, with smooth edges, more distant
  detail and soft shadows in the den. Medium looks like the old High, and Low renders fewer pixels.
- New players start at Medium. Saved games keep their option.
- A new title in toy letters replaces the ribbon in the menu and the start screen, and the app icon is the wolf, with the
  two layers Android uses to shape it.
- Foundation's curtain covers scene changes. Easy Transition is no longer needed to open the project.
- Updated ErccDev Foundation from 2.3.0 to 2.9.0. Audio and the shared events and services are now separate assemblies.
- Music and ambience come back after an audio device change or an interruption, such as a call.
- The camera shakes and pushes in when the Hunter arrives, and more when it crashes. Its lens distortion is lighter, so the
  HUD stays readable.
- Reduced motion leaves out the stretch of the Hunter when it arrives and crashes.

### Fixed
- The Hunter's camera shake and zoom had never been visible, because Cinemachine wrote over them.
- The wolf and the Hunter no longer end up in the same lane when one changes lanes in a long frame, or goes to the lane that the
  other is just leaving.
- Placing a structure in the den no longer plays a second sound that ignored the volume settings.
- An obstacle built into a chunk, such as a gap in a river bridge, comes back when the chunk is used again. One broken by
  the Hunter stayed gone.
- The graphics options changed little more than distant detail and textures on a phone, where the shadow and antialiasing
  values were ignored.
- Pausing during a tutorial step and resuming no longer lets the step run.
- Earned entries in the gallery show their gold frame.
- The new record toasts no longer show the old record as the new one.
- Every achievement has its own title, and the medals for 1000 coins and 1500 meters show the right number.
- The settings no longer cover their own rows with the Accept button on short and wide screens.
- Leaving a run no longer lets the world move behind the scene change.
- The coin combo text no longer stays on top of the pause and the results.
- Two Portuguese texts, "Distância:" and "Pontuação:", had broken letters.
- **Build Rewards Gallery Scene** no longer replaces the gallery's card with the old design.
- The Android build works again with the Gradle version of Unity 6000.3.28, also from a folder with spaces in its path.

## [0.1.2] - 2026-12-23

### Added
- EditMode tests for the save reset and for HUD graphics that catch touches.
- Ad consent (Google UMP) before any ad is requested, and a **Privacy options** button in the main menu settings where
  the law requires it.
- EditMode tests that validate content: achievements, obtainable structures, lane widths and biomes.
- EditMode tests for ad consent, save order, the free lane, the den tray, biome changes and translations, and
  PlayMode tests that play `RunnerScene` (obstacle pools, game over, records, relics after a restart).
- This changelog, an architecture overview and a development guide.

### Changed
- Updated ErccDev Foundation from 2.0.1 to 2.3.0. Save, Input and Tutorial are now separate assemblies.
- Saves keep the previous good file as `playerdata.json.bak`, and it is restored if the main file is missing or unreadable.
- Each tutorial step runs on a copy of its condition asset.
- The 500 m achievement has a new id (`run_500_meters`), so players who got it early can earn it properly.

### Fixed
- Withdrawing ad consent also stops an ad that was already loaded from being shown.
- The 500 m achievement unlocked at 100 m. It now needs 500 m and gives the Well, which could not be obtained before.
- The Hunter sees hazards early enough to dodge them at high speed.
- Obstacles return to the pool of the factory that spawned them.
- Relics spawn again: the collection was switched off in `RunnerScene`, so the Swing could not be obtained.
- Relics line up with the lanes, and they reach the current scene's collection after a restart.
- Chunks with several obstacle lines always keep a free lane.
- The test biome is no longer loaded in `RunnerScene`.
- Touching the den tray no longer pans the camera.
- Touches on the pause button and the menus no longer reach the player.
- **Reset Save Data** also deletes the backup, so the old save does not come back.

## [0.1.1] - 2026-12-11

### Added
- "Hunter" enemy AI that chases the player's lane with telegraphed moves.
- Player defend: hold the screen to brace and repel the Hunter.
- New-best record celebrations, speed-driven camera FOV and particles, and scene transitions.
- Production AdMob ids and ad frequency.

### Changed
- Upgraded to Unity 6000.3.28f1.
- Migrated to ErccDev Foundation 2.0.1. Saves made with older versions still load.
