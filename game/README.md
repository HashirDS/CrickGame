# Project Crease: Unity project

Unity 6.3 LTS (6000.3.29f1) project, URP. Open this folder (`game/`) in Unity Hub with "Add project from disk". Exact tool versions are in `../requirements.txt`.

## What is here

- `Assets/Scripts/Core/Sim/CricketSim.cs`: the match model (ball flight, shot timing, outcomes, AI innings). Pure C#, no Unity types, so the same file can run on a server.
- `Assets/Scripts/Core/Data/MatchData.cs`: teams, players, grounds and difficulty levels. All names are invented.
- `Assets/Scripts/Core/Crease.Core.asmdef`: keeps the two files above in an assembly with no engine references.
- `Assets/Scripts/Gameplay/MatchController.cs`: the first playable scene. On Play it builds a pitch, stumps, stands, batter, bowler, fielders, ball and camera from primitives and runs a five-over batting innings against the AI side's bowlers. It asks `CricketSim` for every outcome. Keys: A pull, S flick, W drive, D cover, E cut, Space defend, L loft, Enter new innings.
- `Assets/Resources/Crease/PlaceholderLit.mat`: the URP Lit material every placeholder shape uses. Without it the scene is magenta in Android builds. `Assets/Scripts/Gameplay/Editor/CreaseAssets.cs` recreates it (menu: xcricket > Create Placeholder Material).
- `Assets/Scripts/Cards`: card system rules (assembly Crease.Cards, no Unity references): cards, Crease Rating, caps, nets, form, currencies, the XI and XI Rating, match format, CardToSim, and the starter set (StarterSet.cs: 120 invented players in eight Pakistani regional teams). Design: `../docs/GAME_DESIGN.md`. Not used by any screen yet.
- `Assets/Scripts/AI`: empty so far.
- `Assets/Tests`: edit-mode tests for the match model (expected values come from the browser version) and a play-mode test that bats through one over and saves three pictures to `Captures/`. Run them from Window, General, Test Runner.
- `Assets/Editor/XcricketSetup.cs`: project setup and Android APK build (menu: xcricket).
- `Tools/ParityCheck.cs`: prints 30,400 lines of deliveries, shots and innings. `cricket-demo/tests/parity.js` prints the same lines from the browser version. They must be identical. It sits outside `Assets` so Unity does not compile it.
- `Tools/CardsCheck.cs`: checks on the card rules and the starter set (see below).

## Not here yet

Real player models and animation (players are capsules), a proper UI (the score and shot buttons use Unity's immediate-mode GUI), a real stadium, menus, toss, the opposition innings on screen, bowling, moving fielders and sound. Most of these exist in `cricket-demo` for the browser and still have to be rebuilt in Unity.

## Re-running the parity check (Windows)

From the repository root:

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" -nologo "-out:$env:TEMP\ParityCheck.exe" "game\Assets\Scripts\Core\Sim\CricketSim.cs" "game\Assets\Scripts\Core\Data\MatchData.cs" "game\Tools\ParityCheck.cs"
& "$env:TEMP\ParityCheck.exe" > "$env:TEMP\parity_cs.txt"
node cricket-demo\tests\parity.js > "$env:TEMP\parity_js.txt"
fc.exe "$env:TEMP\parity_cs.txt" "$env:TEMP\parity_js.txt"
```

`fc` must report no differences.

## Running the card checks (Windows)

From the repository root:

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" -nologo "-out:$env:TEMP\CardsCheck.exe" game\Assets\Scripts\Core\Sim\CricketSim.cs game\Assets\Scripts\Core\Data\MatchData.cs game\Assets\Scripts\Cards\PlayerCard.cs game\Assets\Scripts\Cards\Collection.cs game\Assets\Scripts\Cards\Squad.cs game\Assets\Scripts\Cards\CardToSim.cs game\Assets\Scripts\Cards\StarterSet.cs game\Assets\Scripts\Cards\CardTeams.cs game\Tools\CardsCheck.cs
& "$env:TEMP\CardsCheck.exe"
```

It must print `All 210 card checks passed.` (the number grows as checks are added). `& "$env:TEMP\CardsCheck.exe" --list` prints the starter set; paste it into `docs/STARTER_CARDS.md` after changing the set.
