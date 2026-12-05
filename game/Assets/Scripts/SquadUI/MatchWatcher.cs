// Follows the match ball by ball (it only reads MatchController), and when the innings ends gives the
// rewards, updates form, saves the profile and shows the results panel: Play again or back to the squad.
using Crease.Cards;
using Crease.Game;
using Crease.UI;
using UnityEngine;
using UnityEngine.UI;
using ShotResult = Crease.Sim.ShotResult;

namespace Crease.SquadUI
{
    public sealed class MatchWatcher : MonoBehaviour
    {
        static readonly Color Shade = new Color(0.02f, 0.03f, 0.07f, 0.72f);
        static readonly Color PanelCol = new Color(0.055f, 0.086f, 0.153f, 1f);
        static readonly Color Ink = Ui.Hex("#f4f6fb");
        static readonly Color Dim = Ui.Hex("#a9b3c7");
        static readonly Color Accent = Ui.Hex("#ffc233");
        static readonly Color AccentInk = Ui.Hex("#1b1400");
        static readonly Color Good = Ui.Hex("#39c172");
        static readonly Color Bad = Ui.Hex("#ef4d43");
        static readonly Color ButtonFill = new Color(0.12f, 0.18f, 0.3f, 1f);

        MatchController match;
        Squad xi;
        string region;
        MatchSummary summary;
        ShotResult last;
        bool applied;
        Reward lastReward;

        GameObject panel;
        Text score, rewards, form, totals;

        // For tests.
        public Reward LastReward { get { return lastReward; } }
        public bool PanelVisible { get { return panel != null && panel.activeSelf; } }

        public static MatchWatcher Begin(Squad xi, string region)
        {
            var w = new GameObject("Match watcher").AddComponent<MatchWatcher>();
            w.xi = xi; w.region = region;
            w.summary = new MatchSummary { Region = region };
            return w;
        }

        void Update()
        {
            if (match == null) { match = FindFirstObjectByType<MatchController>(); if (match == null) return; }

            if (applied && !match.InningsOver) { applied = false; summary = new MatchSummary { Region = region }; last = null; panel.SetActive(false); }

            var res = match.LastResult;
            if (res != null && res != last && match.Batter != null)
            {
                last = res;
                summary.AddBall(match.Batter.Name, res.Runs, res.IsWicket);
            }

            if (match.InningsOver && !applied)
            {
                applied = true;
                summary.Runs = match.Runs; summary.Wickets = match.Wickets; summary.Balls = match.Balls;
                summary.Fours = match.Fours; summary.Sixes = match.Sixes; summary.Perfect = match.PerfectShots;
                lastReward = ProfileStore.Current.ApplyMatch(summary, xi);
                ProfileStore.Save();
                Show();
            }
        }

        void Show()
        {
            if (panel == null) Build();
            var p = ProfileStore.Current;
            score.text = CardTeams.ShortName(region) + "  " + summary.Runs + "/" + summary.Wickets
                + "   (" + summary.Balls / 6 + "." + summary.Balls % 6 + " ov)";
            rewards.text = "+" + lastReward.Willow + " Willow     +" + lastReward.NetHours + " Net Hours     +" + lastReward.TourMiles + " Tour Miles";
            string f = "";
            if (lastReward.FormUp.Count > 0) f += "<color=#39c172>In form: " + string.Join(", ", lastReward.FormUp.ToArray()) + "</color>\n";
            if (lastReward.FormDown.Count > 0) f += "<color=#ef4d43>Out of form: " + string.Join(", ", lastReward.FormDown.ToArray()) + "</color>";
            form.text = f.Length > 0 ? f : "No form changes this time.";
            totals.text = "You have " + p.Wallet.Get(Currency.Willow) + " Willow, " + p.Wallet.Get(Currency.NetHours)
                + " Net Hours, " + p.Wallet.Get(Currency.TourMiles) + " Tour Miles   ·   match " + p.Matches;
            panel.SetActive(true);
        }

        void Build()
        {
            var ui = new Ui(transform, "Results Canvas", 30);
            panel = ui.Canvas.gameObject;
            // A shade over the match that also blocks taps on the HUD underneath.
            var shade = Ui.Img(ui.Canvas.transform, "Shade", null, Shade, true);
            Ui.Stretch(shade.rectTransform);
            shade.transform.SetAsFirstSibling();

            var card = Ui.Img(ui.Content, "Results card", UiSprites.Rounded, PanelCol, true);
            Ui.Place(card.rectTransform, Ui.TL(460, -200, 1000, 640));
            var t = card.rectTransform;
            ui.Label(t, "Title", "INNINGS OVER", 26, Dim, TextAnchor.UpperLeft, Ui.TL(48, -40, 600, 40), FontStyle.Bold);
            score = ui.Label(t, "Score", "", 72, Accent, TextAnchor.UpperLeft, Ui.TL(44, -80, 900, 100), FontStyle.Bold);
            ui.Label(t, "Rewards title", "REWARDS", 22, Dim, TextAnchor.UpperLeft, Ui.TL(48, -200, 600, 32), FontStyle.Bold);
            rewards = ui.Label(t, "Rewards", "", 34, Ink, TextAnchor.UpperLeft, Ui.TL(48, -236, 920, 50), FontStyle.Bold);
            form = ui.Label(t, "Form", "", 28, Ink, TextAnchor.UpperLeft, Ui.TL(48, -306, 920, 90));
            form.supportRichText = true;
            totals = ui.Label(t, "Totals", "", 24, Dim, TextAnchor.UpperLeft, Ui.TL(48, -414, 920, 40));
            ui.Button(t, "Results Squad button", "Squad", Ui.TL(48, -520, 300, 76), ButtonFill, Ink, BackToSquad);
            ui.Button(t, "Results Play again button", "Play again", Ui.TL(372, -520, 580, 76), Accent, AccentInk, () => match.Restart());
        }

        void BackToSquad() { SquadScreen.Reopen(); }
    }
}
