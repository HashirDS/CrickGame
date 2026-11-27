# Changelog

All notable changes, newest first. Add your changes under [Unreleased] as you work; they move under a version number at release. The version number lives in `VERSION`.

## [Unreleased]

- Moved the C# match model and data from `unity/` into the Unity project at `game/Assets/Scripts/Core` (assembly Crease.Core). It compiles in Unity 6.3 with no errors. `unity/` is removed.
- Moved the parity check to `game/Tools/ParityCheck.cs`. Re-run after the move: 30,400 lines, no differences. Browser model checks pass.
- Added a first playable scene in Unity (`game/Assets/Scripts/Gameplay/MatchController.cs`): a five-over batting innings on a pitch built from placeholder shapes, with a batting camera and a camera that follows the ball after a hit. It builds itself when Play is pressed, in any scene, so no scene file was edited.
- Added Unity tests in `game/Assets/Tests`: 12 edit-mode tests that check the match model against results from the browser version, and a play-mode test that bats through an over and saves pictures to `game/Captures`. All pass in Unity 6.3.
- Not done yet: no APK has been built with the new scene, and the scene's buttons and score display have not been checked by eye.

## 0.4.0 (2026-11-27)

Merged the xcricket setup work (Datix AI) into this repository.

- Added a Unity 6.3 LTS project (URP 3D template) in `game/`, with Android build settings: package com.datixai.xcricket, landscape, IL2CPP, ARM64, min API 24.
- Added the `xcricket` editor menu (Apply Project Setup, Build Android APK). The first test APK built and ran on a Pixel 7 emulator (sample scene only).
- Added team files: CLAUDE.md (team guide), VERSION (single source for the app version), requirements.txt (exact tool, SDK and package versions), docs/WORKLOG.md and docs/DECISIONS.md.
- Not done yet: the C# match model in `unity/Assets/Scripts` is not yet inside the `game/` Unity project.

## 0.3.0 (2026-11-27)

- Ported the match model and game data to C# for Unity (`unity/Assets/Scripts`).
- Added a parity check: the C# port and the browser version print 30,400 lines of deliveries, shots and innings, and the two outputs are identical.

## 0.2.0 (2026-11-27)

- Rebuilt the browser game in real 3D with three.js: three stadiums (day, evening, night), shadows, crowd, floodlights and 3D players on one shared skeleton.
- Added four fictional teams of eleven, a home menu, match setup, toss, a full match against an AI side, practice nets and a result screen.
- Added pitch conditions, per-ground boundary sizes, difficulty levels, shot assist, a timing meter, a wagon wheel and commentary lines.
- Redesigned the controls: shot buttons sit in the direction each shot goes.

## 0.1.0 (2026-11-27)

- First playable prototype: one bowler, one batter, one ball, drawn in 2D.
- Seeded, closed-form ball model and timing-based batting with six shots.
- One skeleton and one animation set shared by every player.
