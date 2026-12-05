// The player's saved progress (wallet and every owned card's caps, nets, form) and the rewards for a match.
// Rules: docs/GAME_DESIGN.md section 4 and "Match rewards". Pure C# so CardsCheck can test it;
// the Unity side only reads and writes the save text to a file.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Crease.Cards
{
    public sealed class BatterInnings
    {
        public string Name;
        public int Runs, Balls;
        public bool Out;
    }

    /// <summary>What happened in one innings, as the match reports it.</summary>
    public sealed class MatchSummary
    {
        public string Region;
        public int Runs, Wickets, Balls, Fours, Sixes, Perfect;
        public readonly List<BatterInnings> Batters = new List<BatterInnings>();

        /// <summary>Adds one ball to the batter who faced it (a new entry when the batter changes).</summary>
        public void AddBall(string batter, int runs, bool wicket)
        {
            var b = Batters.Count > 0 && Batters[Batters.Count - 1].Name == batter && !Batters[Batters.Count - 1].Out
                ? Batters[Batters.Count - 1] : null;
            if (b == null) { b = new BatterInnings { Name = batter }; Batters.Add(b); }
            b.Runs += runs; b.Balls++;
            if (wicket) b.Out = true;
        }
    }

    public sealed class Reward
    {
        public long Willow, NetHours, TourMiles;
        public readonly List<string> FormUp = new List<string>();
        public readonly List<string> FormDown = new List<string>();
    }

    public static class Rewards
    {
        /// <summary>Willow 150 + 5 a run + 10 a four + 20 a six. Net Hours 10 + 2 a perfect shot. Tour Miles 50 + 1 a run.</summary>
        public static Reward For(MatchSummary s)
        {
            return new Reward
            {
                Willow = 150 + 5 * s.Runs + 10 * s.Fours + 20 * s.Sixes,
                NetHours = 10 + 2 * s.Perfect,
                TourMiles = 50 + s.Runs,
            };
        }
    }

    public sealed class Profile
    {
        public const string Version = "crease-profile 1";

        public readonly Collection Collection = new Collection();
        public string Region;
        public int Matches;

        public Wallet Wallet { get { return Collection.Wallet; } }

        /// <summary>A new profile owns the whole starter set.</summary>
        public static Profile New()
        {
            var p = new Profile { Region = StarterSet.Franchises[0] };
            foreach (var d in StarterSet.Cards) p.Collection.Receive(d);
            return p;
        }

        public List<OwnedCard> Team(string region)
        {
            return Collection.Cards.Where(c => c.Def.Franchise == region).ToList();
        }

        /// <summary>Adds the match rewards, updates form for the XI's batters, and lets the reserves' form
        /// drift back. Returns what was given, for the results panel.</summary>
        public Reward ApplyMatch(MatchSummary s, Squad xi)
        {
            var r = Rewards.For(s);
            Wallet.Add(Currency.Willow, r.Willow);
            Wallet.Add(Currency.NetHours, r.NetHours);
            Wallet.Add(Currency.TourMiles, r.TourMiles);
            Matches++;

            foreach (var bi in s.Batters)
            {
                var c = xi.Starters.FirstOrDefault(x => x != null && x.Def.Name == bi.Name);
                if (c == null) continue;
                int before = c.Form;
                c.RecordBatting(bi.Runs);
                if (c.Form > before) r.FormUp.Add(c.Def.Name);
                else if (c.Form < before) r.FormDown.Add(c.Def.Name);
            }
            foreach (var c in xi.Reserves) if (c != null) c.RecordIdle();
            return r;
        }

        // ---------- saving ----------

        public string Save()
        {
            var sb = new StringBuilder();
            sb.Append(Version).Append('\n');
            sb.Append("region\t").Append(Region).Append('\n');
            sb.Append("matches\t").Append(Matches.ToString(CultureInfo.InvariantCulture)).Append('\n');
            foreach (Currency c in Enum.GetValues(typeof(Currency)))
                sb.Append("wallet\t").Append(c).Append('\t').Append(Wallet.Get(c).ToString(CultureInfo.InvariantCulture)).Append('\n');
            foreach (var c in Collection.Cards.OrderBy(x => x.Def.Id, StringComparer.Ordinal))
            {
                sb.Append("card\t").Append(c.Def.Id).Append('\t').Append(c.Caps).Append('\t').Append(c.NetsLevel)
                  .Append('\t').Append(c.Focus).Append('\t').Append(c.Form).Append('\t').Append(c.FormIdleMatches).Append('\n');
                int st = Wallet.Stitches(c.Def.PlayerId);
                if (st > 0) sb.Append("stitches\t").Append(c.Def.PlayerId).Append('\t').Append(st).Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>Reads a save. Anything unreadable or unknown is skipped, so an old or damaged save
        /// still loads what it can; a missing or foreign file gives a new profile.</summary>
        public static Profile Load(string text)
        {
            var p = New();
            if (string.IsNullOrEmpty(text) || !text.StartsWith(Version)) return p;
            var seenStitches = new HashSet<string>();
            foreach (var raw in text.Split('\n'))
            {
                var f = raw.TrimEnd('\r').Split('\t');
                try
                {
                    switch (f[0])
                    {
                        case "region":
                            if (StarterSet.Franchises.Contains(f[1])) p.Region = f[1];
                            break;
                        case "matches": p.Matches = Math.Max(0, int.Parse(f[1], CultureInfo.InvariantCulture)); break;
                        case "wallet":
                            Currency cur;
                            long v = long.Parse(f[2], CultureInfo.InvariantCulture);
                            if (Enum.TryParse(f[1], out cur) && v > 0) p.Wallet.Add(cur, v);
                            break;
                        case "card":
                            var c = p.Collection.Find(f[1]);
                            if (c == null) break;
                            c.Caps = Clamp(int.Parse(f[2], CultureInfo.InvariantCulture), 0, Ratings.MaxCaps);
                            c.NetsLevel = Clamp(int.Parse(f[3], CultureInfo.InvariantCulture), 0, c.Caps * Ratings.NetsLevelsPerCap);
                            NetsFocus focus;
                            if (Enum.TryParse(f[4], out focus)) c.Focus = focus;
                            c.Form = Clamp(int.Parse(f[5], CultureInfo.InvariantCulture), -3, 3);
                            c.FormIdleMatches = Math.Max(0, int.Parse(f[6], CultureInfo.InvariantCulture));
                            break;
                        case "stitches":
                            int n = int.Parse(f[2], CultureInfo.InvariantCulture);
                            if (n > 0 && seenStitches.Add(f[1])) p.Wallet.AddStitches(f[1], n);
                            break;
                    }
                }
                catch (FormatException) { }
                catch (OverflowException) { }
                catch (IndexOutOfRangeException) { }
            }
            return p;
        }

        static int Clamp(int v, int lo, int hi) { return Math.Max(lo, Math.Min(hi, v)); }
    }
}
