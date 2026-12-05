// Turns a card XI into the Team the match uses, and gives each region its kit and short name.
// Pure C#, so CardsCheck can test it.
using System;
using System.Collections.Generic;
using Crease.Data;
using Crease.Sim;

namespace Crease.Cards
{
    public static class CardTeams
    {
        static readonly Dictionary<string, string> Shorts = new Dictionary<string, string>
        {
            { StarterSet.Kashmir, "KSH" }, { StarterSet.GilgitBaltistan, "GBT" }, { StarterSet.Punjab, "PUN" },
            { StarterSet.Saraikistan, "SRK" }, { StarterSet.Sindh, "SND" }, { StarterSet.Balochistan, "BAL" },
            { StarterSet.Hazara, "HAZ" }, { StarterSet.KhyberPakhtunkhwa, "KPK" },
        };

        // Shirt, trousers, trim
        static readonly Dictionary<string, string[]> Kits = new Dictionary<string, string[]>
        {
            { StarterSet.Kashmir, new[] { "#1d7a4f", "#155c3b", "#f5f5f5" } },
            { StarterSet.GilgitBaltistan, new[] { "#2a8fd6", "#1f6ea6", "#f2c230" } },
            { StarterSet.Punjab, new[] { "#1e3fa0", "#172f78", "#ffd23f" } },
            { StarterSet.Saraikistan, new[] { "#8b2b6e", "#6a1f54", "#f0c674" } },
            { StarterSet.Sindh, new[] { "#b3262d", "#8a1d22", "#7fb2ff" } },
            { StarterSet.Balochistan, new[] { "#c9762b", "#9c5a1f", "#1b1b1b" } },
            { StarterSet.Hazara, new[] { "#0f8c8c", "#0b6a6a", "#ffe9a8" } },
            { StarterSet.KhyberPakhtunkhwa, new[] { "#7a1e2c", "#5c1621", "#f2c230" } },
        };

        static readonly string[] Skins = { "#b9825a", "#a06a43", "#8f5e3c", "#c4946c", "#9a6843", "#b07a52", "#7d5236" };
        static readonly string[] Hairs = { "#1c1512", "#241a14", "#3a2a1e", "#15110f" };

        public static string ShortName(string region) { string s; return Shorts.TryGetValue(region, out s) ? s : "XI"; }

        public static Kit KitFor(string region)
        {
            string[] k;
            if (!Kits.TryGetValue(region, out k)) k = new[] { "#17824a", "#126338", "#f2c230" };
            return new Kit { Shirt = k[0], Trousers = k[1], Trim = k[2] };
        }

        /// <summary>Pitch type of a ground, from its swing and turn factors.</summary>
        public static PitchType PitchOf(Stadium s)
        {
            if (s.Pitch.Turn > 1.2) return PitchType.Dusty;
            if (s.Pitch.Swing > 1.2) return PitchType.Green;
            return PitchType.Flat;
        }

        /// <summary>The match Team for a valid XI, in batting order. Slot 7 (keeper) keeps wicket;
        /// every other card that can bowl is a bowler, in batting order.</summary>
        public static Team ToMatchTeam(Squad xi, string region, PitchType pitch)
        {
            if (!xi.IsValid) throw new InvalidOperationException("the XI is not valid");
            var players = new Player[11];
            var batters = new Batter[11];
            var bowlers = new List<Bowler>();
            for (int i = 0; i < 11; i++)
            {
                var c = xi.Starters[i];
                int h = Hash(c.Def.Name);
                var p = new Player
                {
                    Name = c.Def.Name,
                    Number = 2 + h % 98,
                    Height = 1.68 + ((h >> 4) % 10) * 0.025,
                    Build = 0.94 + ((h >> 8) % 5) * 0.04,
                    Skin = Skins[(h >> 12) % Skins.Length],
                    Hair = Hairs[(h >> 16) % Hairs.Length],
                    Batting = CardToSim.ToBatter(c, pitch),
                };
                if (Squad.Slots[i] == SlotType.Keeper) p.Role = Role.Keeper;
                else if (c.Def.CanBowl) p.Role = Role.Bowler;
                else p.Role = Role.Batter;
                if (p.Role == Role.Bowler)
                {
                    p.Bowling = CardToSim.ToBowler(c, pitch);
                    p.Style = CardToSim.StyleName(c);
                    bowlers.Add(p.Bowling);
                }
                players[i] = p;
                batters[i] = p.Batting;
            }
            return new Team
            {
                Id = StarterSet.Slug(region), Name = region, Short = ShortName(region), Kit = KitFor(region),
                Players = players, Bowlers = bowlers.ToArray(), Batters = batters
            };
        }

        static int Hash(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char ch in s) { h ^= ch; h *= 16777619; }
                return (int)(h & 0x7fffffff);
            }
        }
    }
}
