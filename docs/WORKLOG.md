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
