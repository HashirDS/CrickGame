// Turns card attributes into the numbers the match model uses (Crease.Sim).
// Scales are first guesses (docs/GAME_DESIGN.md section 5) and will be tuned in play.
using Crease.Sim;

namespace Crease.Cards
{
    public static class CardToSim
    {
        public static Batter ToBatter(OwnedCard card)
        {
            var s = card.MatchStats;
            return new Batter { Timing = 0.8 + s.Timing / 250.0, Power = 0.8 + s.Power / 250.0 };
        }

        /// <summary>Null for cards that do not bowl.</summary>
        public static Bowler ToBowler(OwnedCard card)
        {
            bool spin = card.Def.BowlsSpin;
            if (!spin && !card.Def.BowlsPace) return null;
            var s = card.MatchStats;
            var b = new Bowler { Spin = spin, ReleaseX = 0.2 };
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
    }
}
