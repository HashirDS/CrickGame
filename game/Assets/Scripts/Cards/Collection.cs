// A player's wallet and card collection: currencies, new cards, caps, nets.
// Local rules model. Once online play exists the server repeats these checks.
using System;
using System.Collections.Generic;

namespace Crease.Cards
{
    /// <summary>Currencies (docs/GAME_DESIGN.md section 4). Stitches are per player and kept separately.
    /// Bails are per event; the event id is added when events are built.</summary>
    public enum Currency { Willow, Cherries, GoldenStitches, TourMiles, NetHours, Bails }

    public sealed class Wallet
    {
        readonly Dictionary<Currency, long> amounts = new Dictionary<Currency, long>();
        readonly Dictionary<string, int> stitches = new Dictionary<string, int>();

        public long Get(Currency c) { long v; return amounts.TryGetValue(c, out v) ? v : 0; }

        public void Add(Currency c, long amount)
        {
            if (amount < 0) throw new ArgumentException("use Spend for negative amounts");
            amounts[c] = Get(c) + amount;
        }

        public bool CanSpend(Currency c, long amount) { return amount >= 0 && Get(c) >= amount; }

        /// <summary>Spends, or returns false and changes nothing if there is not enough.</summary>
        public bool Spend(Currency c, long amount)
        {
            if (!CanSpend(c, amount)) return false;
            amounts[c] = Get(c) - amount;
            return true;
        }

        public int Stitches(string playerId) { int v; return stitches.TryGetValue(playerId, out v) ? v : 0; }

        public void AddStitches(string playerId, int amount)
        {
            if (amount < 0) throw new ArgumentException("negative stitches");
            stitches[playerId] = Stitches(playerId) + amount;
        }

        public bool SpendStitches(string playerId, int amount)
        {
            if (amount < 0 || Stitches(playerId) < amount) return false;
            stitches[playerId] = Stitches(playerId) - amount;
            return true;
        }

        /// <summary>Turn Golden Stitches into one player's Stitches, 1 for 1.</summary>
        public bool ConvertGolden(string playerId, int amount)
        {
            if (!Spend(Currency.GoldenStitches, amount)) return false;
            AddStitches(playerId, amount);
            return true;
        }
    }

    public enum UpgradeResult { Done, MaxReached, NotEnoughStitches, NotEnoughWillow, NotEnoughNetHours, NeedsCap }

    public sealed class Collection
    {
        public readonly Wallet Wallet = new Wallet();
        readonly Dictionary<string, OwnedCard> cards = new Dictionary<string, OwnedCard>();

        public IEnumerable<OwnedCard> Cards { get { return cards.Values; } }
        public OwnedCard Find(string cardId) { OwnedCard c; return cards.TryGetValue(cardId, out c) ? c : null; }

        /// <summary>Adds a card. A duplicate becomes that player's Stitches. Returns true if the card was new.</summary>
        public bool Receive(CardDef def)
        {
            if (cards.ContainsKey(def.Id))
            {
                Wallet.AddStitches(def.PlayerId, Ratings.DuplicateStitches(def.Tier));
                return false;
            }
            cards[def.Id] = new OwnedCard(def);
            return true;
        }

        public UpgradeResult AwardCap(OwnedCard card)
        {
            if (card.Caps >= Ratings.MaxCaps) return UpgradeResult.MaxReached;
            int next = card.Caps + 1;
            Tier t = card.Def.Tier;
            int st = Ratings.StitchesForCap(t, next);
            int willow = Ratings.WillowForCap(t, next);
            if (Wallet.Stitches(card.Def.PlayerId) < st) return UpgradeResult.NotEnoughStitches;
            if (!Wallet.CanSpend(Currency.Willow, willow)) return UpgradeResult.NotEnoughWillow;
            Wallet.SpendStitches(card.Def.PlayerId, st);
            Wallet.Spend(Currency.Willow, willow);
            card.Caps = next;
            return UpgradeResult.Done;
        }

        public UpgradeResult Nets(OwnedCard card)
        {
            int next = card.NetsLevel + 1;
            if (next > Ratings.MaxCaps * Ratings.NetsLevelsPerCap) return UpgradeResult.MaxReached;
            if (next > card.Caps * Ratings.NetsLevelsPerCap) return UpgradeResult.NeedsCap;
            Tier t = card.Def.Tier;
            int hours = Ratings.NetHoursForLevel(t, next);
            int willow = Ratings.WillowForLevel(t, next);
            if (!Wallet.CanSpend(Currency.NetHours, hours)) return UpgradeResult.NotEnoughNetHours;
            if (!Wallet.CanSpend(Currency.Willow, willow)) return UpgradeResult.NotEnoughWillow;
            Wallet.Spend(Currency.NetHours, hours);
            Wallet.Spend(Currency.Willow, willow);
            card.NetsLevel = next;
            return UpgradeResult.Done;
        }
    }
}
