# xcricket: team guide (read this first, every session)

Shared guide for everyone working on this game (people and Claude). Developed by **Datix AI** and **xactgen**. Repo: github.com/HashirDS/Game (the older datixai/cricgame repo is no longer used).

## What this is
Project Crease (also called xcricket in the Datix AI files; final name not decided): a mobile 3D cricket game, playable cricket plus a player card collection system (cards, squads, shards, gems, seasons, live events). Android first, iOS later. All teams, players and grounds are invented.

## Current status
- Version: see `VERSION` (single source of truth)
- Browser prototype (`cricket-demo/`): batting, ball model, AI innings, menus, full match work
- C# match model: now in `game/Assets/Scripts/Core` (assembly Crease.Core), compiles in Unity 6.3, parity check passes
- Unity project (`game/`): Android APK builds and runs with the batting scene (62.7 MB development build, checked on the Medium Phone API 37 emulator on 2026-12-01)
- First Unity scene: `game/Assets/Scripts/Gameplay/MatchController.cs` builds a pitch, batter, bowler, ball and camera from placeholder shapes on Play and runs a five-over batting innings driven by CricketSim. 12 edit-mode tests and 1 play-mode test pass
- In-match UI (`game/Assets/Scripts/UI`), code-built stadium with broadcast lighting, and jointed player rigs are in. Players are still placeholder rigs, not human models
- Next: try the APK on a real Android phone (frame rate, touch timing); rigged human models with animation clips; menus, toss and team selection in Unity
- Unity batch commands (tests, builds) need Unity Hub open and signed in, or they stop with "No valid Unity Editor license"
- Shapes made at run time must use `game/Assets/Resources/Crease/PlaceholderLit.mat` (or PlaceholderUnlit.mat), not the default primitive material, which renders magenta in Android builds
- Card system designed (docs/GAME_DESIGN.md) and coded in `game/Assets/Scripts/Cards` (Crease.Cards), with a starter set of 120 invented players in eight Pakistani regional teams (docs/STARTER_CARDS.md). 239 card checks pass. Version 1 format: Crease 5s, 5 overs per innings, 1 over per bowler
- Squad screen (`game/Assets/Scripts/SquadUI`) comes before the match; the chosen XI plays the match. After the innings a results panel gives rewards and form, saves the profile on the device, and offers Play again or back to the squad. Checked on the emulator on 2026-12-05
- iOS module installed, iOS builds not set up yet (need a Mac or Unity Build Automation)
- Last updated: 2026-12-05 by Ahmed Ali

## Start of every work session (everyone)
1. `git pull` before touching anything.
2. Read this file, `CHANGELOG.md` (top section) and the last entries of `docs/WORKLOG.md`.
3. Check the "Who is working on what" table below so two people never edit the same scene or prefab at once.

## End of every work session (everyone)
1. Add an entry to `docs/WORKLOG.md` (date, name, what you did, what is next, any problems).
2. Add your changes under `## [Unreleased]` in `CHANGELOG.md`.
3. Update "Current status" and "Who is working on what" in this file if they changed.
4. Record any design or technical decision in `docs/DECISIONS.md`.
5. Commit with your own git identity, then `git pull --rebase` and `git push`.

## Who is working on what
| Person | Area | Files / scenes they own right now |
|---|---|---|
| Ahmed Ali (Datix AI) | Project setup, build pipeline, card system | `game/Assets/Editor`, build settings, `game/Assets/Scripts/Cards`, `game/Assets/Scripts/SquadUI`, `game/Assets/Tests/Squad`, `docs/GAME_DESIGN.md` |
| asher / Hashir (HashirDS) | Browser prototype, C# match model, Unity batting scene, in-match UI, stadium look | `cricket-demo/`, `game/Assets/Scripts/Core`, `game/Assets/Scripts/Gameplay`, `game/Assets/Scripts/UI`, `game/Assets/Tests` |
| (third member) | (fill in) | (fill in) |

Unity scenes and prefabs cannot be merged safely. Claim a scene or prefab here before editing it, release it when done.

## Tools and versions (every PC must match)
Exact versions of every app, language setting, SDK and Unity package are in `requirements.txt`. Check it when setting up a new PC, and update it (plus CHANGELOG.md and docs/DECISIONS.md) whenever the team agrees to change a version.
- Unity **6.3 LTS (6000.3.29f1)** with Android Build Support (OpenJDK, Android SDK and NDK). Do not upgrade Unity without team agreement.
- Android Studio (emulator: Pixel 7, API 35 Google Play image)
- VS Code with the Unity extension (Unity: Edit > Preferences > External Tools > Visual Studio Code)
- Blender 5.3 for 3D models

## Project layout
- `cricket-demo/`: browser prototype (three.js). Run: `cd cricket-demo` then `node serve.js`, open http://localhost:5173. Checks: `node tests/sim.test.js`
- `game/Assets/Scripts/Core`: C# match model and data (assembly Crease.Core, no Unity references). Any change to `cricket-demo/sim.js` or `CricketSim.cs` must keep the parity check passing (see game/README.md)
- `game/`: the Unity project (open this folder in Unity Hub with "Add project from disk")
- `game/Assets/Art/Models`: Blender `.blend` / `.fbx` files
- `game/Assets/Scripts/{Gameplay,Cards,UI,AI}`: C# code by area. `Gameplay/MatchController.cs` is the first playable batting scene (assembly Crease.Game)
- `game/Assets/Tests`: edit-mode and play-mode tests (Unity Test Runner). The play-mode test saves pictures to `game/Captures`, which is not committed
- Keep the repo in a short folder path. In a deeply nested folder, Unity package files pass the Windows path-length limit and the project fails to import
- `game/Assets/Editor/XcricketSetup.cs`: project setup and APK build (menu: xcricket)
- `game/Assets/Scripts/Cards`: card system rules (assembly Crease.Cards, no Unity references). Checks: `game/Tools/CardsCheck.cs` (see game/README.md)
- `docs/`: GAME_DESIGN.md (cards, ratings, currencies, rules), ARCHITECTURE.md (structure), WORKLOG.md (daily work record), DECISIONS.md (decisions)
- `Builds/`: local APK output, never committed

## Build
Unity menu **xcricket > Build Android APK** writes `Builds/xcricket.apk`. Install on the emulator by dragging the APK onto it, or `adb install -r Builds/xcricket.apk`.
Settings: package `com.datixai.xcricket`, landscape, IL2CPP, ARM64, min Android 7.0 (API 24).

## Versioning
- Semantic version in `VERSION`: MAJOR.MINOR.PATCH (0.x while in development).
  - PATCH: bug fixes. MINOR: new features. MAJOR: public release milestones (1.0.0 = first store release).
- The build script reads `VERSION` and sets the app version and Android version code automatically. Never set them by hand in Unity.
- When releasing: move `[Unreleased]` items in `CHANGELOG.md` under the new version with the date, bump `VERSION`, commit, and tag: `git tag v0.2.0` then `git push --tags`.

## Team rules
- Pull before work, push small and often. Never force push to `main`.
- Commit as yourself (your own git user.name and email). No AI attribution lines in commits.
- Never commit secrets: keystores (`*.keystore`, `*.jks`), passwords, API keys. Share them privately.
- No long dashes (the em dash and en dash characters) in any text, code or docs. Use commas, colons or plain hyphens.
- Use demo data only. No real player names or likenesses until licences are signed.
- Large binary files (big textures, audio, models over 50 MB): agree on Git LFS first.
