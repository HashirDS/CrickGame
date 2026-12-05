# Work log

Every person adds an entry at the END of each work session. Newest entry at the top.

Template (copy it):

```
## YYYY-MM-DD | Name (company) | version X.Y.Z
- Did:
- Next:
- Problems / blockers:
- Files or scenes touched:
```

---

## 2026-12-05 (late night) | Ahmed Ali (Datix AI) | version 0.4.0 (unreleased work)
- Did: match rewards (Willow, Net Hours, Tour Miles), form changes after each match, a profile saved on the device, a results panel with Play again and Squad, and the wallet and form on the squad screen. Checked the whole loop on the emulator. Added the SquadFlowTests play-mode test.
- Next: install FC Mobile and cricket games on the emulator for reference (needs a Google sign-in by the user); then spending currencies (nets, caps) and bowling.
- Problems / blockers: the Squad button reloads the scene; tests use SquadScreen.ReopenWithoutReload instead, because a reload during tests disturbs the test runner.
- Files or scenes touched: game/Assets/Scripts/Cards/Profile.cs, StarterSet.cs, game/Assets/Scripts/SquadUI (Ui.cs, ProfileStore.cs, MatchWatcher.cs, SquadScreen.cs), game/Assets/Tests/Squad, game/Tools/CardsCheck.cs, docs. No scenes or prefabs edited.

## 2026-12-05 (night) | Ahmed Ali (Datix AI) | version 0.4.0 (unreleased work)
- Did: checked yesterday's squad screen fixes on the emulator: layout fits and is centred, swapping works, Play starts the match with the chosen XI (Kashmir vs Gilgit-Baltistan, kits and bowler names right). Made the pitch name match the in-match HUD. Play-mode test passes.
- Next: rewards after a match (Willow, Net Hours, Tour Miles, form updates), then a way back from the match to the squad screen.
- Problems / blockers: none. Tell asher about the small hooks in MatchController, MatchHud and the play test (see the 2026-12-05 evening entry).
- Files or scenes touched: game/Assets/Scripts/SquadUI/SquadScreen.cs, docs/GAME_DESIGN.md, CHANGELOG.md, CLAUDE.md, docs/WORKLOG.md. No scenes or prefabs edited.

## 2026-12-05 (evening) | Ahmed Ali (Datix AI) | version 0.4.0 (unreleased work)
- Did: squad screen (Crease.SquadUI) before the match, cards now drive the match (CardTeams), Finisher slots 5-7. Unity tests pass (1 play-mode, 12 edit-mode), 227 card checks pass. First APK with the screen ran on the emulator and the screen showed correctly; fixed the reserve columns spilling over, the ground name wrapping, and centred the layout on wide phones.
- Next (resume here): the fixed APK is built (Builds/xcricket.apk) but not yet looked at, the emulator went offline. Start the emulator, install, check the squad screen layout, try a swap and Play. Then push. After that: rewards after a match (Willow, Net Hours, Tour Miles, form updates).
- Problems / blockers: small changes in asher's files (MatchController.cs, MatchHud.cs, MatchPlayTests.cs) to start the match from the squad screen; tell asher.
- Files or scenes touched: game/Assets/Scripts/SquadUI (new), game/Assets/Scripts/Cards (CardTeams.cs new, CardToSim.cs, Squad.cs), game/Assets/Scripts/Gameplay/MatchController.cs, game/Assets/Scripts/UI/MatchHud.cs, game/Assets/Tests/Play/MatchPlayTests.cs, game/Tools/CardsCheck.cs, docs. No scenes or prefabs edited.

## 2026-12-05 (later) | Ahmed Ali (Datix AI) | version 0.4.0 (unreleased work)
- Did: starter card set, 120 invented players in eight Pakistani regional teams (Kashmir, Gilgit-Baltistan, Punjab, Saraikistan, Sindh, Balochistan, Hazara, Khyber Pakhtunkhwa), names chosen to fit each region. Roster in docs/STARTER_CARDS.md. 210 card checks pass, Unity compiles.
- Next: squad screen (pick a region, set the XI, see XI Rating). Then, with asher, use the chosen XI in MatchController.
- Problems / blockers: real player names wait for licences; the names in StarterSet.cs are the only place to change.
- Files or scenes touched: game/Assets/Scripts/Cards/StarterSet.cs, game/Tools/CardsCheck.cs, docs/STARTER_CARDS.md, docs/GAME_DESIGN.md, CHANGELOG.md, CLAUDE.md, game/README.md. No scenes or prefabs edited.

## 2026-12-05 | Ahmed Ali (Datix AI) | version 0.4.0 (unreleased work)
- Did: built the APK from the command line with the batting scene and ran it on the Pixel 7 emulator (API 35): it runs, no errors in the log. Wrote docs/GAME_DESIGN.md (card system with our own names and cricket rules, Crease 5s as the version 1 format) and coded it in game/Assets/Scripts/Cards (Crease.Cards). 43 checks in game/Tools/CardsCheck.cs pass, Unity compiles it with no errors.
- Next: team review of GAME_DESIGN.md. Starter card set (invented players for the four teams), a squad screen, then wiring the XI into MatchController so card stats drive the match. Second innings and AI batting for Crease 5s.
- Problems / blockers: no real phone yet, so frame rate is still not measured. The emulator started with the Android Studio emulator, not from the Unity SDK.
- Files or scenes touched: docs/GAME_DESIGN.md, game/Assets/Scripts/Cards (new), game/Tools/CardsCheck.cs, game/ProjectSettings/ProjectSettings.asset (version only), CHANGELOG.md, CLAUDE.md, docs/DECISIONS.md, game/README.md. No scenes or prefabs edited.

## 2026-12-01 (afternoon) | asher (HashirDS) | version 0.4.0 (unreleased work)
- Did: new uGUI interface (Crease.UI), code-built stadium and broadcast lighting, jointed player rigs replacing capsules. Play test now bats a whole innings through the real buttons. Checked the interface on the API 37 emulator: it renders, and touch works (Loft toggled).
- Next: try on a real phone for frame rate; replace the rig with rigged human models and animation clips; menus, toss and team selection in Unity; study a top mobile sports game for structure and flow.
- Problems / blockers: development builds open URP's Rendering Debugger on fast taps, now disabled in code. Realistic players need 3D model files from outside the project (rigged humans plus animation); not decided yet.
- Files or scenes touched: game/Assets/Scripts/UI (new), game/Assets/Scripts/Gameplay (Presentation/ new, MatchController.cs), game/Assets/Resources/Crease, game/Assets/Tests/Play. No scenes or prefabs edited.

## 2026-12-01 | asher (HashirDS) | version 0.4.0 (unreleased work)
- Did: re-ran the Unity tests after the merge (12 edit-mode, 1 play-mode, all pass). Built the APK with the batting scene using xcricket > Build Android APK from the command line and ran it on the Medium Phone API 37 emulator. Found and fixed a magenta scene (missing shader on runtime primitives) by adding a URP Lit material in Resources. Rebuilt, reinstalled, confirmed the scene, score card and buttons show and the innings advances.
- Next: try the APK on a real Android phone for frame rate and touch timing. Replace the immediate-mode HUD with a proper UI sized for phones. Menus and toss in Unity.
- Problems / blockers: Unity batch runs fail with "No valid Unity Editor license" unless Unity Hub is open and signed in. The emulator hung on first start and needed a cold boot with software graphics (-no-snapshot -gpu swiftshader_indirect); it is then very slow and Android shows "Pixel Launcher isn't responding" pop-ups that are not caused by the game. Building changes ProjectSettings.asset and the two RP assets locally; I did not commit those, they are Ahmed's area.
- Files or scenes touched: game/Assets/Scripts/Gameplay (MatchController.cs, Editor/), game/Assets/Resources/Crease, README.md, CHANGELOG.md, CLAUDE.md, docs/. No scenes or prefabs edited.

## 2026-11-27 | asher (HashirDS) | version 0.4.0 (unreleased work)
- Did: added the first Unity scene driven by CricketSim (MatchController: pitch, stumps, stands, batter, bowler, fielders, ball, batting camera and follow camera, keyboard and on-screen shot buttons), all built in code from placeholder shapes. Added 12 edit-mode tests and 1 play-mode test; all pass in Unity 6.3. Re-ran the parity check (30,400 lines, identical) and the browser model checks (pass).
- Next: build an APK with the batting scene and run it on the emulator. Replace the placeholder figures and the immediate-mode HUD. Menus and toss in Unity.
- Problems / blockers: the project fails to import from a deeply nested folder (Windows path-length limit), so keep the repo in a short path. I had made the same move of the match model into game/ at the same time as Ahmed; his version is the one kept. A tag named v0.4.0 that I pushed by mistake, on a commit that was never on main, is deleted.
- Files or scenes touched: game/Assets/Scripts/Gameplay, game/Assets/Tests, README.md, CHANGELOG.md, CLAUDE.md, docs/. No scenes or prefabs edited.

## 2026-11-27 | Ahmed Ali (Datix AI) | version 0.4.0 (unreleased work)
- Did: moved the C# match model (CricketSim, MatchData, Crease.Core.asmdef) into game/Assets/Scripts/Core and ParityCheck into game/Tools. Compiled in Unity 6.3 (no errors), re-ran the parity check (30,400 lines, identical) and the browser model checks (pass).
- Next: first Unity scene driven by CricketSim (pitch, batter, ball), batting input.
- Problems / blockers: none.
- Files or scenes touched: game/Assets/Scripts/Core, game/Tools, game/README.md, README.md, CLAUDE.md, cricket-demo/tests/parity.js (comment only)

## 2026-11-27 | Ahmed Ali (Datix AI) | version 0.4.0
- Did: merged the xcricket setup (Unity project, build script, team docs) into HashirDS/Game, keeping all of Project Crease 0.3.0. Combined README, CHANGELOG and .gitignore. Moved the repo from datixai/cricgame to HashirDS/Game.
- Next: move unity/Assets/Scripts (CricketSim, MatchData) into game/Assets/Scripts and check it compiles in Unity 6.3. Agree on the final game name.
- Problems / blockers: none.
- Files or scenes touched: README.md, CHANGELOG.md, .gitignore, CLAUDE.md, requirements.txt, VERSION, docs/WORKLOG.md

## 2026-11-27 | Ahmed Ali (Datix AI) | version 0.1.0 (xcricket numbering, before the merge)
- Did: set up the dev PC (Android Studio, Pixel 7 emulator, Unity 6.3 LTS with Android and iOS modules, Blender 5.3, VS Code Unity extension). Created the Unity project, Android build settings and build script. Built the first APK and ran it on the emulator. Added team guide, versioning, changelog and this log.
- Next: game design document, core batting and bowling prototype, card data model.
- Problems / blockers: Unity editor and module installs need admin approval on Windows. Unity 6.3 does not support x86_64 Android, so builds are ARM64 only (the emulator runs them fine). iOS builds need a Mac or Unity Build Automation.
- Files or scenes touched: game/Assets/Editor/XcricketSetup.cs, ProjectSettings, .gitignore, CLAUDE.md, VERSION, CHANGELOG.md, docs/
