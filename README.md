# Project Crease

A 3D cricket game for Android and iOS, in early development. Current version: **0.4.0** (see `VERSION`).

Developed by **Datix AI** and **xactgen**. Team members: read [CLAUDE.md](CLAUDE.md) first, every session.

Two things live in this repository:

- `cricket-demo/`: a playable browser build. It is the working prototype for gameplay, match flow and controls.
- `game/`: the Unity 6.3 LTS project (URP) with Android build setup, the C# match model and game data in `game/Assets/Scripts/Core`, tests, and a first playable batting scene built from placeholder shapes. Open this folder in Unity Hub.

Every team, player, ground and sponsor name in the game is invented. No real player, team or tournament is used.

![Stadium and players in Unity](docs/unity-stadium.png)

*The Unity scene: code-built stadium, broadcast lighting and jointed placeholder players, captured by the automated play test.*

![In-match interface](docs/unity-hud.png)

*The in-match interface: score card, result banner, timing meter and thumb-sized shot buttons.*

![The same scene running on Android](docs/android-first-run.png)

*The Android build running on an emulator, with the placeholder score card and shot buttons.*

## What works today

| Area | Browser build | Unity |
|---|---|---|
| Ball model (swing, bounce, turn, pitch conditions) | Yes | Yes |
| Batting: six shots, loft, timing windows | Yes | Yes |
| AI innings | Yes | Model only, not shown on screen |
| Teams, grounds, difficulty data | Yes | Yes |
| Pitch, stumps, ball, cameras | Yes | Yes, placeholder shapes |
| Players | Shared skeleton with poses | Same skeleton and poses, jointed placeholder rig |
| Stadiums | Three, with crowd and lighting | One, two-tier stands, crowd, roof, floodlights, boards, broadcast grade |
| In-match interface | Yes | Yes: score card, banner, timing meter, shot buttons, end panel |
| Menus, toss, full match, practice nets | Yes | No. One five-over batting innings only |
| Playable bowling | No | No |
| Moving fielders, running between wickets | No | No |
| Online play, accounts, server | No | No |

The `game/` Unity project compiles the C# match model (assembly `Crease.Core`) and builds an Android APK (the earlier build, with the sample scene only, ran on a Pixel 7 emulator). A first batting scene now uses the model: press Play in any scene and the match builds itself. It has been run in the editor by an automated test that bats through an over, and as an Android APK on an emulator, where the scene, score card and shot buttons show and the innings advances. It has not been tried on a real phone, so frame rate and touch timing are unknown.

## Build the Android app

Needs the exact versions in [requirements.txt](requirements.txt) (Unity 6000.3.29f1 with Android Build Support). Open `game/` in Unity, then use the menu **xcricket > Build Android APK**. The APK is written to `Builds/xcricket.apk`.

## Run the browser build

Needs Node.js. Tested with Node 26.13.1.

```
cd cricket-demo
node serve.js
```

Then open http://localhost:5173.

Controls: A pull, S flick, W drive, D cover, E cut, Space defend, L loft, Esc pause. On a phone, use the on-screen buttons.

## Checks

```
cd cricket-demo
node tests/sim.test.js
```

This runs 20,000-ball checks on the match model: results repeat exactly for the same seed, every delivery is physically sensible, and better timing scores more and loses fewer wickets.

The C# port is checked against the browser version by `game/Tools/ParityCheck.cs` and `cricket-demo/tests/parity.js`. Both print the same 30,400 lines (5,000 deliveries, 25,000 shots, 400 innings) and the outputs must be identical. See `game/README.md` for how to run it.

The Unity project has its own tests in `game/Assets/Tests` (Unity Test Runner): 12 edit-mode tests that check the match model against known results from the browser version, and 1 play-mode test that starts the match, bats through an over and saves three pictures to `game/Captures`.

## Versions

| Component | Version |
|---|---|
| Project Crease | 0.4.0 |
| Unity editor for `game/` | 6000.3.29f1 (6.3 LTS); all tool versions in requirements.txt |
| three.js (bundled in `cricket-demo/vendor`, MIT licence) | 0.187.0 |
| Node.js used for the local server and checks | 26.13.1 |
| Universal Render Pipeline | 17.3.0 |
| Unity Input System | 1.20.1 |
| Unity Test Framework | 1.6.0 |
| C# compiler used for the parity check | .NET Framework 4 `csc` (the code avoids newer C# syntax so it also compiles there) |

History is in [CHANGELOG.md](CHANGELOG.md).

## Languages

Line counts for code written for this project, after 0.4.0. Not counted: the bundled three.js library (80,699 lines) and the files Unity generates from its project template.

| Language | Files | Lines | Used for |
|---|---|---|---|
| JavaScript | 8 | 1,332 | Browser game, match model, checks, local server |
| C# | 7 | 1,179 | Unity match model, data, first scene, tests, build script, parity check |
| CSS | 1 | 117 | Menus and in-match interface |
| HTML | 1 | 113 | Page structure and screens |
| **Total** | **17** | **2,741** | |

## Documentation

- [CLAUDE.md](CLAUDE.md): team guide, rules, who is working on what.
- [requirements.txt](requirements.txt): exact versions every PC must use.
- [docs/WORKLOG.md](docs/WORKLOG.md): work record, every person adds an entry per session.
- [docs/DECISIONS.md](docs/DECISIONS.md): decisions and why they were made.
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md): how the game is structured and why.
- [game/README.md](game/README.md): what is in the Unity project and how to run the parity check.
- [CHANGELOG.md](CHANGELOG.md): what changed in each version.

## Repository layout

```
cricket-demo/
  index.html, style.css   screens and styling
  main.js                 menus, input, HUD, ball-by-ball loop
  render3d.js             stadium, lighting, players, cameras (three.js)
  sim.js                  match model: pure functions, seeded, no rendering
  characters.js           shared skeleton, poses, animation sampling
  data.js                 teams, players, grounds, difficulty levels
  serve.js                local static file server
  tests/                  model checks and the parity printer
  vendor/                 three.js 0.187.0
game/                     Unity 6.3 LTS project (open in Unity Hub)
  Assets/Editor/          XcricketSetup.cs, project setup and APK build
  Assets/Scripts/Core/    Crease.Core assembly: Sim/CricketSim.cs (match model), Data/MatchData.cs (teams, grounds)
  Assets/Scripts/Gameplay/  MatchController.cs, the first playable batting scene
  Assets/Scripts/         Cards, UI, AI (empty so far)
  Assets/Tests/           edit-mode and play-mode tests
  Tools/                  ParityCheck.cs (outside Assets, not compiled by Unity)
docs/
  ARCHITECTURE.md, WORKLOG.md, DECISIONS.md
CLAUDE.md, VERSION, requirements.txt, CHANGELOG.md
```
