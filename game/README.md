# Project Crease: Unity project

Unity 6.3 LTS (6000.3.29f1) project, URP. Open this folder (`game/`) in Unity Hub with "Add project from disk". Exact tool versions are in `../requirements.txt`.

## What is here

- `Assets/Scripts/Core/Sim/CricketSim.cs`: the match model (ball flight, shot timing, outcomes, AI innings). Pure C#, no Unity types, so the same file can run on a server.
- `Assets/Scripts/Core/Data/MatchData.cs`: teams, players, grounds and difficulty levels. All names are invented.
- `Assets/Scripts/Core/Crease.Core.asmdef`: keeps the two files above in an assembly with no engine references.
- `Assets/Scripts/{Gameplay,Cards,UI,AI}`: game code that uses the core model (empty so far).
- `Assets/Editor/XcricketSetup.cs`: project setup and Android APK build (menu: xcricket).
- `Tools/ParityCheck.cs`: prints 30,400 lines of deliveries, shots and innings. `cricket-demo/tests/parity.js` prints the same lines from the browser version. They must be identical. It sits outside `Assets` so Unity does not compile it.

## Not here yet

Scenes, the stadium, player models, animation, cameras, input and menus. Those are built in `cricket-demo` for the browser and still have to be rebuilt in Unity.

## Re-running the parity check (Windows)

From the repository root:

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" -nologo "-out:$env:TEMP\ParityCheck.exe" "game\Assets\Scripts\Core\Sim\CricketSim.cs" "game\Assets\Scripts\Core\Data\MatchData.cs" "game\Tools\ParityCheck.cs"
& "$env:TEMP\ParityCheck.exe" > "$env:TEMP\parity_cs.txt"
node cricket-demo\tests\parity.js > "$env:TEMP\parity_js.txt"
fc.exe "$env:TEMP\parity_cs.txt" "$env:TEMP\parity_js.txt"
```

`fc` must report no differences.
