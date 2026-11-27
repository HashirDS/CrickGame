# Changelog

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
