# Project Crease: Unity side

This folder holds the parts of the game that are ready to go into a Unity 6 project.

## What is here

- `Assets/Scripts/Sim/CricketSim.cs`: the match model (ball flight, shot timing, outcomes, AI innings). Pure C#, no Unity types, so the same file can run on a server.
- `Assets/Scripts/Data/MatchData.cs`: teams, players, grounds and difficulty levels. All names are invented.
- `Assets/Scripts/Crease.Core.asmdef`: keeps the two files above in an assembly with no engine references.
- `Tools/ParityCheck.cs`: prints 30,400 lines of deliveries, shots and innings. `cricket-demo/tests/parity.js` prints the same lines from the browser version. They must be identical.

## Not here yet

Nothing that needs the Unity editor: scenes, the stadium, player models, animation, cameras, input and menus. Those are built in `cricket-demo` for the browser and still have to be rebuilt in Unity.

## Setting up

1. Install Unity Hub, then Unity 6 with Android Build Support and iOS Build Support.
2. In Unity Hub create a new project from the "Universal 3D" (URP) template.
3. Copy this folder's `Assets/Scripts` into the new project's `Assets` folder.

## Re-running the parity check (Windows)

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" -nologo "-out:$env:TEMP\ParityCheck.exe" "Assets\Scripts\Sim\CricketSim.cs" "Assets\Scripts\Data\MatchData.cs" "Tools\ParityCheck.cs"
```

Run the resulting program, run `node tests/parity.js` in `cricket-demo`, and compare the two outputs.
