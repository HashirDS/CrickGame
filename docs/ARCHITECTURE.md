# Architecture

Project Crease is split into three layers. Each one can be replaced without touching the others.

```
  data      teams, players, grounds, difficulty        data.js / MatchData.cs
    |
  model     ball flight, shot timing, outcomes, AI     sim.js  / CricketSim.cs
    |
  view      stadium, players, cameras, menus, input    render3d.js, main.js (browser); MatchController.cs (Unity)
```

## 1. The match model decides everything

The model is a set of pure functions. It has no clock, no rendering and no random source of its own.

- A match has one seed. Each ball's seed is derived from the match seed and the ball number.
- `makeDelivery(seed, bowler)` builds a delivery: speed, length, line, swing, movement off the pitch.
- The ball's path is a formula, not a physics simulation. Position at any time comes from `ballPos(delivery, t)`. This avoids the usual problem of a fast ball passing through a thin bat between physics steps.
- `resolveShot(delivery, input, batter, options)` takes the shot, the loft flag and the moment the player pressed, and returns the outcome: runs, wicket, timing grade and the path of the hit ball.

Because the same seed and the same input always give the same result, a server can re-run any ball and reject a result a modified app invents. The browser version and the C# version are checked against each other line for line, so client and server can run different languages and still agree.

Timing works on the gap between when the bat arrives and when the ball arrives. The gap falls into one of four grades: perfect, good, mistimed, miss. A shot that does not suit the ball (for example a pull to a yorker) costs one grade. Difficulty widens or narrows the windows and changes how fast game time runs.

## 2. Content is data

A player is a record: name, height, build, colours, role, batting ratings, and bowling ratings for bowlers. A ground is a record: boundary size and pitch behaviour (how much the ball swings and turns). A team is a kit and eleven players.

All names are invented. Licensed names and likenesses would replace the contents of the data files without changing any other code.

## 3. One skeleton for every player

Every person on the field (batter, bowler, keeper, fielders, umpire) is drawn from the same skeleton and the same set of poses. Height and build scale it; colours and accessories (helmet, pads, gloves, cap, bat) come from the player's role and kit.

In the browser build the body is made of simple shapes and the poses are hand-written. In the production game the same idea carries over as one shared humanoid rig, swappable head meshes on a common topology, kits as texture swaps, and motion-captured animation. Adding a player then needs no new rigging and no new animation.

## 4. The view only draws

`render3d.js` builds the stadium, lights, players and cameras, and draws whatever state it is given. `main.js` owns menus, input and the ball-by-ball loop. Neither decides an outcome; they ask the model, the same way the real game will ask a server.

Match flow in the browser build:

```
home -> setup (teams, ground, overs, difficulty) -> toss
     -> opposition innings (calculated by the model) and your innings (played)
     -> result
```

## What is deliberately not here yet

- A server. The model is written so one can verify every ball, but none exists.
- Playable bowling, moving fielders and running between wickets.
- Sculpted player models, faces and motion capture.
- In Unity: menus, toss, real player models, animation and a proper UI. The Unity scene is a first batting slice built from placeholder shapes.
