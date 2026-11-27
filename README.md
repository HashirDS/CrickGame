# Project Crease

A 3D cricket game for Android and iOS, in early development. Current version: **0.4.0** (see `VERSION`).

Developed by **Datix AI** and **xactgen**. Team members: read [CLAUDE.md](CLAUDE.md) first, every session.

Three things live in this repository:

- `cricket-demo/`: a playable browser build. It is the working prototype for gameplay, match flow and controls.
- `unity/`: the match model and game data in C#, written for Unity 6.
- `game/`: the Unity 6.3 LTS project (URP) with Android build setup. Open this folder in Unity Hub. The C# from `unity/` still has to be moved in.

Every team, player, ground and sponsor name in the game is invented. No real player, team or tournament is used.

## What works today

| Area | Browser build | Unity |
|---|---|---|
| Ball model (swing, bounce, turn, pitch conditions) | Yes | Yes, as C# |
| Batting: six shots, loft, timing windows | Yes | Yes, as C# (rules only) |
| AI innings | Yes | Yes, as C# |
| Teams, grounds, difficulty data | Yes | Yes, as C# |
| 3D stadiums, players, cameras | Yes | Not started |
| Menus, toss, full match, practice nets | Yes | Not started |
| Playable bowling | No | No |
| Moving fielders, running between wickets | No | No |
| Online play, accounts, server | No | No |

The `game/` Unity project opens and builds an Android APK (sample scene only, ran on a Pixel 7 emulator). The match model is not in it yet.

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

The C# port is checked against the browser version by `unity/Tools/ParityCheck.cs` and `cricket-demo/tests/parity.js`. Both print the same 30,400 lines (5,000 deliveries, 25,000 shots, 400 innings) and the outputs must be identical. See `unity/README.md` for how to run it.

## Versions

| Component | Version |
|---|---|
| Project Crease | 0.4.0 |
| Unity editor for `game/` | 6000.3.29f1 (6.3 LTS); all tool versions in requirements.txt |
| three.js (bundled in `cricket-demo/vendor`, MIT licence) | 0.187.0 |
| Node.js used for the local server and checks | 26.13.1 |
| Unity target | Unity 6 (LTS), URP |
| C# compiler used for the parity check | .NET Framework 4 `csc` (the code avoids newer C# syntax so it also compiles there) |

History is in [CHANGELOG.md](CHANGELOG.md).

## Languages

Line counts for code written for this project, as of 0.3.0. The bundled three.js library (80,699 lines) is not counted.

| Language | Files | Lines | Used for |
|---|---|---|---|
| JavaScript | 8 | 1,332 | Browser game, match model, checks, local server |
| C# | 3 | 556 | Match model and data for Unity, parity check |
| CSS | 1 | 117 | Menus and in-match interface |
| HTML | 1 | 113 | Page structure and screens |
| **Total** | **13** | **2,118** | |

## Documentation

- [CLAUDE.md](CLAUDE.md): team guide, rules, who is working on what.
- [requirements.txt](requirements.txt): exact versions every PC must use.
- [docs/WORKLOG.md](docs/WORKLOG.md): work record, every person adds an entry per session.
- [docs/DECISIONS.md](docs/DECISIONS.md): decisions and why they were made.
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md): how the game is structured and why.
- [unity/README.md](unity/README.md): what is on the Unity side and how to set it up.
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
unity/
  Assets/Scripts/Sim/     CricketSim.cs, the match model in C#
  Assets/Scripts/Data/    MatchData.cs, teams and grounds in C#
  Tools/                  ParityCheck.cs
docs/
  ARCHITECTURE.md, WORKLOG.md, DECISIONS.md
CLAUDE.md, VERSION, requirements.txt, CHANGELOG.md
```
