// Checks for the card rules (game/Assets/Scripts/Cards). Outside Assets, so Unity does not compile it.
// Run from the repo root (see game/README.md). Prints "All card checks passed." or the failures.
using System;
using Crease.Cards;

static class CardsCheck
{
    static int failures;

    static void Check(bool ok, string what)
    {
        if (!ok) { failures++; Console.WriteLine("FAIL: " + what); }
    }

    static Attributes Flat(int v)
    {
        return new Attributes { Timing = v, Power = v, Technique = v, Running = v, Pace = v, Accuracy = v,
            Movement = v, Variation = v, Fielding = v, Glovework = v };
    }

    static int next;
    static OwnedCard Card(CardRole role, int v, string franchise, BatPosition pos)
    {
        next++;
        var d = new CardDef { Id = "c" + next, PlayerId = "p" + next, Name = "Test " + next, Franchise = franchise,
            Role = role, Position = pos, Likes = PitchType.Flat, Stats = Flat(v),
            Bowling = role == CardRole.SpinBowler ? BowlingType.Spin : role == CardRole.PaceBowler || role == CardRole.AllRounder ? BowlingType.Pace : BowlingType.None };
        return new OwnedCard(d);
    }

    static int Main()
    {
        // CR: flat attributes give that value for every role
        foreach (CardRole r in Enum.GetValues(typeof(CardRole)))
            Check(Card(r, 75, "A", BatPosition.Middle).Def.BaseCr == 75, "flat 75 gives CR 75 for " + r);

        // Weights: a batter with great timing but no fielding
        var bat = Card(CardRole.Batter, 80, "A", BatPosition.Opener);
        bat.Def.Stats.Fielding = 20;
        Check(bat.Def.BaseCr == 74, "batter CR weights (expected 74, got " + bat.Def.BaseCr + ")");

        // Tiers
        Check(Ratings.TierFor(59) == Tier.Club && Ratings.TierFor(60) == Tier.County && Ratings.TierFor(79) == Tier.Test
            && Ratings.TierFor(80) == Tier.Star && Ratings.TierFor(90) == Tier.Icon, "tier bands");

        // Duplicates become stitches, caps cost stitches and willow
        var col = new Collection();
        var gold = Card(CardRole.PaceBowler, 72, "A", BatPosition.None).Def;   // Test tier
        Check(col.Receive(gold), "first copy is new");
        Check(!col.Receive(gold) && col.Wallet.Stitches(gold.PlayerId) == 20, "duplicate gives 20 stitches");
        var owned = col.Find(gold.Id);
        Check(col.AwardCap(owned) == UpgradeResult.NotEnoughWillow, "cap needs willow");
        col.Wallet.Add(Currency.Willow, 100000);
        Check(col.AwardCap(owned) == UpgradeResult.Done && owned.Caps == 1 && owned.Cr == 73, "cap 1 adds 1 CR");
        Check(col.Wallet.Stitches(gold.PlayerId) == 0 && col.Wallet.Get(Currency.Willow) == 97000, "cap 1 costs 20 stitches and 3,000 willow");
        Check(col.AwardCap(owned) == UpgradeResult.NotEnoughStitches, "cap 2 needs 40 stitches");
        Check(!col.Wallet.Spend(Currency.Cherries, 1) && col.Wallet.Get(Currency.Cherries) == 0, "no balance below zero");

        // Golden stitches convert 1 for 1
        col.Wallet.Add(Currency.GoldenStitches, 40);
        Check(col.Wallet.ConvertGolden(gold.PlayerId, 40) && col.AwardCap(owned) == UpgradeResult.Done, "golden stitches pay for cap 2");

        // Nets: limited by caps, focus group only, CR unchanged
        col.Wallet.Add(Currency.NetHours, 100000);
        for (int i = 0; i < 12; i++) Check(col.Nets(owned) == UpgradeResult.Done, "nets level " + (i + 1));
        Check(col.Nets(owned) == UpgradeResult.NeedsCap, "2 caps allow 12 nets levels");
        Check(owned.NetsBonus == 4 && owned.MatchStats.Pace == 76 && owned.MatchStats.Timing == 72, "nets bonus on bowling only");
        Check(owned.Cr == 74, "nets do not change CR");

        // Form and pitch
        var f = Card(CardRole.Batter, 70, "A", BatPosition.Opener);
        f.RecordBatting(45); f.RecordBatting(31);
        Check(f.Form == 2 && f.MatchForm(PitchType.Flat) == 74 && f.MatchForm(PitchType.Green) == 72, "form +2, pitch liking +2");
        f.RecordIdle(); f.RecordIdle(); f.RecordIdle();
        Check(f.Form == 1, "form drifts toward 0 after 3 idle matches");

        // Format: Crease 5s, 1 over per bowler, 5 bowlers needed
        Check(MatchFormat.Crease5s.OversPerInnings == 5 && MatchFormat.Crease5s.MaxOversPerBowler == 1
            && MatchFormat.Crease5s.BowlersNeeded == 5, "Crease 5s bowling limit");

        // XI: in role, partnerships, balanced attack
        var xi = new Squad();
        xi.Starters[0] = Card(CardRole.Batter, 80, "Harbour", BatPosition.Opener);
        xi.Starters[1] = Card(CardRole.Batter, 80, "Harbour", BatPosition.Opener);
        xi.Starters[2] = Card(CardRole.Batter, 80, "Harbour", BatPosition.Middle);
        xi.Starters[3] = Card(CardRole.Batter, 80, "Valley", BatPosition.Middle);
        xi.Starters[4] = Card(CardRole.Batter, 80, "Valley", BatPosition.Middle);
        xi.Starters[5] = Card(CardRole.Keeper, 80, "Coast", BatPosition.Finisher);
        xi.Starters[6] = Card(CardRole.AllRounder, 80, "Coast", BatPosition.Finisher);
        xi.Starters[7] = Card(CardRole.PaceBowler, 80, "A", BatPosition.None);
        xi.Starters[8] = Card(CardRole.PaceBowler, 80, "B", BatPosition.None);
        xi.Starters[9] = Card(CardRole.SpinBowler, 80, "C", BatPosition.None);
        xi.Starters[10] = Card(CardRole.SpinBowler, 80, "D", BatPosition.None);
        Check(xi.IsValid, "full XI is valid");
        Check(xi.Partnerships == 4 && xi.BalancedAttack && xi.Bonus == 3 && xi.XiRating == 83, "XI Rating 80 + 3 (got " + xi.XiRating + ")");

        // Penalties
        Check(Squad.RolePenalty(CardRole.PaceBowler, SlotType.Batting) == 8 && Squad.RolePenalty(CardRole.Batter, SlotType.Keeper) == 12
            && Squad.RolePenalty(CardRole.AllRounder, SlotType.Bowling) == 0, "role penalties");
        Check(Squad.PositionPenalty(BatPosition.Finisher, 0) == 3 && Squad.PositionPenalty(BatPosition.Opener, 1) == 0
            && Squad.PositionPenalty(BatPosition.Opener, 9) == 0, "position penalties");

        // Too few bowlers: swap the all-rounder for a batter, only 4 can bowl
        xi.Starters[6] = Card(CardRole.Batter, 80, "Coast", BatPosition.Finisher);
        Check(!xi.IsValid && xi.XiRating == 0, "XI needs 5 bowlers for Crease 5s");

        // Same player twice is not allowed
        xi.Starters[6] = xi.Starters[0];
        Check(!xi.IsValid, "same player twice is invalid");

        // Cards into the match model
        var b = CardToSim.ToBatter(Card(CardRole.Batter, 50, "A", BatPosition.Middle));
        Check(Math.Abs(b.Timing - 1.0) < 1e-9 && Math.Abs(b.Power - 1.0) < 1e-9, "attribute 50 gives sim 1.0");
        var pace = CardToSim.ToBowler(Card(CardRole.PaceBowler, 99, "A", BatPosition.None));
        Check(!pace.Spin && pace.PaceMax > 154 && pace.PaceMax < 156 && pace.PaceMin < pace.PaceMax, "99 pace near 155 km/h");
        var spin = CardToSim.ToBowler(Card(CardRole.SpinBowler, 75, "A", BatPosition.None));
        Check(spin.Spin && spin.Turn == 3.0 && spin.Swing == 0, "spinner turns, no swing");
        Check(CardToSim.ToBowler(Card(CardRole.Batter, 80, "A", BatPosition.Middle)) == null, "batters do not bowl");

        Console.WriteLine(failures == 0 ? "All card checks passed." : failures + " card check(s) failed.");
        return failures == 0 ? 0 : 1;
    }
}
