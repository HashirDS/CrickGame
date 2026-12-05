// Starter card set: 120 base cards, eight Pakistani regional teams of 15 invented players.
// Every player name is invented (team rule: no real players until licences are signed).
// Licensed names would replace the name strings here without touching any other code.
// Attributes are built from a role and style profile, then tuned so each card's CR is exactly its target.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Crease.Cards
{
    public enum BatStyle { None, Anchor, Power, Classic }
    public enum BowlStyle { None, Express, Swing, Line, Turner, Mystery, Control }

    public sealed class StarterSpec
    {
        public string Franchise, Name;
        public CardRole Role;
        public BatPosition Position;
        public PitchType Likes;
        public int TargetCr;
        public BatStyle Bat;
        public BowlStyle Bowl;
    }

    public static class StarterSet
    {
        public const string Kashmir = "Kashmir";
        public const string GilgitBaltistan = "Gilgit-Baltistan";
        public const string Punjab = "Punjab";
        public const string Saraikistan = "Saraikistan";
        public const string Sindh = "Sindh";
        public const string Balochistan = "Balochistan";
        public const string Hazara = "Hazara";
        public const string KhyberPakhtunkhwa = "Khyber Pakhtunkhwa";

        public static readonly string[] Franchises =
            { Kashmir, GilgitBaltistan, Punjab, Saraikistan, Sindh, Balochistan, Hazara, KhyberPakhtunkhwa };

        const CardRole Bat = CardRole.Batter, Wk = CardRole.Keeper, Ar = CardRole.AllRounder,
            Pc = CardRole.PaceBowler, Sp = CardRole.SpinBowler;
        const BatPosition Op = BatPosition.Opener, Mid = BatPosition.Middle, Fin = BatPosition.Finisher, Tail = BatPosition.None;
        const PitchType Flat = PitchType.Flat, Green = PitchType.Green, Dusty = PitchType.Dusty;
        const BatStyle Anc = BatStyle.Anchor, Pow = BatStyle.Power, Cls = BatStyle.Classic, NoBat = BatStyle.None;
        const BowlStyle Exp = BowlStyle.Express, Swg = BowlStyle.Swing, Lin = BowlStyle.Line, Trn = BowlStyle.Turner,
            Mys = BowlStyle.Mystery, Ctl = BowlStyle.Control, NoBowl = BowlStyle.None;

        static StarterSpec R(CardRole role, BatPosition pos, PitchType likes, int cr, BatStyle bat, BowlStyle bowl)
        {
            return new StarterSpec { Role = role, Position = pos, Likes = likes, TargetCr = cr, Bat = bat, Bowl = bowl };
        }

        // Squad shapes. Each: 5 batters (2 openers, 2 middle, 1 finisher), 2 keepers, 2 all-rounders
        // (pace and spin), 4 pace, 2 spin. Tiers: 1 Star, 3 Test, 5 County, 6 Club. Names fill these rows in order.
        static readonly StarterSpec[] ShapeA =
        {
            R(Bat, Op, Flat, 84, Anc, NoBowl), R(Bat, Op, Flat, 66, Pow, NoBowl), R(Bat, Mid, Dusty, 72, Cls, NoBowl),
            R(Bat, Mid, Dusty, 58, Anc, NoBowl), R(Bat, Fin, Flat, 63, Pow, NoBowl), R(Wk, Mid, Flat, 70, Cls, NoBowl),
            R(Wk, Fin, Green, 52, Pow, NoBowl), R(Ar, Fin, Green, 74, Pow, Swg), R(Ar, Mid, Dusty, 61, Cls, Trn),
            R(Pc, Tail, Green, 68, NoBat, Exp), R(Pc, Tail, Green, 55, NoBat, Swg), R(Pc, Tail, Flat, 62, NoBat, Lin),
            R(Pc, Tail, Green, 49, NoBat, Exp), R(Sp, Tail, Dusty, 57, NoBat, Trn), R(Sp, Tail, Dusty, 53, NoBat, Ctl),
        };
        static readonly StarterSpec[] ShapeB =
        {
            R(Bat, Op, Flat, 76, Cls, NoBowl), R(Bat, Op, Flat, 60, Pow, NoBowl), R(Bat, Mid, Dusty, 85, Anc, NoBowl),
            R(Bat, Mid, Flat, 56, Cls, NoBowl), R(Bat, Fin, Flat, 67, Pow, NoBowl), R(Wk, Op, Flat, 71, Pow, NoBowl),
            R(Wk, Mid, Green, 50, Anc, NoBowl), R(Ar, Fin, Green, 64, Pow, Exp), R(Ar, Mid, Dusty, 73, Cls, Mys),
            R(Pc, Tail, Green, 65, NoBat, Swg), R(Pc, Tail, Green, 58, NoBat, Exp), R(Pc, Tail, Flat, 51, NoBat, Lin),
            R(Pc, Tail, Green, 57, NoBat, Exp), R(Sp, Tail, Dusty, 61, NoBat, Mys), R(Sp, Tail, Dusty, 54, NoBat, Trn),
        };
        static readonly StarterSpec[] ShapeC =
        {
            R(Bat, Op, Flat, 69, Pow, NoBowl), R(Bat, Op, Green, 57, Anc, NoBowl), R(Bat, Mid, Flat, 78, Cls, NoBowl),
            R(Bat, Mid, Dusty, 63, Anc, NoBowl), R(Bat, Fin, Flat, 83, Pow, NoBowl), R(Wk, Mid, Green, 59, Cls, NoBowl),
            R(Wk, Fin, Flat, 48, Pow, NoBowl), R(Ar, Fin, Green, 72, Pow, Exp), R(Ar, Mid, Dusty, 60, Cls, Ctl),
            R(Pc, Tail, Green, 75, NoBat, Exp), R(Pc, Tail, Green, 66, NoBat, Swg), R(Pc, Tail, Flat, 54, NoBat, Lin),
            R(Pc, Tail, Green, 50, NoBat, Exp), R(Sp, Tail, Dusty, 64, NoBat, Trn), R(Sp, Tail, Dusty, 56, NoBat, Mys),
        };
        static readonly StarterSpec[] ShapeD =
        {
            R(Bat, Op, Flat, 62, Cls, NoBowl), R(Bat, Op, Flat, 73, Pow, NoBowl), R(Bat, Mid, Dusty, 61, Anc, NoBowl),
            R(Bat, Mid, Dusty, 68, Cls, NoBowl), R(Bat, Fin, Flat, 77, Pow, NoBowl), R(Wk, Op, Flat, 86, Cls, NoBowl),
            R(Wk, Mid, Green, 51, Anc, NoBowl), R(Ar, Fin, Green, 65, Pow, Swg), R(Ar, Mid, Dusty, 58, Cls, Trn),
            R(Pc, Tail, Green, 70, NoBat, Exp), R(Pc, Tail, Green, 63, NoBat, Swg), R(Pc, Tail, Flat, 57, NoBat, Lin),
            R(Pc, Tail, Green, 52, NoBat, Exp), R(Sp, Tail, Dusty, 49, NoBat, Trn), R(Sp, Tail, Dusty, 54, NoBat, Mys),
        };

        /// <summary>Builds a team from a shape, its 15 invented names, and a CR shift (kept inside each tier).</summary>
        static IEnumerable<StarterSpec> Team(string team, StarterSpec[] shape, int shift, params string[] names)
        {
            if (names.Length != shape.Length) throw new ArgumentException(team + " needs " + shape.Length + " names");
            for (int i = 0; i < shape.Length; i++)
            {
                var r = shape[i];
                yield return new StarterSpec { Franchise = team, Name = names[i], Role = r.Role, Position = r.Position,
                    Likes = r.Likes, TargetCr = r.TargetCr + shift, Bat = r.Bat, Bowl = r.Bowl };
            }
        }

        // Every name is invented. Row order per team: openers (2), middle (2), finisher, keepers (2),
        // all-rounders (pace, spin), pace bowlers (4), spinners (2).
        public static readonly StarterSpec[] Specs = new StarterSpec[0]
            .Concat(Team(Kashmir, ShapeA, 1,
                "Zeeshan Sudhan", "Adil Rathore", "Tahir Mir", "Basit Lone", "Hamid Dar", "Kamran Wani", "Nadeem Bhat",
                "Saqib Kayani", "Fawad Jarral", "Waqar Chughtai", "Mohsin Khawaja", "Arif Mughal", "Jahanzeb Qureshi",
                "Mudassar Kashmiri", "Imtiaz Wani"))
            .Concat(Team(GilgitBaltistan, ShapeB, 1,
                "Karim Baig", "Sajid Hunzai", "Ali Shigri", "Nasir Nagri", "Ehsan Gilgiti", "Farhan Yasini", "Mehdi Balti",
                "Ibrahim Gojali", "Amjad Kharmangi", "Shabbir Ghizri", "Hasnain Shigri", "Javed Astori", "Yasir Diamiri",
                "Ishaq Baig", "Rehmat Ghanchi"))
            .Concat(Team(Punjab, ShapeA, 0,
                "Hamza Qureshi", "Zain Gondal", "Talha Warraich", "Usman Cheema", "Rehan Tarar", "Ali Raza Awan", "Bilal Mirza",
                "Saad Janjua", "Faizan Hashmi", "Waleed Kiani", "Arsalan Satti", "Danish Abbasi", "Shoaib Rizvi",
                "Ahsan Zaidi", "Moiz Sheikh"))
            .Concat(Team(Saraikistan, ShapeD, 1,
                "Irfan Gardezi", "Daud Kundi", "Nauman Leghari", "Mudassir Ghauri", "Sikandar Mazari", "Ismail Khakwani",
                "Laeeq Dreshak", "Jawad Khosa", "Shehryar Langah", "Akbar Gurmani", "Salar Bosan", "Nasir Lodhi",
                "Waqas Dasti", "Adnan Multani", "Rafiq Sial"))
            .Concat(Team(Sindh, ShapeB, 0,
                "Owais Siddiqui", "Kashif Memon", "Junaid Talpur", "Areeb Lashari", "Huzaifa Jatoi", "Sameer Abro",
                "Nabeel Khoso", "Fahad Solangi", "Shayan Mahar", "Tariq Chandio", "Adeel Junejo", "Raheel Shar",
                "Yasir Qazi", "Sohaib Kalhoro", "Ammar Hingoro"))
            .Concat(Team(Balochistan, ShapeC, 0,
                "Sajjad Achakzai", "Umair Durrani", "Shahzaib Tareen", "Rameez Bugti", "Taimur Marri", "Hassan Rind",
                "Wajid Lango", "Arham Baloch", "Noor Shahwani", "Zubair Notezai", "Jibran Zehri", "Kamil Lehri",
                "Asim Sasoli", "Faraz Kakar", "Qasim Musakhel"))
            .Concat(Team(Hazara, ShapeC, 0,
                "Haseeb Jadoon", "Umair Tanoli", "Shahzaib Swati", "Rameez Mughal", "Taimur Dilazak", "Hassan Tareen",
                "Wajid Karlal", "Arham Gujjar", "Noor Mashwani", "Zubair Hazarvi", "Jibran Kazmi", "Kamil Abbasi",
                "Asim Sarwar", "Faraz Bukhari", "Qasim Awan"))
            .Concat(Team(KhyberPakhtunkhwa, ShapeD, 0,
                "Irfan Bangash", "Daud Yousafzai", "Nauman Khalil", "Mudassir Orakzai", "Sikandar Shinwari", "Ismail Turi",
                "Laeeq Marwat", "Jawad Khattak", "Shehryar Hoti", "Akbar Utmankhel", "Salar Mehsud", "Nasir Kakakhel",
                "Waqas Mohmand", "Adnan Safi", "Rafiq Wazir"))
            .ToArray();

        static List<CardDef> cards;

        /// <summary>The 120 starter cards (built once, same every time).</summary>
        public static List<CardDef> Cards
        {
            get
            {
                if (cards == null) cards = Specs.Select(Make).ToList();
                return cards;
            }
        }

        public static List<CardDef> ForFranchise(string franchise)
        {
            return Cards.Where(c => c.Franchise == franchise).ToList();
        }

        public static string Slug(string name) { return name.ToLowerInvariant().Replace(' ', '-'); }

        public static CardDef Make(StarterSpec s)
        {
            int t = s.TargetCr;
            int h = StableHash(s.Name);
            Func<int, int> jit = k => ((h >> (k * 3)) & 7) % 5 - 2;   // -2..2, fixed per name

            bool bats = s.Role == CardRole.Batter || s.Role == CardRole.Keeper || s.Role == CardRole.AllRounder;
            bool bowls = s.Role == CardRole.PaceBowler || s.Role == CardRole.SpinBowler || s.Role == CardRole.AllRounder;
            int batBase = bats ? t : Math.Max(12, t - 30);
            int bowlBase = bowls ? t : 15;

            var a = new Attributes();
            int[] bo = BatOffsets(s.Bat);
            a.Timing = batBase + bo[0] + jit(0); a.Technique = batBase + bo[1] + jit(1);
            a.Power = batBase + bo[2] + jit(2); a.Running = batBase + bo[3] + jit(3);
            int[] wo = BowlOffsets(s.Bowl);
            a.Pace = bowlBase + wo[0] + jit(4); a.Accuracy = bowlBase + wo[1] + jit(5);
            a.Movement = bowlBase + wo[2] + jit(6); a.Variation = bowlBase + wo[3] + jit(7);
            a.Fielding = t - 3 + jit(8);
            a.Glovework = s.Role == CardRole.Keeper ? t + 3 + jit(9) : 10;

            BowlingType bt = BowlingType.None;
            if (s.Role == CardRole.PaceBowler) bt = BowlingType.Pace;
            else if (s.Role == CardRole.SpinBowler) bt = BowlingType.Spin;
            else if (s.Role == CardRole.AllRounder) bt = IsSpin(s.Bowl) ? BowlingType.Spin : BowlingType.Pace;

            var def = new CardDef
            {
                Id = "base-" + Slug(s.Name), PlayerId = Slug(s.Name), Name = s.Name, Franchise = s.Franchise,
                Role = s.Role, Bowling = bt, Position = s.Position, Likes = s.Likes, Stats = a
            };

            // Tune the role's core attributes one point at a time until CR hits the target.
            for (int i = 0; i < 60 && def.BaseCr != t; i++)
            {
                int d = def.BaseCr < t ? 1 : -1;
                if (bats) { a.Timing += d; a.Technique += d; a.Power += d; a.Running += d; }
                if (bowls) { a.Pace += d; a.Accuracy += d; a.Movement += d; a.Variation += d; }
                if (s.Role == CardRole.Keeper) a.Glovework += d;
                Clamp(a);
            }
            Clamp(a);
            return def;
        }

        static bool IsSpin(BowlStyle b) { return b == BowlStyle.Turner || b == BowlStyle.Mystery || b == BowlStyle.Control; }

        // Timing, Technique, Power, Running
        static int[] BatOffsets(BatStyle b)
        {
            switch (b)
            {
                case BatStyle.Anchor: return new[] { 2, 5, -6, 0 };
                case BatStyle.Power: return new[] { 0, -4, 7, 2 };
                case BatStyle.Classic: return new[] { 3, 2, -2, 0 };
                default: return new[] { 0, 0, 0, 0 };
            }
        }

        // Pace, Accuracy, Movement, Variation
        static int[] BowlOffsets(BowlStyle b)
        {
            switch (b)
            {
                case BowlStyle.Express: return new[] { 8, -4, 0, -2 };
                case BowlStyle.Swing: return new[] { -2, 1, 7, -2 };
                case BowlStyle.Line: return new[] { -3, 7, 0, 0 };
                case BowlStyle.Turner: return new[] { 0, 0, 7, -2 };
                case BowlStyle.Mystery: return new[] { 0, -3, 1, 9 };
                case BowlStyle.Control: return new[] { 0, 7, -1, 0 };
                default: return new[] { 0, 0, 0, 0 };
            }
        }

        static void Clamp(Attributes a)
        {
            a.Timing = C(a.Timing); a.Technique = C(a.Technique); a.Power = C(a.Power); a.Running = C(a.Running);
            a.Pace = C(a.Pace); a.Accuracy = C(a.Accuracy); a.Movement = C(a.Movement); a.Variation = C(a.Variation);
            a.Fielding = C(a.Fielding); a.Glovework = C(a.Glovework);
        }

        static int C(int v) { return Math.Max(1, Math.Min(99, v)); }

        // FNV-1a, so attributes are identical on every platform and run (string.GetHashCode is not).
        static int StableHash(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char ch in s) { h ^= ch; h *= 16777619; }
                return (int)(h & 0x7fffffff);
            }
        }

        /// <summary>Best valid XI for a team: openers, middle order, finisher, best keeper,
        /// best all-rounder, then the best 4 bowlers with at least one spinner. The rest are reserves.</summary>
        public static Squad DefaultXi(string franchise)
        {
            return DefaultXi(ForFranchise(franchise).Select(d => new OwnedCard(d)));
        }

        /// <summary>Best XI from a team's owned cards (keeps their caps, nets and form).</summary>
        public static Squad DefaultXi(IEnumerable<OwnedCard> owned)
        {
            var team = owned.ToList();
            Func<CardRole, IEnumerable<OwnedCard>> byRole = r => team.Where(c => c.Def.Role == r).OrderByDescending(c => c.Cr);
            var sq = new Squad();
            var batters = byRole(CardRole.Batter).ToList();
            var openers = batters.Where(c => c.Def.Position == BatPosition.Opener).Take(2).ToList();
            var middle = batters.Where(c => c.Def.Position == BatPosition.Middle).Take(2).ToList();
            var finisher = batters.Where(c => c.Def.Position == BatPosition.Finisher).Take(1).ToList();
            var top = openers.Concat(middle).Concat(finisher).ToList();
            for (int i = 0; i < top.Count && i < 5; i++) sq.Starters[i] = top[i];
            sq.Starters[5] = byRole(CardRole.Keeper).First();
            sq.Starters[6] = byRole(CardRole.AllRounder).First();

            var spin = byRole(CardRole.SpinBowler).First();
            var bowlers = new List<OwnedCard> { spin };
            bowlers.AddRange(team.Where(c => c.Def.Role == CardRole.PaceBowler || c.Def.Role == CardRole.SpinBowler)
                .Where(c => c != spin).OrderByDescending(c => c.Cr).Take(3));
            bowlers = bowlers.OrderByDescending(c => c.Cr).ToList();
            for (int i = 0; i < 4; i++) sq.Starters[7 + i] = bowlers[i];

            var used = new HashSet<OwnedCard>(sq.Starters);
            var rest = team.Where(c => !used.Contains(c)).OrderByDescending(c => c.Cr).Take(Squad.ReserveCount).ToList();
            for (int i = 0; i < rest.Count; i++) sq.Reserves[i] = rest[i];
            return sq;
        }
    }
}
