// Edit-mode tests for the match model. The expected numbers come from the browser
// version (cricket-demo/tests/parity.js), so a pass means Unity agrees with it.
using NUnit.Framework;
using Crease.Sim;
using Crease.Data;

namespace Crease.Tests
{
    public class CricketSimTests
    {
        [Test]
        public void SeedsMatchBrowserVersion()
        {
            Assert.AreEqual(1442378263u, CricketSim.BallSeed(777u, 0));
            Assert.AreEqual(2431041286u, CricketSim.BallSeed(777u, 1));
            Assert.AreEqual(845394894u, CricketSim.BallSeed(123456789u, 41));
        }

        [Test]
        public void RandomSequenceMatchesBrowserVersion()
        {
            var r = new Rng(42u);
            Assert.AreEqual(0.601103751920, r.Next(), 1e-11);
            Assert.AreEqual(0.448290558998, r.Next(), 1e-11);
            Assert.AreEqual(0.852465793490, r.Next(), 1e-11);
        }

        [Test]
        public void FirstDeliveryMatchesBrowserVersion()
        {
            var spin = new Bowler { PaceMin = 78, PaceMax = 92, Swing = 0.4, Turn = 1.2, Spin = true, ReleaseX = -0.5 };
            Delivery d = CricketSim.MakeDelivery(CricketSim.BallSeed(777u, 0), spin);
            Assert.AreEqual("good length", d.Type);
            Assert.AreEqual(88.701510, d.SpeedKmh, 1e-5);
            Assert.AreEqual(0.738249, d.Tc, 1e-5);
            Assert.AreEqual(-0.095078, d.BounceX, 1e-5);
            Assert.AreEqual(Shot.Cover, CricketSim.SuggestShot(d));

            var batter = new Batter { Timing = 1.04, Power = 1.02 };
            ShotResult res = CricketSim.ResolveShot(d, new ShotInput { Shot = Shot.Straight, Loft = true, TapT = d.Tc - CricketSim.SwingLead }, batter);
            Assert.AreEqual(Outcome.Runs, res.Outcome);
            Assert.AreEqual(6, res.Runs);
            Assert.AreEqual(Tier.Perfect, res.Tier);
            Assert.AreEqual(89.081404, res.Hit.Carry, 1e-5);
        }

        // s, runs, wickets, balls, fours, sixes: lines from the browser version's parity output.
        [TestCase(1, 108, 9, 60, 5, 3)]
        [TestCase(2, 74, 2, 30, 5, 3)]
        [TestCase(3, 80, 10, 49, 9, 1)]
        [TestCase(5, 40, 3, 20, 5, 0)]
        [TestCase(10, 40, 3, 17, 4, 2)]
        [TestCase(77, 56, 10, 39, 4, 0)]
        [TestCase(400, 41, 5, 19, 5, 1)]
        public void AiInningsMatchesBrowserVersion(int s, int runs, int wkts, int balls, int fours, int sixes)
        {
            Team bat = MatchData.Teams[s % 4], bowl = MatchData.Teams[(s + 1) % 4];
            Stadium st = MatchData.Stadiums[s % 3];
            var cfg = new InningsConfig { Seed = (uint)(s * 7919), Batters = bat.Batters, Bowlers = bowl.Bowlers, Overs = s % 2 == 0 ? 5 : 10, Pitch = st.Pitch, Boundary = st.Boundary };
            if (s % 5 == 0) cfg.Target = 40;
            InningsResult o = CricketSim.SimulateInnings(cfg);
            Assert.AreEqual(runs, o.Runs, "runs");
            Assert.AreEqual(wkts, o.Wkts, "wickets");
            Assert.AreEqual(balls, o.Balls, "balls");
            Assert.AreEqual(fours, o.Fours, "fours");
            Assert.AreEqual(sixes, o.Sixes, "sixes");
        }

        [Test]
        public void SameSeedAndInputGiveSameResult()
        {
            Bowler b = MatchData.Teams[0].Bowlers[0];
            Batter bat = MatchData.Teams[1].Batters[0];
            for (int i = 0; i < 500; i++)
            {
                uint seed = CricketSim.BallSeed(99u, i);
                Delivery d1 = CricketSim.MakeDelivery(seed, b), d2 = CricketSim.MakeDelivery(seed, b);
                var input = new ShotInput { Shot = (Shot)(i % 6), Loft = i % 2 == 0, TapT = d1.Tc - CricketSim.SwingLead + 0.02 };
                ShotResult r1 = CricketSim.ResolveShot(d1, input, bat), r2 = CricketSim.ResolveShot(d2, input, bat);
                Assert.AreEqual(r1.Outcome, r2.Outcome);
                Assert.AreEqual(r1.Runs, r2.Runs);
                Assert.AreEqual(r1.Text, r2.Text);
            }
        }

        [Test]
        public void EveryDeliveryIsPhysicallySensible()
        {
            foreach (Team team in MatchData.Teams)
            foreach (Bowler b in team.Bowlers)
            for (int i = 0; i < 2000; i++)
            {
                Delivery d = CricketSim.MakeDelivery(CricketSim.BallSeed(5u, i), b);
                Assert.Less(d.Zb, CricketSim.ContactZ, "ball must bounce before the bat");
                Assert.Greater(d.Tc, d.Tb);
                Assert.Greater(d.Ts, d.Tc);
                Vec3 c = CricketSim.BallPos(d, d.Tc);
                Assert.That(c.Y, Is.InRange(0.0, 2.2), "contact height");
                Assert.Less(System.Math.Abs(c.X), 1.5, "ball too wide");
            }
        }
    }
}
