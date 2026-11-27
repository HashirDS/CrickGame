# Decisions record

Every important design or technical decision, so nobody has to ask "why did we do this". Newest at the top.

Template:

```
## D-NNN | YYYY-MM-DD | Title
- Decided by:
- Decision:
- Why:
- Alternatives considered:
```

---

## D-005 | 2026-11-27 | First Unity scene is built in code, not in a scene file
- Decided by: asher
- Decision: MatchController builds the pitch, players, ball and camera from primitives when Play starts, in whatever scene is open. No scene or prefab was edited.
- Why: scenes and prefabs cannot be merged safely between people, and no art assets exist yet. Building in code lets the gameplay loop be tested now and replaced piece by piece.
- Alternatives considered: hand-built scene with prefabs (merge conflicts, and nothing to put in it yet).

## D-004 | 2026-11-27 | Android first, iOS later
- Decided by: Ahmed Ali
- Decision: build and test on Android first. iOS module installed, iOS builds later via Unity Build Automation or a Mac.
- Why: iOS apps can only be built and signed on macOS; Android can be built and tested fully on our Windows PCs.
- Alternatives considered: buy a Mac mini now, rent a cloud Mac.

## D-003 | 2026-11-27 | ARM64 only for Android
- Decided by: Ahmed Ali
- Decision: Android target architecture ARM64, IL2CPP.
- Why: required by Google Play; Unity 6.3 dropped x86_64 Android. The x86_64 emulator runs ARM64 apps through translation.
- Alternatives considered: none.

## D-002 | 2026-11-27 | Unity 6.3 LTS with URP
- Decided by: Ahmed Ali
- Decision: Unity 6.3 LTS (6000.3.29f1), Universal Render Pipeline, Mobile renderer.
- Why: most mobile cricket games use Unity; LTS gives long-term fixes; URP runs well on budget phones.
- Alternatives considered: Unreal (too heavy for budget phones), Godot (weaker mobile 3D ecosystem).

## D-001 | 2026-11-27 | Game concept
- Decided by: Ahmed Ali
- Decision: playable cricket plus a player card collection system (cards, shards, gems, seasons), fair progression (top cards earnable), runs on low-end phones, local languages.
- Why: no current cricket game combines deep card collection with good gameplay; pay-to-win and poor low-end performance are the top complaints about competitors.
- Alternatives considered: pure simulation (crowded market), pure manager game (niche).
