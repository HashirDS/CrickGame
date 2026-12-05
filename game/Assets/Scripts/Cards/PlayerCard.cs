// Player cards: roles, attributes, Crease Rating (CR), tiers, caps, nets, form.
// Rules: docs/GAME_DESIGN.md. Pure C# (no Unity types) and C# 5 syntax only, so it also
// compiles with the .NET Framework csc used by game/Tools/CardsCheck.cs.
using System;

namespace Crease.Cards
{
    public enum CardRole { Batter, Keeper, PaceBowler, SpinBowler, AllRounder }
    public enum BowlingType { None, Pace, Spin }
    public enum BatPosition { None, Opener, Middle, Finisher }   // None for tailenders
    public enum PitchType { Green, Dusty, Flat }
    public enum Tier { Club, County, Test, Star, Icon }
    public enum NetsFocus { Batting, Bowling, Fielding }

    /// <summary>Attribute values 1-99.</summary>
    public sealed class Attributes
    {
        public int Timing, Power, Technique, Running;      // batting
        public int Pace, Accuracy, Movement, Variation;    // bowling
        public int Fielding, Glovework;                    // fielding, keeping

        public Attributes Clone() { return (Attributes)MemberwiseClone(); }

        /// <summary>Copy with one group of attributes raised by amount, capped at 99.</summary>
        public Attributes Plus(NetsFocus group, int amount)
        {
            var a = Clone();
            switch (group)
            {
                case NetsFocus.Batting:
                    a.Timing = Cap(a.Timing + amount); a.Power = Cap(a.Power + amount);
                    a.Technique = Cap(a.Technique + amount); a.Running = Cap(a.Running + amount);
                    break;
                case NetsFocus.Bowling:
                    a.Pace = Cap(a.Pace + amount); a.Accuracy = Cap(a.Accuracy + amount);
                    a.Movement = Cap(a.Movement + amount); a.Variation = Cap(a.Variation + amount);
                    break;
                default:
                    a.Fielding = Cap(a.Fielding + amount); a.Glovework = Cap(a.Glovework + amount);
                    break;
            }
            return a;
        }

        static int Cap(int v) { return Math.Max(1, Math.Min(99, v)); }
    }

    /// <summary>The fixed definition of a card (the same for everyone who owns it).</summary>
    public sealed class CardDef
    {
        public string Id;             // unique, e.g. "tour1-kestrel-test"
        public string PlayerId;       // Stitches belong to the player, so tour versions share them
        public string Name;           // invented names only
        public string Franchise;      // invented team, used for partnerships
        public CardRole Role;
        public BowlingType Bowling;   // AllRounder: Pace or Spin. Bowlers: set from Role. Others: None
        public BatPosition Position;  // None for tailenders
        public PitchType Likes;
        public string Tour;           // null for base cards
        public Attributes Stats;

        public int BaseCr { get { return Ratings.Cr(this, Stats); } }
        public Tier Tier { get { return Ratings.TierFor(BaseCr); } }

        public bool CanBowl { get { return Role == CardRole.PaceBowler || Role == CardRole.SpinBowler || Role == CardRole.AllRounder; } }
        public bool BowlsPace { get { return Role == CardRole.PaceBowler || (Role == CardRole.AllRounder && Bowling == BowlingType.Pace); } }
        public bool BowlsSpin { get { return Role == CardRole.SpinBowler || (Role == CardRole.AllRounder && Bowling == BowlingType.Spin); } }
    }

    /// <summary>A card in a collection, with its progress.</summary>
    public sealed class OwnedCard
    {
        public CardDef Def;
        public int Caps;               // 0-5
        public int NetsLevel;          // 0-30, never above Caps x 6
        public NetsFocus Focus;
        public int Form;               // -3 to +3
        public int FormIdleMatches;    // matches since last used, for drift back to 0

        public OwnedCard(CardDef def)
        {
            Def = def;
            Focus = def.Role == CardRole.PaceBowler || def.Role == CardRole.SpinBowler ? NetsFocus.Bowling : NetsFocus.Batting;
        }

        /// <summary>Collection value: base CR plus one per cap, max 99. Nets and form do not change it.</summary>
        public int Cr { get { return Math.Min(99, Def.BaseCr + Caps); } }

        public bool HasSignature { get { return Caps >= Ratings.MaxCaps; } }

        /// <summary>Nets bonus to the focus group: +1 per 3 levels, max +10.</summary>
        public int NetsBonus { get { return Math.Min(10, NetsLevel / 3); } }

        /// <summary>Attributes used in a match (Nets bonus applied to the focus group).</summary>
        public Attributes MatchStats { get { return Def.Stats.Plus(Focus, NetsBonus); } }

        /// <summary>The value the match uses: CR from match attributes, caps, form, pitch liking.</summary>
        public int MatchForm(PitchType pitch)
        {
            int v = Ratings.Cr(Def, MatchStats) + Caps + Form + (pitch == Def.Likes ? 2 : 0);
            return Math.Max(1, Math.Min(99, v));
        }

        /// <summary>Update form after a match the card played in.</summary>
        public void RecordBatting(int runs)
        {
            FormIdleMatches = 0;
            if (runs >= 30) Form = Math.Min(3, Form + 1);
            else if (runs < 5) Form = Math.Max(-3, Form - 1);
        }

        public void RecordOver(int wickets, int runsConceded)
        {
            FormIdleMatches = 0;
            if (wickets >= 2) Form = Math.Min(3, Form + 1);
            else if (runsConceded >= 15) Form = Math.Max(-3, Form - 1);
        }

        /// <summary>Call after a squad match the card did not play in. Every 3 such matches form moves 1 toward 0.</summary>
        public void RecordIdle()
        {
            FormIdleMatches++;
            if (FormIdleMatches % 3 == 0 && Form != 0) Form += Form > 0 ? -1 : 1;
        }
    }

    public static class Ratings
    {
        public const int MaxCaps = 5;
        public const int NetsLevelsPerCap = 6;

        public static int Cr(CardDef def, Attributes s)
        {
            double v;
            switch (def.Role)
            {
                case CardRole.Batter: v = 0.9 * BattingScore(s) + 0.1 * s.Fielding; break;
                case CardRole.PaceBowler: v = 0.95 * PaceScore(s) + 0.05 * s.Fielding; break;
                case CardRole.SpinBowler: v = 0.9 * SpinScore(s) + 0.1 * s.Fielding; break;
                case CardRole.Keeper: v = 0.4 * s.Glovework + 0.5 * BattingScore(s) + 0.1 * s.Fielding; break;
                case CardRole.AllRounder:
                    double bowl = def.Bowling == BowlingType.Spin ? SpinScore(s) : PaceScore(s);
                    v = 0.45 * BattingScore(s) + 0.45 * bowl + 0.1 * s.Fielding; break;
                default: throw new ArgumentOutOfRangeException("role");
            }
            return Math.Max(1, Math.Min(99, (int)Math.Round(v, MidpointRounding.AwayFromZero)));
        }

        // Role weights without fielding, scaled back to 100%.
        public static double BattingScore(Attributes s)
        { return (0.30 * s.Timing + 0.30 * s.Technique + 0.25 * s.Power + 0.05 * s.Running) / 0.90; }

        public static double PaceScore(Attributes s)
        { return (0.30 * s.Pace + 0.30 * s.Accuracy + 0.25 * s.Movement + 0.10 * s.Variation) / 0.95; }

        public static double SpinScore(Attributes s)
        { return (0.35 * s.Movement + 0.30 * s.Accuracy + 0.20 * s.Variation + 0.05 * s.Pace) / 0.90; }

        public static Tier TierFor(int baseCr)
        {
            if (baseCr >= 90) return Tier.Icon;
            if (baseCr >= 80) return Tier.Star;
            if (baseCr >= 70) return Tier.Test;
            if (baseCr >= 60) return Tier.County;
            return Tier.Club;
        }

        /// <summary>Club 1 to Icon 5, used in cost formulas.</summary>
        public static int Step(Tier t) { return (int)t + 1; }

        /// <summary>Stitches a duplicate card turns into.</summary>
        public static int DuplicateStitches(Tier t)
        {
            switch (t)
            {
                case Tier.Club: return 5;
                case Tier.County: return 10;
                case Tier.Test: return 20;
                case Tier.Star: return 30;
                default: return 50;
            }
        }

        static readonly int[] CapStitchMultiplier = { 1, 2, 3, 4, 6 };

        /// <summary>Stitches needed for cap number nextCap (1-5).</summary>
        public static int StitchesForCap(Tier t, int nextCap)
        {
            if (nextCap < 1 || nextCap > MaxCaps) throw new ArgumentOutOfRangeException("nextCap");
            return DuplicateStitches(t) * CapStitchMultiplier[nextCap - 1];
        }

        public static int WillowForCap(Tier t, int nextCap) { return 1000 * Step(t) * nextCap; }

        /// <summary>Net Hours and Willow to reach Nets level (1-30).</summary>
        public static int NetHoursForLevel(Tier t, int level) { return 10 * Step(t) * level; }
        public static int WillowForLevel(Tier t, int level) { return 200 * Step(t) * level; }
    }
}
