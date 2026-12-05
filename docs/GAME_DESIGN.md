# Game design: player cards, ratings, currencies, progression

Version 0.2 (2026-12-05, Ahmed Ali). Status: first draft, open for team review. Code: `game/Assets/Scripts/Cards` (assembly Crease.Cards).

All names and rules here are our own and built on cricket ideas. We looked at how card collection sports games work in general (public help pages only, nothing decompiled or copied), and then designed every system around cricket: batting order, bowling limits, pitch conditions, form, partnerships, caps and nets.

## 0. Version 1 match format

- **Crease 5s:** two innings of **5 overs each** (one per side).
- Each bowler may bowl at most **1 over** per innings (one fifth of the overs, as in real limited-overs cricket), so every XI needs at least 5 bowling options.
- 10 wickets per innings. Later formats (10 and 20 overs) use the same rules with the limit set to one fifth of the overs.

## 1. Player cards

### Roles
| Role | Code |
|---|---|
| Batter | `Batter` |
| Wicketkeeper | `Keeper` |
| Pace bowler | `PaceBowler` |
| Spin bowler | `SpinBowler` |
| All-rounder (pace or spin) | `AllRounder` |

### Batting position (batters, keepers and all-rounders)
Every card that bats has a natural position: **Opener** (slots 1-2), **Middle** (slots 3-4) or **Finisher** (slots 5-7). Batting outside it costs 3 CR. Tailenders (bowlers) have no position and bat 8-11.

### Pitch liking
Every card likes one pitch: **Green** (seam), **Dusty** (spin) or **Flat** (batting). On that pitch the card plays with **+2 Match Form**. Grounds name their pitch Hard, Green or Dusty; a Hard pitch counts as Flat. The pitch is shown before the toss, so picking the XI for the pitch is part of the game.

### Attributes (1-99)
| Group | Attribute | In a match |
|---|---|---|
| Batting | Timing | Wider good and perfect timing windows |
| Batting | Power | Ball speed off the bat, sixes |
| Batting | Technique | Fewer edges against swing and turn |
| Batting | Running | Quicker singles (when running is added) |
| Bowling | Pace | Ball speed (flight speed for spinners) |
| Bowling | Accuracy | How close the ball lands to the target |
| Bowling | Movement | Swing (pace) or turn (spin) |
| Bowling | Variation | Slower balls, yorkers, googlies and how well they are hidden |
| Fielding | Fielding | Catches, ground fielding, throws |
| Keeping | Glovework | Keeper catches and stumpings |

### Crease Rating (CR)
CR is the card's headline number. It is a weighted average of the role's attributes, plus caps, max 99.

| Role | Weights |
|---|---|
| Batter | Timing 30%, Technique 30%, Power 25%, Running 5%, Fielding 10% |
| Pace bowler | Pace 30%, Accuracy 30%, Movement 25%, Variation 10%, Fielding 5% |
| Spin bowler | Movement 35%, Accuracy 30%, Variation 20%, Pace 5%, Fielding 10% |
| Keeper | Glovework 40%, batting score 50%, Fielding 10% |
| All-rounder | batting score 45%, bowling score 45%, Fielding 10% |

### Tiers (by base CR)
| Tier | Base CR | Stitches for a duplicate |
|---|---|---|
| Club | 40-59 | 5 |
| County | 60-69 | 10 |
| Test | 70-79 | 20 |
| Star | 80-89 | 30 |
| Icon | 90-99 | 50 |

Tour cards (from each tour, our name for a season) use the same tiers with a tour badge on the frame.

## 2. Progression

### Caps (0 to 5)
A card earns caps, like a player earns caps for their country.
- A cap costs that player's **Stitches** (duplicate value x 1, 2, 3, 4, 6 for caps 1-5) and **Willow** (1,000 x tier step x cap number, Club = step 1, Icon = step 5).
- Caps 1-4: +1 CR each. Cap 5: +1 CR and unlocks the card's **Signature**, one special shot or delivery (for example a ramp shot or a knuckle ball). Signatures come in a later version.
- Each cap opens 6 more Nets levels.

### Nets (level 0 to 30)
- The player picks a **Nets focus** for each card: Batting, Bowling or Fielding. Every 3 Nets levels add +1 to the attributes of that group only (max +10). Changing focus keeps the level but moves the bonus.
- A Nets level costs **Net Hours** and Willow (both scale with tier and level).
- Nets never change CR. They raise **Match Form**, the number that decides how the card plays.

### Form (from -3 to +3)
Form follows the card's own recent matches in your squad:
- Batter or keeper: 30 or more runs in a match: +1. Out for under 5: -1.
- Bowler: 2 or more wickets in an over: +1. 15 or more runs off an over: -1.
- Form drifts 1 step back toward 0 after every 3 matches it is not used.
Form adds directly to Match Form, so in-form players matter, as in real cricket.

### Match Form
Match Form = CR worked out from the attributes with the Nets bonus, + caps, + Form, + 2 if the pitch suits the card. This is the value the match uses. CR is what the card is worth in the collection.

### Tours (seasons) and account level
- A **Tour** lasts 8 weeks and has its own cards, events and a **Tour Pass** with a free track and a premium track (paid with Cherries, which can be earned).
- **Tour Miles** move you along the Tour Pass and raise your account level. Account level unlocks modes: Quick match at 1, Tour events at 3, Head to head at 5, Leagues at 10.
- Cards keep their CR between tours. Old cards are never weakened.

## 3. The XI and XI Rating

### Slots
11 starters in batting order plus 4 reserves: slots 1-5 batters, 6 keeper, 7 all-rounder, 8-11 bowlers.
- A card out of its role loses CR in that slot: a bowler in a batting slot -8, a batter in a bowling slot -8, anyone but a keeper in the keeper slot -12, a specialist (not an all-rounder) in the all-rounder slot -4.
- Batting outside the natural position: -3 (section 1).

### Bonuses
- **Partnerships:** batters next to each other in slots 1-7 who come from the same invented franchise form a partnership. 2 partnerships: +1 XI Rating, 4 or more: +2.
- **Balanced attack:** at least 2 pace and 1 spin option among the bowlers and all-rounder: +1.

### XI Rating
XI Rating = rounded average of the 11 slot values + bonuses, max 99. An XI is only valid with 11 different players and at least 5 cards that can bowl (the 1-over limit).

## 4. Currencies

| Currency | What it is | Earned by | Spent on |
|---|---|---|---|
| **Willow** | Main currency, named after the wood bats are made from | Matches, events, daily play | Caps, Nets, swaps |
| **Cherries** | Premium currency, named after the red ball | Daily objectives (free, every day), league rewards, Tour Pass, store | Card bundles, premium Tour Pass track, extra XI slots |
| **Stitches** | One balance per player, like the stitches on a ball's seam | Duplicate cards, events | Caps for that player |
| **Golden Stitches** | Stitches for any player | Tour rewards, achievements | Turned into one player's Stitches, same tier. Never sold for real money |
| **Tour Miles** | Tour progress | Every match and objective | Tour Pass, account level. Reset each tour |
| **Bails** | Event currency | Matches in that event | That event's shop. Expire when the event ends |
| **Net Hours** | Practice time | Matches, events, recycling spare Stitches | Nets levels |

### Fair play rules
- Every card, Icons included, can be earned without paying.
- Bundles show their odds before buying. A Test or better card is guaranteed at least every 10 bundles, a Star or better at least every 50.
- No energy limit in matches against people.
- No balance can go below zero. Once online play exists, the server checks all spending; the current code is the local rules model.

## 5. How cards drive the match model

The match model (`Crease.Core`) takes `Batter.Timing`, `Batter.Power` and a `Bowler` with pace, swing and turn. `CardToSim` builds these from Match Form attributes:
- Batter.Timing = 0.8 + Timing / 250, Batter.Power = 0.8 + Power / 250 (50 gives 1.0)
- Pace: PaceMax = 110 + Pace x 0.45 km/h, PaceMin = PaceMax - 8, Swing = Movement / 25
- Spin: PaceMax = 70 + Pace x 0.25 km/h, PaceMin = PaceMax - 8, Turn = Movement / 25

First guesses, to be tuned in play. The parity check uses fixed values, not cards, so tuning these never breaks it.

## 6. Starter set
- Eight Pakistani regional teams: Kashmir, Gilgit-Baltistan, Punjab, Saraikistan, Sindh, Balochistan, Hazara, Khyber Pakhtunkhwa. These are the franchises for partnerships.
- 15 invented players each (120 cards), with names that fit the region. Real players only after licences are signed.
- Each team: 5 batters (2 openers, 2 middle, 1 finisher), 2 keepers, 2 all-rounders (pace and spin), 4 pace, 2 spin. Tiers: 1 Star, 3 Test, 5 County, 6 Club. No Icons; they come with Tours.
- Default XI Ratings 68-70, so no region starts stronger. Roster: docs/STARTER_CARDS.md.

## 6a. Match rewards (version 1)
After each innings:
- Willow: 150 + 5 a run + 10 a four + 20 a six.
- Net Hours: 10 + 2 a perfect shot.
- Tour Miles: 50 + 1 a run.
- Form: each XI batter who scores 30 or more goes up one step, one who scores under 5 goes down one (range -3 to +3). Reserves who sit out drift one step back towards 0.
The profile (cards, wallet, form, region, matches) is saved on the device.

## 7. Modes (build order)
1. Quick match vs AI, Crease 5s (the batting scene exists; bowling and the second innings come next).
2. Tour events: themed match series with Bails and tour cards.
3. Head to head (online, needs a server).
4. Leagues with friends.

## Open questions
- Trading between players, or only Stitches (simpler, no real-money trading risk)?
- Super Over to settle a tie in Crease 5s?
- Final game name.
