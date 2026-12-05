# Changelog

All notable changes, newest first. Add your changes under [Unreleased] as you work; they move under a version number at release. The version number lives in `VERSION`.

## [Unreleased]

- Match rewards and a saved profile: after each innings the player gets Willow (150 + 5 a run + 10 a four + 20 a six), Net Hours (10 + 2 a perfect shot) and Tour Miles (50 + 1 a run). XI batters gain or lose form from their own score, and reserves drift back to normal. The profile (all 120 starter cards, wallet, form, chosen region, matches played) is saved on the device (Profile.cs, ProfileStore.cs) and the squad screen shows the wallet and each card's form.
- Results panel when the innings ends (MatchWatcher.cs): score, rewards, form changes and totals, with Play again and Squad (back to the squad screen). Checked on the Pixel 7 emulator. New play-mode test SquadFlowTests (squad, swap, Play, innings, rewards, Play again, back); 2 play-mode and 12 edit-mode tests pass, 239 card checks pass.

- Checked the squad screen on the Pixel 7 emulator (2400 x 1080): layout fits and is centred, a swap (keeper from the reserves) updates the slot values and XI Rating, and Play starts the match with the chosen XI, region kits and the opponent's bowlers. The squad screen now shows the ground's own pitch name (Hard, Green, Dusty), the same as the match.

- Added the squad screen (game/Assets/Scripts/SquadUI, assembly Crease.SquadUI), shown before the match: pick your region, the opponent and the ground (its pitch shows which cards like it), see the XI in batting order with each slot's value and penalties, the 4 reserves, XI Rating, partnerships, balanced attack and the 5-bowler rule. Tap a player, then another, to swap them. Best XI resets, Play starts the match with your XI against the opponent's best XI.
- The match now uses the cards: CardTeams turns an XI into the match team (batting order, keeper, 5 bowlers, kits per region). Form and pitch liking change how a card plays.
- Batting positions: Finisher now covers slots 5-7 (was 6-7), Middle 3-4.
- Small hooks in asher's code so the match waits for the squad screen: MatchController.AutoStart, StartTeam, StartOpponent, StartGround; MatchHud skips its own start when AutoStart is false; the play test taps the squad screen's Play button first. Play-mode test and 12 edit-mode tests pass, 227 card checks pass.

- Added the starter card set (game/Assets/Scripts/Cards/StarterSet.cs): 120 invented players in eight Pakistani regional teams of 15: Kashmir, Gilgit-Baltistan, Punjab, Saraikistan, Sindh, Balochistan, Hazara and Khyber Pakhtunkhwa. Each team has 5 batters, 2 keepers, 2 all-rounders, 4 pace and 2 spin bowlers, and 1 Star, 3 Test, 5 County and 6 Club cards. Default XI Ratings are 68-70, so the teams are even. Full roster in docs/STARTER_CARDS.md.
- CardsCheck now runs 210 checks (starter set included), all pass. Unity compiles it with no errors.

- Added the card system design, docs/GAME_DESIGN.md: our own cricket names and rules. Crease Rating (CR), tiers Club to Icon, caps (0-5) and nets (0-30) for progress, form from recent matches, pitch liking, batting positions, partnerships and XI Rating. Currencies: Willow, Cherries, Stitches, Golden Stitches, Tour Miles, Bails, Net Hours. Version 1 format is Crease 5s: 5 overs per innings, 1 over per bowler.
- Added the card rules in code: game/Assets/Scripts/Cards (assembly Crease.Cards, no Unity references): cards and CR, collection and wallet, caps and nets, the XI and XI Rating, match format, and CardToSim, which turns card attributes into match model values. Compiles in Unity 6.3 with no errors.
- Added game/Tools/CardsCheck.cs: checks on the card rules, all pass.
- Rebuilt the APK (46 MB, development) and ran it on the Pixel 7 emulator (API 35): the stadium, players, score card, timing meter and shot buttons show, no errors in the log, about 514 MB memory in use. ProjectSettings now carries version 0.4.0, code 400, from VERSION.

- New in-match interface (game/Assets/Scripts/UI, assembly Crease.UI), built with uGUI and sized for landscape phones: score card with ball-by-ball chips, bowler card, result banner with commentary, a timing meter whose zones come from the match model's timing windows, round shot buttons that fire on touch-down with arrows pointing where each shot goes, a loft toggle, shot assist highlight and an end-of-innings panel with Play again. Replaces the immediate-mode placeholder.
- New stadium and look (game/Assets/Scripts/Gameplay/Presentation): two-tier stands with a painted crowd, roof, floodlight towers, 32 sponsor boards, sight screen, sky dome, a striped outfield and a worn pitch, all generated in code. Sun with soft shadows, sky-coloured ambient light, FXAA and a broadcast grade (ACES tone mapping, bloom, contrast, vignette).
- Players are now jointed rigs on the shared skeleton ported from the browser build (legs, pads, boots, torso, arms, gloves, head, hair, cap or helmet with grille, bat), with stance, backlift, shot, run-up, delivery and follow-through poses. Still placeholders until rigged models arrive.
- The on-device Rendering Debugger is turned off; fast tapping opened it in development builds.
- The play-mode test now plays a whole innings through the real on-screen buttons, checks the score card and end panel, and tests Play again and Loft.

- Moved the C# match model and data from `unity/` into the Unity project at `game/Assets/Scripts/Core` (assembly Crease.Core). It compiles in Unity 6.3 with no errors. `unity/` is removed.
- Moved the parity check to `game/Tools/ParityCheck.cs`. Re-run after the move: 30,400 lines, no differences. Browser model checks pass.
- Added a first playable scene in Unity (`game/Assets/Scripts/Gameplay/MatchController.cs`): a five-over batting innings on a pitch built from placeholder shapes, with a batting camera and a camera that follows the ball after a hit. It builds itself when Play is pressed, in any scene, so no scene file was edited.
- Added Unity tests in `game/Assets/Tests`: 12 edit-mode tests that check the match model against results from the browser version, and a play-mode test that bats through an over and saves pictures to `game/Captures`. All pass in Unity 6.3.
- Built an Android APK with the batting scene (62.7 MB, development build) and ran it on an emulator (Medium Phone, API 37, ARM64 through translation). The scene, score card and shot buttons all show, and the innings advances.
- Fixed: the whole 3D scene was magenta in the Android build. Shapes made with GameObject.CreatePrimitive get Unity's built-in default material, which has no URP shader in a player build. The scene now uses `game/Assets/Resources/Crease/PlaceholderLit.mat` (URP Lit). The editor menu xcricket > Create Placeholder Material recreates it if it is ever missing.
- Not done yet: not tried on a real phone, so frame rate and touch timing are unknown (the emulator ran it far too slowly to judge). The score card text is small on a phone screen.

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
