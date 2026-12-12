# Changelog

Notable changes to Lobito Dash. The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and
versions match `bundleVersion` in the project settings. For anything before 0.1.1, see the git history.

## [Unreleased]

### Added
- EditMode tests for the save reset and for HUD graphics that catch touches.
- This changelog, an architecture overview and a development guide.

### Changed
- Updated ErccDev Foundation from 2.0.1 to 2.3.0. Save, Input and Tutorial are now separate assemblies.
- Saves keep the previous good file as `playerdata.json.bak`, and it is restored if the main file is missing or unreadable.
- Each tutorial step runs on a copy of its condition asset.

### Fixed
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
