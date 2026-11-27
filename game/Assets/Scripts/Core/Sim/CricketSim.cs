// Match simulation: pure C#, no UnityEngine, no clock, no System.Random.
// Given the same seed and the same player input it always returns the same result,
// so the game client and a server can run this exact file and agree on every ball.
// Ported line for line from cricket-demo/sim.js; Tools/ParityCheck.cs proves they match.
// Units: metres, seconds. x = across the pitch (+x is the off side for a right-hander),
// y = up, z = along the pitch from the bowler's release point (0) to the batter's stumps.
using System;

namespace Crease.Sim
{
    public enum Shot { Straight, Cover, Cut, Flick, Pull, Defend }
    public enum Outcome { Dot, Runs, Bowled, Caught }
    public enum Tier { Perfect, Good, Mistimed, Miss, Edge }

    public struct Vec3
    {
        public double X, Y, Z;
        public Vec3(double x, double y, double z) { X = x; Y = y; Z = z; }
    }

    public sealed class Bowler
    {
        public double PaceMin, PaceMax;   // km/h
        public double Swing;              // sideways acceleration in the air, m/s^2
        public double Turn;               // sideways speed change off the pitch, m/s
        public bool Spin;
        public double ReleaseX;
    }

    public sealed class Batter
    {
        public double Timing = 1;   // above 1 widens the timing windows
        public double Power = 1;
    }

    public sealed class Pitch
    {
        public double Swing = 1, Turn = 1;
    }

    public sealed class Delivery
    {
        public uint Seed;
        public string Type;
        public double SpeedKmh, Length, Line, Swing, Deviation;
        public double X0, H, Vx0, Vy0, Vz0, Zb, Tb, BounceX, Vx1, Vy1, Vz1;
        public double Tc;   // time the ball reaches the bat
        public double Ts;   // time the ball reaches the stumps
    }

    public sealed class ShotInput
    {
        public Shot Shot;
        public bool Loft;
        public double TapT;   // seconds since release
    }

    public sealed class Hit
    {
        public Vec3 Origin;
        public double Phi, V, El, Vh, Vv, T, Carry, Total;
        public double? StopAt;
    }

    public sealed class ShotResult
    {
        public Outcome Outcome;
        public int Runs;
        public Tier Tier;
        public double? Err;      // negative = early, positive = late; null = no shot
        public bool Unsuited;
        public Hit Hit;
        public string Text;
        public bool IsWicket { get { return Outcome == Outcome.Bowled || Outcome == Outcome.Caught; } }
    }

    public sealed class InningsConfig
    {
        public uint Seed;
        public Batter[] Batters;
        public Bowler[] Bowlers;
        public int Overs;
        public Pitch Pitch = new Pitch();
        public double Boundary = CricketSim.DefaultBoundary;
        public int? Target;
    }

    public sealed class InningsResult
    {
        public int Runs, Wkts, Balls, Fours, Sixes;
    }

    // mulberry32: small seeded generator. Same sequence as the JavaScript version.
    public sealed class Rng
    {
        private uint a;
        public Rng(uint seed) { a = seed; }
        public double Next()
        {
            unchecked
            {
                a += 0x6D2B79F5u;
                uint t = a;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
    }

    public static class CricketSim
    {
        public const double G = 9.81;
        public const double StumpsZ = 18.9;      // batter's stumps, measured from the release point
        public const double ContactZ = 17.5;     // plane where bat meets ball
        public const double ReleaseH = 2.1;
        public const double StumpH = 0.71;
        public const double StumpHalfW = 0.115;
        public const double BallR = 0.036;
        public const double DefaultBoundary = 65;
        public const double SwingLead = 0.10;    // seconds from pressing a shot to the bat reaching the ball
        public const double WindowPerfect = 0.022, WindowGood = 0.05, WindowEdge = 0.085;
        public const double RollDecel = 2.6;     // outfield friction, m/s^2
        public const double RollKeep = 0.6;      // share of horizontal speed kept after landing
        public const double AiSpread = 3.4;      // higher = AI times the ball worse

        private sealed class ShotSpec
        {
            public double Phi, Power, El, ElLoft, MinH, MaxH;
            public double? MinX, MaxX;
        }

        // Phi: direction of the hit in degrees. 0 = straight back past the bowler,
        // +90 = square on the off side, -90 = square on the leg side. Indexed by Shot.
        private static readonly ShotSpec[] Specs =
        {
            new ShotSpec { Phi = 0,   Power = 31, El = 5, ElLoft = 30, MinH = 0,    MaxH = 1.0 },
            new ShotSpec { Phi = 50,  Power = 30, El = 5, ElLoft = 28, MinH = 0.15, MaxH = 1.0, MinX = -0.05 },
            new ShotSpec { Phi = 95,  Power = 29, El = 6, ElLoft = 26, MinH = 0.55, MaxH = 1.6, MinX = 0.12 },
            new ShotSpec { Phi = -45, Power = 28, El = 5, ElLoft = 28, MinH = 0,    MaxH = 1.0, MaxX = 0.2 },
            new ShotSpec { Phi = -95, Power = 31, El = 7, ElLoft = 30, MinH = 0.85, MaxH = 1.9 },
            new ShotSpec { Phi = 0,   Power = 4,  El = 0, ElLoft = 0,  MinH = 0,    MaxH = 1.2 },
        };

        private static readonly double[] PowerFactor = { 1, 0.82, 0.5 };
        private static readonly double[] CatchChance = { 0.12, 0.3, 0.65 };
        private static readonly double[] CutOffChance = { 0.35, 0.6, 0.8 };

        private static double Lerp(double a, double b, double t) { return a + (b - a) * t; }

        public static uint BallSeed(uint matchSeed, int ballIndex)
        {
            unchecked
            {
                uint h = matchSeed ^ ((uint)(ballIndex + 1) * 0x9E3779B1u);
                h = (h ^ (h >> 16)) * 0x85EBCA6Bu;
                return h ^ (h >> 13);
            }
        }

        // Pitch conditions change how much the ball swings and turns.
        public static Bowler ApplyPitch(Bowler b, Pitch pitch)
        {
            return new Bowler { PaceMin = b.PaceMin, PaceMax = b.PaceMax, Swing = b.Swing * pitch.Swing, Turn = b.Turn * pitch.Turn, Spin = b.Spin, ReleaseX = b.ReleaseX };
        }

        // Builds one delivery from the seed and the bowler's ratings.
        // The whole flight is closed-form, so there is no physics-engine tunnelling to worry about.
        public static Delivery MakeDelivery(uint seed, Bowler bowler)
        {
            var r = new Rng(seed);
            double speed = Lerp(bowler.PaceMin, bowler.PaceMax, r.Next()) / 3.6;
            double pick = r.Next();
            string type; double length;
            if (pick < 0.1) { type = "yorker"; length = Lerp(2.0, 3.0, r.Next()); }
            else if (pick < 0.4) { type = "full"; length = Lerp(3.0, 5.5, r.Next()); }
            else if (pick < 0.8) { type = "good length"; length = Lerp(5.5, 8.0, r.Next()); }
            else { type = "short"; length = Lerp(8.0, 11.0, r.Next()); }
            double line = Lerp(-0.25, 0.45, r.Next());
            double swing = bowler.Swing * (r.Next() * 2 - 1);
            double deviation = bowler.Turn * (r.Next() * 2 - 1);
            double bounce = bowler.Spin ? 0.45 : Lerp(0.5, 0.58, r.Next());
            double x0 = bowler.ReleaseX, h = ReleaseH;

            double vz0 = speed;
            double zb = StumpsZ - length;
            double tb = zb / vz0;
            double vy0 = (0.5 * G * tb * tb - h) / tb;
            double vy1 = -bounce * (vy0 - G * tb);
            double vz1 = vz0 * (bowler.Spin ? 0.9 : 0.82);

            // 'line' is where a ball with no swing and no movement off the pitch would reach the bat.
            double vx0 = (line - x0) / (tb + (ContactZ - zb) / vz1);
            double bounceX = x0 + vx0 * tb + 0.5 * swing * tb * tb;
            double vx1 = vx0 + swing * tb + deviation;

            return new Delivery
            {
                Seed = seed, Type = type, SpeedKmh = speed * 3.6, Length = length, Line = line, Swing = swing, Deviation = deviation,
                X0 = x0, H = h, Vx0 = vx0, Vy0 = vy0, Vz0 = vz0, Zb = zb, Tb = tb, BounceX = bounceX, Vx1 = vx1, Vy1 = vy1, Vz1 = vz1,
                Tc = tb + (ContactZ - zb) / vz1,
                Ts = tb + (StumpsZ - zb) / vz1,
            };
        }

        public static Vec3 BallPos(Delivery d, double t)
        {
            if (t <= d.Tb)
                return new Vec3(d.X0 + d.Vx0 * t + 0.5 * d.Swing * t * t, Math.Max(0, d.H + d.Vy0 * t - 0.5 * G * t * t), d.Vz0 * t);
            double u = t - d.Tb;
            return new Vec3(d.BounceX + d.Vx1 * u, Math.Max(0, d.Vy1 * u - 0.5 * G * u * u), d.Zb + d.Vz1 * u);
        }

        public static bool HitsStumps(Delivery d)
        {
            Vec3 p = BallPos(d, d.Ts);
            return Math.Abs(p.X) < StumpHalfW + BallR && p.Y < StumpH + BallR;
        }

        private static Hit Flight(Vec3 origin, double phiDeg, double v, double elDeg)
        {
            double el = elDeg * Math.PI / 180;
            double vh = v * Math.Cos(el), vv = v * Math.Sin(el);
            double t = (vv + Math.Sqrt(vv * vv + 2 * G * origin.Y)) / G;
            double carry = vh * t;
            double v0 = vh * RollKeep;
            return new Hit { Origin = origin, Phi = phiDeg, V = v, El = elDeg, Vh = vh, Vv = vv, T = t, Carry = carry, Total = carry + (v0 * v0) / (2 * RollDecel) };
        }

        // Position of a hit ball t seconds after contact (flight, then roll). distance = metres travelled along the ground.
        public static Vec3 HitPos(Hit hit, double t, out double distance)
        {
            double phi = hit.Phi * Math.PI / 180;
            double s, y;
            if (t < hit.T)
            {
                s = hit.Vh * t;
                y = hit.Origin.Y + hit.Vv * t - 0.5 * G * t * t;
            }
            else
            {
                double v0 = hit.Vh * RollKeep;
                double u = Math.Min(t - hit.T, v0 / RollDecel);
                s = hit.Carry + v0 * u - 0.5 * RollDecel * u * u;
                y = 0;
            }
            if (hit.StopAt.HasValue) s = Math.Min(s, hit.StopAt.Value);
            distance = s;
            return new Vec3(hit.Origin.X + Math.Sin(phi) * s, Math.Max(0, y), hit.Origin.Z - Math.Cos(phi) * s);
        }

        // The shot a competent batter would choose for this ball. Used by shot assist and by the AI.
        public static Shot SuggestShot(Delivery d)
        {
            Vec3 c = BallPos(d, d.Tc);
            if (c.Y > 0.9) return Shot.Pull;
            if (c.X > 0.15 && c.Y > 0.55) return Shot.Cut;
            if (c.X < 0) return Shot.Flick;
            return c.X > 0.1 ? Shot.Cover : Shot.Straight;
        }

        // input: null means no shot was played. assist above 1 widens the timing windows (easier difficulty).
        public static ShotResult ResolveShot(Delivery d, ShotInput input, Batter batter, double boundary = DefaultBoundary, double assist = 1)
        {
            double windowScale = batter.Timing * assist;
            var r = new Rng(d.Seed ^ 0xA5A5A5A5u);
            Vec3 c = BallPos(d, d.Tc);

            if (input == null)
            {
                return HitsStumps(d)
                    ? new ShotResult { Outcome = Outcome.Bowled, Tier = Tier.Miss, Text = "Bowled! No shot offered" }
                    : new ShotResult { Outcome = Outcome.Dot, Tier = Tier.Miss, Text = "Left alone" };
            }

            ShotSpec spec = Specs[(int)input.Shot];
            double err = input.TapT + SwingLead - d.Tc;
            double a = Math.Abs(err) / windowScale;
            int tier = a <= WindowPerfect ? 0 : a <= WindowGood ? 1 : a <= WindowEdge ? 2 : 3;

            // A shot that does not suit the ball costs one timing grade.
            bool wrongHeight = c.Y < spec.MinH || c.Y > spec.MaxH;
            bool wrongLine = (spec.MinX.HasValue && c.X < spec.MinX.Value) || (spec.MaxX.HasValue && c.X > spec.MaxX.Value);
            bool unsuited = wrongHeight || wrongLine;
            if (unsuited && tier < 3) tier += 1;

            if (tier == 3)
            {
                return HitsStumps(d)
                    ? new ShotResult { Outcome = Outcome.Bowled, Tier = Tier.Miss, Err = err, Unsuited = unsuited, Text = "Bowled!" }
                    : new ShotResult { Outcome = Outcome.Dot, Tier = Tier.Miss, Err = err, Unsuited = unsuited, Text = "Played and missed" };
            }

            Hit hit;
            if (input.Shot == Shot.Defend)
            {
                bool single = tier == 0 && r.Next() < 0.2;
                hit = Flight(c, r.Next() * 60 - 30, single ? 9 : 4, 0);
                return new ShotResult { Outcome = Outcome.Runs, Runs = single ? 1 : 0, Tier = (Tier)tier, Err = err, Unsuited = unsuited, Hit = hit, Text = single ? "Pushed for one" : "Defended" };
            }

            // Thin edge: only possible when mistimed.
            if (tier == 2 && r.Next() < 0.35)
            {
                int side = r.Next() < 0.7 ? 1 : -1;
                double ePhi = side * Lerp(150, 175, r.Next());
                double eV = Lerp(12, 18, r.Next());
                double eEl = Lerp(4, 14, r.Next());
                hit = Flight(c, ePhi, eV, eEl);
                if (c.Y > 0.3 && r.Next() < 0.5)
                {
                    hit.StopAt = 4;
                    return new ShotResult { Outcome = Outcome.Caught, Tier = Tier.Edge, Err = err, Unsuited = unsuited, Hit = hit, Text = "Edged and caught behind!" };
                }
                bool four = r.Next() < 0.3;
                if (!four) hit.StopAt = 30;
                return new ShotResult { Outcome = Outcome.Runs, Runs = four ? 4 : 1, Tier = Tier.Edge, Err = err, Unsuited = unsuited, Hit = hit, Text = four ? "Edged for four" : "Edged for one" };
            }

            double v = spec.Power * PowerFactor[tier] * batter.Power;
            double phi = spec.Phi + err * 400 + (r.Next() * 8 - 4);   // early drags to leg, late slices to off
            double el = input.Loft ? spec.ElLoft : spec.El;
            if (tier == 2) el += 18 + r.Next() * 15;                  // mistimed balls go up
            hit = Flight(c, phi, v, el);
            var res = new ShotResult { Outcome = Outcome.Runs, Tier = (Tier)tier, Err = err, Unsuited = unsuited, Hit = hit };

            if (hit.Carry >= boundary) { res.Runs = 6; res.Text = "Six!"; return res; }

            bool inTheAir = hit.T > 1.1 && hit.Carry > 15 && hit.Carry < boundary - 3;
            if (inTheAir && r.Next() < CatchChance[tier])
            {
                hit.StopAt = hit.Carry;
                res.Outcome = Outcome.Caught; res.Text = "Caught in the deep!"; return res;
            }

            if (hit.Total >= boundary)
            {
                // A boundary rider cuts some of these off.
                if (r.Next() < CutOffChance[tier]) { hit.StopAt = boundary - 4; res.Runs = 2; res.Text = "Cut off on the rope, two runs"; return res; }
                res.Runs = 4; res.Text = "Four!"; return res;
            }

            int runs;
            if (hit.Total < 18) runs = 0;
            else if (hit.Total < 32) runs = 1;
            else if (hit.Total < 48) runs = r.Next() < 0.6 ? 1 : 2;
            else runs = r.Next() < 0.5 ? 2 : 3;
            res.Runs = runs;
            res.Text = runs == 0 ? "Straight to the fielder" : runs + (runs == 1 ? " run" : " runs");
            return res;
        }

        // An AI batter: right shot most of the time, human-like timing error.
        public static ShotInput AiInput(Delivery d, Batter batter, Rng r)
        {
            double spread = 0.05 / batter.Timing;
            double err = (r.Next() + r.Next() + r.Next() - 1.5) / 1.5 * spread * AiSpread;
            Shot shot = r.Next() < 0.85 ? SuggestShot(d) : Shot.Straight;
            bool loft = r.Next() < 0.18;
            return new ShotInput { Shot = shot, Loft = loft, TapT = d.Tc - SwingLead + err };
        }

        // Plays a whole AI innings instantly.
        public static InningsResult SimulateInnings(InningsConfig cfg)
        {
            var r = new Rng(cfg.Seed ^ 0x51ED270Bu);
            var o = new InningsResult();
            int maxWkts = cfg.Batters.Length - 1;
            for (int i = 0; i < cfg.Overs * 6; i++)
            {
                Bowler bowler = ApplyPitch(cfg.Bowlers[(i / 6) % cfg.Bowlers.Length], cfg.Pitch);
                Delivery d = MakeDelivery(BallSeed(cfg.Seed, i), bowler);
                Batter batter = cfg.Batters[o.Wkts];
                ShotResult res = ResolveShot(d, AiInput(d, batter, r), batter, cfg.Boundary);
                o.Balls++; o.Runs += res.Runs;
                if (res.Runs == 4) o.Fours++;
                if (res.Runs == 6) o.Sixes++;
                if (res.IsWicket) o.Wkts++;
                if (o.Wkts >= maxWkts || (cfg.Target.HasValue && o.Runs >= cfg.Target.Value)) break;
            }
            return o;
        }
    }
}
