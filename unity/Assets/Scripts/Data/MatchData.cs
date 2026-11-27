// Game content as data: teams, players, stadiums, difficulty levels.
// Every team, player and stadium name here is invented. Licensed names and likenesses
// would replace this file's contents without touching any other code.
// Ported from cricket-demo/data.js.
using System.Collections.Generic;
using Crease.Sim;

namespace Crease.Data
{
    public enum Role { Batter, Keeper, Bowler }

    public sealed class Player
    {
        public string Name;
        public int Number;
        public double Height, Build;
        public string Skin, Hair;      // hex colours, used until real head models exist
        public Role Role;
        public Batter Batting;
        public Bowler Bowling;         // null unless Role is Bowler
        public string Style;
    }

    public sealed class Kit { public string Shirt, Trousers, Trim; }

    public sealed class Team
    {
        public string Id, Name, Short;
        public Kit Kit;
        public Player[] Players;
        public Bowler[] Bowlers;
        public Batter[] Batters;       // batting order, all eleven
    }

    public sealed class Stadium
    {
        public string Id, Name, Time, PitchName, PitchNote;
        public double Boundary;
        public Pitch Pitch;
    }

    public sealed class Difficulty
    {
        public string Id, Name;
        public double Assist;          // widens the timing window
        public double Speed;           // game time per second of real time
        public bool ShotAssist;
    }

    public static class MatchData
    {
        private static readonly string[] Skins = { "#b9825a", "#a06a43", "#8f5e3c", "#c4946c", "#9a6843", "#b07a52", "#7d5236" };
        private static readonly string[] Hairs = { "#1c1512", "#241a14", "#3a2a1e", "#15110f" };

        // Line-up order: 6 batters, 1 wicketkeeper, 4 bowlers (pace, pace, swing, spin).
        private static Team MakeTeam(string id, string name, string shortName, Kit kit, string[] names)
        {
            var players = new Player[names.Length];
            var bowlers = new List<Bowler>();
            var batters = new Batter[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string n = names[i];
                var p = new Player
                {
                    Name = n,
                    Number = 3 + ((i * 17 + n.Length * 5) % 96),
                    Height = 1.70 + ((i * 7 + n.Length) % 9) * 0.025,
                    Build = 0.94 + ((i * 5 + n.Length) % 5) * 0.04,
                    Skin = Skins[(i * 3 + n.Length) % Skins.Length],
                    Hair = Hairs[(i + n.Length) % Hairs.Length],
                    Role = i < 6 ? Role.Batter : i == 6 ? Role.Keeper : Role.Bowler,
                    Batting = new Batter
                    {
                        Timing = i < 7 ? 1.12 - i * 0.03 : 0.86 - (i - 7) * 0.03,
                        Power = i < 7 ? 0.98 + ((i * 3) % 4) * 0.04 : 0.9,
                    },
                };
                if (i == 7) { p.Style = "Fast"; p.Bowling = new Bowler { PaceMin = 134, PaceMax = 148, Swing = 1.1, Turn = 0.5, ReleaseX = -0.6 }; }
                if (i == 8) { p.Style = "Fast-medium"; p.Bowling = new Bowler { PaceMin = 128, PaceMax = 140, Swing = 1.6, Turn = 0.6, ReleaseX = -0.6 }; }
                if (i == 9) { p.Style = "Swing"; p.Bowling = new Bowler { PaceMin = 120, PaceMax = 132, Swing = 2.6, Turn = 0.4, ReleaseX = -0.6 }; }
                if (i == 10) { p.Style = "Spin"; p.Bowling = new Bowler { PaceMin = 78, PaceMax = 92, Swing = 0.4, Turn = 1.2, Spin = true, ReleaseX = -0.5 }; }
                if (p.Bowling != null) bowlers.Add(p.Bowling);
                players[i] = p;
                batters[i] = p.Batting;
            }
            return new Team { Id = id, Name = name, Short = shortName, Kit = kit, Players = players, Bowlers = bowlers.ToArray(), Batters = batters };
        }

        public static readonly Team[] Teams =
        {
            MakeTeam("falcons", "Indus Falcons", "IFL", new Kit { Shirt = "#17824a", Trousers = "#126338", Trim = "#f2c230" },
                new[] { "Arsalan Qadri", "Danyal Soomro", "Hamza Lodhi", "Rayan Tareen", "Usman Brohi", "Zain Khoso", "Fahad Memon", "Sarmad Jatoi", "Talha Mazari", "Bilal Chandio", "Noman Bugti" }),
            MakeTeam("kites", "Delta Kites", "DKT", new Kit { Shirt = "#c8372d", Trousers = "#9c2a22", Trim = "#ffe9a8" },
                new[] { "Tanvir Mridha", "Rakib Talukdar", "Sajid Howlader", "Mahin Sikder", "Nayeem Bepari", "Ashik Gazi", "Rifat Majumder", "Shuvo Paramanik", "Imon Shikdar", "Jubair Akanda", "Sohan Pramanik" }),
            MakeTeam("mariners", "Malabar Mariners", "MMR", new Kit { Shirt = "#1f5fbf", Trousers = "#184a94", Trim = "#ff8a2a" },
                new[] { "Vikram Menon", "Arjun Kurup", "Nikhil Warrier", "Rohan Pisharody", "Dev Nambiar", "Kiran Thampi", "Anand Kaimal", "Sidharth Poduval", "Varun Marar", "Aditya Panicker", "Gautham Unnithan" }),
            MakeTeam("lynx", "Khyber Lynx", "KLX", new Kit { Shirt = "#5b2d91", Trousers = "#44216d", Trim = "#7fe3d2" },
                new[] { "Shayan Marwat", "Ibrahim Bangash", "Kamran Wazir", "Adeel Mohmand", "Junaid Shinwari", "Waleed Orakzai", "Rehan Mahsud", "Asfand Daur", "Salman Turi", "Haris Bettani", "Owais Gandapur" }),
        };

        // Each ground differs in boundary size and pitch behaviour. Lighting and models live in the Unity scenes.
        public static readonly Stadium[] Stadiums =
        {
            new Stadium { Id = "indus", Name = "Indus Arena", Time = "Day", Boundary = 65, PitchName = "Hard pitch", PitchNote = "True bounce, balanced", Pitch = new Pitch { Swing = 1, Turn = 1 } },
            new Stadium { Id = "delta", Name = "Delta Bowl", Time = "Evening", Boundary = 60, PitchName = "Green pitch", PitchNote = "Short boundaries, more swing", Pitch = new Pitch { Swing = 1.5, Turn = 0.7 } },
            new Stadium { Id = "harbour", Name = "Harbour Oval", Time = "Night", Boundary = 72, PitchName = "Dusty pitch", PitchNote = "Long boundaries, more turn", Pitch = new Pitch { Swing = 0.6, Turn = 1.7 } },
        };

        public static readonly Difficulty[] Difficulties =
        {
            new Difficulty { Id = "easy", Name = "Easy", Assist = 1.5, Speed = 0.5, ShotAssist = true },
            new Difficulty { Id = "medium", Name = "Medium", Assist = 1.15, Speed = 0.6, ShotAssist = true },
            new Difficulty { Id = "hard", Name = "Hard", Assist = 0.9, Speed = 0.72, ShotAssist = false },
        };
    }
}
