// Checks for the card rules (game/Assets/Scripts/Cards). Outside Assets, so Unity does not compile it.
// Run from the repo root (see game/README.md). Prints "All card checks passed." or the failures.
using System;
using System.Linq;
using Crease.Cards;

static class CardsCheck
{
    static int failures, checks;

    static void Check(bool ok, string what)
    {
        checks++;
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

    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--list") { List(); return 0; }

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

        // Starter set: 120 invented players, 8 regional teams of 15, exact CR targets, tier mix, valid XIs
        var set = StarterSet.Cards;
        Check(set.Count == 120, "starter set has 120 cards");
        Check(set.Select(c => c.Id).Distinct().Count() == 120 && set.Select(c => c.Name).Distinct().Count() == 120, "starter ids and names unique");
        for (int i = 0; i < set.Count; i++)
            Check(set[i].BaseCr == StarterSet.Specs[i].TargetCr, set[i].Name + " CR " + set[i].BaseCr + " is not target " + StarterSet.Specs[i].TargetCr);
        Check(set.Count(c => c.Tier == Tier.Star) == 8 && set.Count(c => c.Tier == Tier.Test) == 24
            && set.Count(c => c.Tier == Tier.County) == 40 && set.Count(c => c.Tier == Tier.Club) == 48
            && set.Count(c => c.Tier == Tier.Icon) == 0, "starter tier mix 8 Star, 24 Test, 40 County, 48 Club");
        Check(StarterSet.Franchises.Length == 8, "8 regional teams");
        foreach (var fr in StarterSet.Franchises)
            Check(StarterSet.ForFranchise(fr).Select(x => x.Tier).Distinct().Count() == 4, fr + " has Club, County, Test and Star cards");
        Check(set.All(c => c.Stats.Timing >= 1 && c.Stats.Timing <= 99 && c.Stats.Pace >= 1 && c.Stats.Pace <= 99), "attributes in range");
        Check(set.Where(c => c.Role == CardRole.Batter).All(c => Math.Abs(c.Stats.Timing - c.BaseCr) <= 12)
            && set.Where(c => c.Role == CardRole.PaceBowler).All(c => c.Stats.Timing < c.Stats.Pace), "profiles look like their role");
        Check(StarterSet.Make(StarterSet.Specs[0]).Stats.Power == set[0].Stats.Power, "starter cards are the same every build");
        foreach (var fr in StarterSet.Franchises)
        {
            var team = StarterSet.ForFranchise(fr);
            Check(team.Count == 15, fr + " has 15 cards");
            var sq = StarterSet.DefaultXi(fr);
            Check(sq.IsValid && sq.Reserves.All(r => r != null), fr + " default XI is valid with 4 reserves");
            Check(sq.XiRating >= 60 && sq.XiRating <= 75, fr + " XI Rating " + sq.XiRating + " is in the starter range 60-75");
            Check(sq.BalancedAttack, fr + " default XI has a balanced attack");
        }

        // Squad screen support: swaps, and turning an XI into the match team
        var pun = StarterSet.DefaultXi(StarterSet.Punjab);
        var first = pun.Starters[0]; var res0 = pun.Reserves[0];
        pun.Swap(true, 0, true, 1);
        Check(pun.Starters[1] == first, "swapping two starters changes the batting order");
        pun.Swap(true, 1, false, 0);
        Check(pun.Starters[1] == res0 && pun.Reserves[0] == first, "swapping a starter and a reserve");
        pun = StarterSet.DefaultXi(StarterSet.Punjab);
        var mt = CardTeams.ToMatchTeam(pun, StarterSet.Punjab, PitchType.Green);
        Check(mt.Players.Length == 11 && mt.Batters.Length == 11 && mt.Short == "PUN", "match team has 11 players in order");
        Check(mt.Players[0].Name == pun.Starters[0].Def.Name && mt.Players[10].Name == pun.Starters[10].Def.Name, "match team keeps the batting order");
        Check(mt.Players.Count(x => x.Role == Crease.Data.Role.Keeper) == 1 && mt.Players[5].Role == Crease.Data.Role.Keeper, "slot 6 keeps wicket");
        Check(mt.Bowlers.Length == 5 && mt.Players.Count(x => x.Role == Crease.Data.Role.Bowler) == 5, "5 bowlers for Crease 5s");
        Check(mt.Players.Where(x => x.Role == Crease.Data.Role.Bowler).All(x => x.Bowling != null && x.Style != ""), "every bowler has a bowling model and style");
        var lover = pun.Starters[0];
        var otherPitch = lover.Def.Likes == PitchType.Flat ? PitchType.Green : PitchType.Flat;
        Check(CardToSim.ToBatter(lover, lover.Def.Likes).Timing > CardToSim.ToBatter(lover, otherPitch).Timing, "liked pitch makes the card play better");
        Check(CardTeams.PitchOf(Crease.Data.MatchData.Stadiums[0]) == PitchType.Flat && CardTeams.PitchOf(Crease.Data.MatchData.Stadiums[1]) == PitchType.Green
            && CardTeams.PitchOf(Crease.Data.MatchData.Stadiums[2]) == PitchType.Dusty, "grounds map to flat, green, dusty");
        foreach (var fr in StarterSet.Franchises)
            Check(CardTeams.ShortName(fr).Length == 3 && CardTeams.KitFor(fr).Shirt.StartsWith("#"), fr + " has a short name and kit");

        // Rewards and saved profile
        var ms = new MatchSummary { Region = StarterSet.Kashmir };
        ms.AddBall("A", 4, false); ms.AddBall("A", 0, true); ms.AddBall("B", 6, false); ms.AddBall("B", 1, false);
        Check(ms.Batters.Count == 2 && ms.Batters[0].Runs == 4 && ms.Batters[0].Out && ms.Batters[1].Runs == 7 && ms.Batters[1].Balls == 2, "innings split by batter");
        ms.Runs = 40; ms.Fours = 3; ms.Sixes = 2; ms.Perfect = 4;
        var rw = Rewards.For(ms);
        Check(rw.Willow == 150 + 200 + 30 + 40 && rw.NetHours == 18 && rw.TourMiles == 90, "reward formula");

        var prof = Profile.New();
        Check(prof.Collection.Cards.Count() == 120 && prof.Region == StarterSet.Kashmir, "new profile owns the starter set");
        var kxi = StarterSet.DefaultXi(prof.Team(StarterSet.Kashmir));
        var opener = kxi.Starters[0]; var duck = kxi.Starters[1]; var reserve = kxi.Reserves[0];
        reserve.Form = 1; reserve.FormIdleMatches = 2;
        var sum = new MatchSummary { Region = StarterSet.Kashmir, Runs = 33 };
        sum.AddBall(opener.Def.Name, 31, false); sum.AddBall(opener.Def.Name, 0, true); sum.AddBall(duck.Def.Name, 2, true);
        var got = prof.ApplyMatch(sum, kxi);
        Check(opener.Form == 1 && duck.Form == -1 && got.FormUp.Contains(opener.Def.Name) && got.FormDown.Contains(duck.Def.Name), "form follows the innings");
        Check(reserve.Form == 0, "reserve form drifts back after 3 idle matches");
        Check(prof.Wallet.Get(Currency.Willow) == got.Willow && prof.Matches == 1, "rewards added to the wallet");
        Check(StarterSet.DefaultXi(prof.Team(StarterSet.Kashmir)).Starters.Contains(opener), "XI is built from the owned cards, form kept");

        prof.Region = StarterSet.Sindh;
        opener.Caps = 2; opener.NetsLevel = 7; opener.Focus = NetsFocus.Fielding;
        prof.Wallet.AddStitches(opener.Def.PlayerId, 13);
        var text = prof.Save();
        var back = Profile.Load(text);
        var ob = back.Collection.Find(opener.Def.Id);
        Check(back.Region == StarterSet.Sindh && back.Matches == 1 && back.Wallet.Get(Currency.Willow) == got.Willow
            && back.Wallet.Get(Currency.NetHours) == got.NetHours, "save keeps region, matches, wallet");
        Check(ob.Caps == 2 && ob.NetsLevel == 7 && ob.Focus == NetsFocus.Fielding && ob.Form == 1
            && back.Wallet.Stitches(opener.Def.PlayerId) == 13, "save keeps card progress and stitches");
        Check(back.Save() == text, "save, load, save gives the same text");
        Check(Profile.Load("").Collection.Cards.Count() == 120 && Profile.Load("junk").Matches == 0, "missing or foreign save gives a new profile");
        var bad = Profile.Load(Profile.Version + "\nmatches\tx\ncard\tnope\t1\nwallet\tWillow\t-5\ncard\t" + opener.Def.Id + "\t9\t99\tBatting\t7\t0\n");
        var ob2 = bad.Collection.Find(opener.Def.Id);
        Check(bad.Matches == 0 && bad.Wallet.Get(Currency.Willow) == 0 && ob2.Caps == 5 && ob2.NetsLevel == 30 && ob2.Form == 3, "damaged save lines are skipped or clamped");

        Console.WriteLine(failures == 0 ? "All " + checks + " card checks passed." : failures + " card check(s) failed.");
        return failures == 0 ? 0 : 1;
    }

    static void List()
    {
        foreach (var f in StarterSet.Franchises)
        {
            var sq = StarterSet.DefaultXi(f);
            Console.WriteLine();
            Console.WriteLine(f + "  (default XI Rating " + sq.XiRating + ")");
            foreach (var c in StarterSet.ForFranchise(f))
            {
                var a = c.Stats;
                Console.WriteLine(string.Format("  {0,-18} {1,-11} {2,-9} {3,-6} CR {4,2} {5,-7} bat {6,2}/{7,2}/{8,2}  bowl {9,2}/{10,2}/{11,2}/{12,2}  fld {13,2} glv {14,2}",
                    c.Name, c.Role, c.Position, c.Likes, c.BaseCr, c.Tier, a.Timing, a.Technique, a.Power,
                    a.Pace, a.Accuracy, a.Movement, a.Variation, a.Fielding, a.Glovework));
            }
        }
    }
}
