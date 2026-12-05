// The XI: batting order slots, role and position penalties, partnerships, balanced attack,
// XI Rating, and the match format (Crease 5s). Rules: docs/GAME_DESIGN.md sections 0 and 3.
using System;
using System.Linq;

namespace Crease.Cards
{
    public enum SlotType { Batting, Keeper, AllRounder, Bowling }

    public sealed class MatchFormat
    {
        public int OversPerInnings = 5;
        public int Wickets = 10;

        /// <summary>One fifth of the overs, at least 1. Crease 5s: 1 over per bowler.</summary>
        public int MaxOversPerBowler { get { return Math.Max(1, OversPerInnings / 5); } }

        /// <summary>Bowlers an XI needs to bowl every over.</summary>
        public int BowlersNeeded { get { return (OversPerInnings + MaxOversPerBowler - 1) / MaxOversPerBowler; } }

        public static readonly MatchFormat Crease5s = new MatchFormat();
    }

    public sealed class Squad
    {
        /// <summary>The 11 starting slots in batting order.</summary>
        public static readonly SlotType[] Slots =
        {
            SlotType.Batting, SlotType.Batting, SlotType.Batting, SlotType.Batting, SlotType.Batting,
            SlotType.Keeper, SlotType.AllRounder,
            SlotType.Bowling, SlotType.Bowling, SlotType.Bowling, SlotType.Bowling
        };

        public const int ReserveCount = 4;

        public readonly OwnedCard[] Starters = new OwnedCard[11];
        public readonly OwnedCard[] Reserves = new OwnedCard[ReserveCount];
        public MatchFormat Format = MatchFormat.Crease5s;

        /// <summary>Swap two places. Each place is a starter slot (0-10) or a reserve (0-3).
        /// Swapping two starters changes the batting order.</summary>
        public void Swap(bool aStarter, int a, bool bStarter, int b)
        {
            var arrA = aStarter ? Starters : Reserves;
            var arrB = bStarter ? Starters : Reserves;
            var t = arrA[a]; arrA[a] = arrB[b]; arrB[b] = t;
        }

        /// <summary>CR lost for a role in a slot.</summary>
        public static int RolePenalty(CardRole role, SlotType slot)
        {
            switch (slot)
            {
                case SlotType.Keeper: return role == CardRole.Keeper ? 0 : 12;
                case SlotType.AllRounder: return role == CardRole.AllRounder ? 0 : 4;
                case SlotType.Batting:
                    return role == CardRole.PaceBowler || role == CardRole.SpinBowler ? 8 : 0;
                case SlotType.Bowling:
                    return role == CardRole.Batter || role == CardRole.Keeper ? 8 : 0;
                default: throw new ArgumentOutOfRangeException("slot");
            }
        }

        /// <summary>Natural batting position of a slot index (0-based). Slots 8-11 are the tail.</summary>
        public static BatPosition PositionOf(int slot)
        {
            if (slot <= 1) return BatPosition.Opener;
            if (slot <= 3) return BatPosition.Middle;
            if (slot <= 6) return BatPosition.Finisher;
            return BatPosition.None;
        }

        /// <summary>CR lost for batting outside the card's natural position (only in slots 1-7).</summary>
        public static int PositionPenalty(BatPosition natural, int slot)
        {
            BatPosition here = PositionOf(slot);
            if (here == BatPosition.None || natural == BatPosition.None) return 0;
            return natural == here ? 0 : 3;
        }

        public int SlotValue(int slot)
        {
            var c = Starters[slot];
            if (c == null) return 0;
            int v = c.Cr - RolePenalty(c.Def.Role, Slots[slot]) - PositionPenalty(c.Def.Position, slot);
            return Math.Max(1, v);
        }

        public int BowlingOptions { get { return Starters.Count(c => c != null && c.Def.CanBowl); } }

        /// <summary>Full XI, 11 different players, enough bowlers for the over limit.</summary>
        public bool IsValid
        {
            get
            {
                if (Starters.Any(c => c == null)) return false;
                if (Starters.Select(c => c.Def.PlayerId).Distinct().Count() != 11) return false;
                return BowlingOptions >= Format.BowlersNeeded;
            }
        }

        /// <summary>Neighbours in slots 1-7 from the same franchise.</summary>
        public int Partnerships
        {
            get
            {
                int n = 0;
                for (int i = 0; i < 6; i++)
                {
                    var a = Starters[i]; var b = Starters[i + 1];
                    if (a != null && b != null && a.Def.Franchise == b.Def.Franchise) n++;
                }
                return n;
            }
        }

        public bool BalancedAttack
        {
            get
            {
                var xi = Starters.Where(c => c != null).ToList();
                return xi.Count(c => c.Def.BowlsPace) >= 2 && xi.Count(c => c.Def.BowlsSpin) >= 1;
            }
        }

        public int Bonus
        {
            get
            {
                int p = Partnerships;
                return (p >= 4 ? 2 : p >= 2 ? 1 : 0) + (BalancedAttack ? 1 : 0);
            }
        }

        /// <summary>Rounded average slot value + bonus, max 99. 0 if the XI is not valid.</summary>
        public int XiRating
        {
            get
            {
                if (!IsValid) return 0;
                double sum = 0;
                for (int i = 0; i < 11; i++) sum += SlotValue(i);
                return Math.Min(99, (int)Math.Round(sum / 11, MidpointRounding.AwayFromZero) + Bonus);
            }
        }
    }
}
