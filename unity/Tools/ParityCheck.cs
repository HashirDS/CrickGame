// Prints the same lines as cricket-demo/tests/parity.js so the two can be compared.
// Not part of the Unity build: it lives outside Assets and is compiled on its own.
using System;
using System.Globalization;
using System.Text;
using Crease.Sim;
using Crease.Data;

public static class ParityCheck
{
    static string F(double v) { string s = v.ToString("F6", CultureInfo.InvariantCulture); return s == "-0.000000" ? "0.000000" : s; }

    public static void Main()
    {
        var sb = new StringBuilder();
        var pace = new Bowler { PaceMin = 132, PaceMax = 146, Swing = 1.2, Turn = 0.5, ReleaseX = -0.6 };
        var spin = new Bowler { PaceMin = 78, PaceMax = 92, Swing = 0.4, Turn = 1.2, Spin = true, ReleaseX = -0.5 };
        var batter = new Batter { Timing = 1.04, Power = 1.02 };
        double[] offsets = { 0.0, 0.03, -0.07, 0.012 };
        double[] bounds = { 65, 60, 72 };

        for (int i = 0; i < 5000; i++)
        {
            Bowler b = i % 3 == 0 ? spin : pace;
            Delivery d = CricketSim.MakeDelivery(CricketSim.BallSeed(777u, i), b);
            sb.Append("D ").Append(i).Append(' ').Append(d.Type).Append(' ').Append(F(d.SpeedKmh)).Append(' ').Append(F(d.Tc)).Append(' ').Append(F(d.Ts))
              .Append(' ').Append(F(d.BounceX)).Append(' ').Append(F(d.Vy1)).Append(' ').Append(CricketSim.SuggestShot(d).ToString().ToLowerInvariant()).Append('\n');
            for (int k = 0; k < 5; k++)
            {
                ShotInput input = k == 4 ? null : new ShotInput { Shot = (Shot)((i + k) % 6), Loft = (i + k) % 2 == 0, TapT = d.Tc - CricketSim.SwingLead + offsets[k] };
                ShotResult r = CricketSim.ResolveShot(d, input, batter, bounds[i % 3], k == 1 ? 1.5 : 1);
                sb.Append("R ").Append(r.Outcome.ToString().ToLowerInvariant()).Append(' ').Append(r.Runs).Append(' ').Append(r.Tier.ToString().ToLowerInvariant())
                  .Append(' ').Append(r.Err.HasValue ? F(r.Err.Value) : "-").Append(' ').Append(r.Unsuited ? 1 : 0);
                if (r.Hit != null)
                {
                    double dist; Vec3 p = CricketSim.HitPos(r.Hit, 1.3, out dist);
                    sb.Append(' ').Append(F(r.Hit.Carry)).Append(' ').Append(F(r.Hit.Total)).Append(' ').Append(r.Hit.StopAt.HasValue ? F(r.Hit.StopAt.Value) : "-")
                      .Append(' ').Append(F(p.X)).Append(' ').Append(F(p.Y)).Append(' ').Append(F(p.Z));
                }
                sb.Append(' ').Append(r.Text).Append('\n');
            }
        }

        for (int s = 1; s <= 400; s++)
        {
            Team bat = MatchData.Teams[s % 4], bowl = MatchData.Teams[(s + 1) % 4];
            Stadium st = MatchData.Stadiums[s % 3];
            var cfg = new InningsConfig { Seed = (uint)(s * 7919), Batters = bat.Batters, Bowlers = bowl.Bowlers, Overs = s % 2 == 0 ? 5 : 10, Pitch = st.Pitch, Boundary = st.Boundary };
            if (s % 5 == 0) cfg.Target = 40;
            InningsResult o = CricketSim.SimulateInnings(cfg);
            sb.Append("I ").Append(s).Append(' ').Append(o.Runs).Append(' ').Append(o.Wkts).Append(' ').Append(o.Balls).Append(' ').Append(o.Fours).Append(' ').Append(o.Sixes).Append('\n');
        }
        Console.Out.Write(sb.ToString());
    }
}
