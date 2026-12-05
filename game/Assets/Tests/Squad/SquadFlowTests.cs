// Play-mode test for the squad flow: squad screen, a swap, Play, a whole innings, the results panel
// with rewards and form, Play again, and back to the squad screen. Uses a fresh in-memory profile.
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using Crease.Cards;
using Crease.Game;
using Crease.Sim;
using Crease.SquadUI;

namespace Crease.Tests
{
    public class SquadFlowTests
    {
        static void Tap(string name)
        {
            var go = GameObject.Find(name);
            Assert.NotNull(go, name + " should exist");
            var e = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(go, e, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(go, e, ExecuteEvents.pointerUpHandler);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator SquadToMatchToResultsAndBack()
        {
            Time.captureFramerate = 60;
            yield return null;
            yield return null;
            var profile = Profile.New();
            ProfileStore.UseForTests(profile);
            // Tests share one scene: if an earlier test left a match running, go back to the squad screen.
            if (Object.FindFirstObjectByType<SquadScreen>() == null)
            {
                SquadScreen.ReopenWithoutReload();
                yield return null;
                yield return null;
            }

            var squad = Object.FindFirstObjectByType<SquadScreen>();
            Assert.NotNull(squad, "the squad screen should open first");
            Assert.IsNull(Object.FindFirstObjectByType<MatchController>(), "the match should wait for Play");
            Tap("Squad Best XI button");
            yield return null;

            var keeper = squad.Xi.Starters[5];
            var reserve = squad.Xi.Reserves[0];
            Tap("Starter 6");
            Tap("Reserve 1");
            yield return null;
            Assert.AreSame(reserve, squad.Xi.Starters[5], "tapping two rows swaps them");
            Assert.AreSame(keeper, squad.Xi.Reserves[0]);
            Tap("Squad Best XI button");
            yield return null;
            Assert.IsTrue(squad.Xi.IsValid);
            var xiNames = squad.Xi.Starters.Select(c => c.Def.Name).ToArray();

            Tap("Squad Play button");
            yield return null;
            yield return null;
            var match = Object.FindFirstObjectByType<MatchController>();
            var watcher = Object.FindFirstObjectByType<MatchWatcher>();
            Assert.NotNull(match, "Play should start the match");
            Assert.NotNull(watcher, "Play should start the match watcher");
            Assert.AreEqual(xiNames[0], match.BattingTeam.Players[0].Name, "the chosen XI bats");
            Assert.AreEqual(squad.Region, match.BattingTeam.Name);

            for (int frame = 0; frame < 60 * 900 && !match.InningsOver; frame++)
            {
                if (match.CanPlay && match.TimeToContact <= CricketSim.SwingLead + 0.004) match.PlayShot(match.Suggested);
                yield return null;
            }
            Assert.IsTrue(match.InningsOver, "the innings should finish");
            yield return null;
            yield return null;

            Assert.IsTrue(watcher.PanelVisible, "the results panel should show");
            var reward = watcher.LastReward;
            Assert.NotNull(reward);
            Assert.AreEqual(150 + 5 * match.Runs + 10 * match.Fours + 20 * match.Sixes, reward.Willow, "Willow follows the rule");
            Assert.AreEqual(reward.Willow, profile.Wallet.Get(Currency.Willow), "rewards go into the wallet");
            Assert.AreEqual(1, profile.Matches);
            int formed = profile.Collection.Cards.Count(c => c.Form != 0);
            Assert.AreEqual(reward.FormUp.Count + reward.FormDown.Count, formed, "form changes match the panel");

            Tap("Results Play again button");
            yield return null;
            yield return null;
            Assert.AreEqual(0, match.Balls, "play again starts a new innings");
            Assert.IsFalse(watcher.PanelVisible, "the results panel closes on play again");

            SquadScreen.ReopenWithoutReload();   // the Squad button reloads the scene, which tests must not do
            yield return null;
            yield return null;
            Assert.NotNull(Object.FindFirstObjectByType<SquadScreen>(), "back to the squad screen");
            Assert.IsNull(Object.FindFirstObjectByType<MatchController>(), "the match is cleared");
            Assert.AreEqual(1, ProfileStore.Current.Matches, "progress is kept");
        }
    }
}
