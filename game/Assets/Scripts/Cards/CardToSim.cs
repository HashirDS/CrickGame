// Turns card attributes into the numbers the match model uses (Crease.Sim).
// Scales are first guesses (docs/GAME_DESIGN.md section 5) and will be tuned in play.
// Form and pitch liking (Match Form) are added to the attributes of the card's own role.
using Crease.Sim;

namespace Crease.Cards
{
    public static class CardToSim
    {
        /// <summary>Match attributes: Nets bonus, plus form and pitch liking on batting and bowling.</summary>
        public static Attributes PlayStats(OwnedCard card, PitchType pitch)
        {
            int extra = card.Form + (pitch == card.Def.Likes ? 2 : 0);
            var s = card.MatchStats;
            if (extra != 0) s = s.Plus(NetsFocus.Batting, extra).Plus(NetsFocus.Bowling, extra);
            return s;
        }

        public static Batter ToBatter(OwnedCard card) { return ToBatter(card, (PitchType)(-1)); }

        public static Batter ToBatter(OwnedCard card, PitchType pitch)
        {
            var s = PlayStats(card, pitch);
            return new Batter { Timing = 0.8 + s.Timing / 250.0, Power = 0.8 + s.Power / 250.0 };
        }

        public static Bowler ToBowler(OwnedCard card) { return ToBowler(card, (PitchType)(-1)); }

        /// <summary>Null for cards that do not bowl.</summary>
        public static Bowler ToBowler(OwnedCard card, PitchType pitch)
        {
            bool spin = card.Def.BowlsSpin;
            if (!spin && !card.Def.BowlsPace) return null;
            var s = PlayStats(card, pitch);
            var b = new Bowler { Spin = spin, ReleaseX = spin ? -0.5 : -0.6 };
            if (spin)
            {
                b.PaceMax = 70 + s.Pace * 0.25;
                b.Turn = s.Movement / 25.0;
            }
            else
            {
                b.PaceMax = 110 + s.Pace * 0.45;
                b.Swing = s.Movement / 25.0;
            }
            b.PaceMin = b.PaceMax - 8;
            return b;
        }

        /// <summary>Label shown on the bowler card: Spin, Fast, Swing or Fast-medium.</summary>
        public static string StyleName(OwnedCard card)
        {
            if (card.Def.BowlsSpin) return "Spin";
            if (!card.Def.BowlsPace) return "";
            var s = card.Def.Stats;
            if (s.Pace >= s.Movement + 4) return "Fast";
            if (s.Movement >= s.Pace + 4) return "Swing";
            return "Fast-medium";
        }
    }
}
