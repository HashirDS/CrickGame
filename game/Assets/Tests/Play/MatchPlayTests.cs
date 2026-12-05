// Play-mode test: starts the match scene, bats through a whole innings with well-timed shots,
// checks the HUD follows the score, and saves pictures to <project>/Captures.
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using Crease.Game;
using Crease.Sim;
using Crease.UI;

namespace Crease.Tests
{
    public class MatchPlayTests
    {
        // Renders the main camera to a picture. With the HUD, the canvas is switched to camera space
        // for the one frame, because an overlay canvas is not part of a camera render.
        static void Capture(string name, bool withHud)
        {
            Camera cam = Camera.main;
            Canvas canvas = withHud ? Object.FindFirstObjectByType<Canvas>() : null;
            var rt = new RenderTexture(1920, 1080, 24);
            RenderTexture previous = cam.targetTexture;
            cam.targetTexture = rt;
            if (canvas != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                Canvas.ForceUpdateCanvases();
            }
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            if (canvas != null) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
            cam.targetTexture = previous;
            RenderTexture.active = null;
            string dir = Path.Combine(Application.dataPath, "..", "Captures");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name), tex.EncodeToPNG());
            Object.Destroy(rt); Object.Destroy(tex);
        }

        static string ButtonName(Shot s)
        {
            switch (s)
            {
                case Shot.Pull: return "Pull button";
                case Shot.Flick: return "Flick button";
                case Shot.Cover: return "Cover button";
                case Shot.Cut: return "Cut button";
                case Shot.Defend: return "Defend button";
                default: return "Drive button";
            }
        }

        // Presses an on-screen button the way a finger does, through the event system.
        static void Tap(string name)
        {
            var go = GameObject.Find(name);
            Assert.NotNull(go, name + " should exist");
            var e = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(go, e, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(go, e, ExecuteEvents.pointerUpHandler);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator BatsThroughAnInnings()
        {
            Time.captureFramerate = 60;
            yield return null;
            yield return null;
            // The squad screen comes first: start the match with its default XI.
            if (GameObject.Find("Squad Play button") != null)
            {
                Tap("Squad Play button");
                yield return null;
                yield return null;
            }
            var match = Object.FindFirstObjectByType<MatchController>();
            var hud = Object.FindFirstObjectByType<MatchHud>();
            Assert.NotNull(match, "the match should build itself when play starts");
            Assert.NotNull(hud, "the HUD should build itself when play starts");
            Assert.IsTrue(hud.Built, "the HUD should have built its canvas");
            Assert.NotNull(Camera.main);

            bool runUp = false, flight = false, hit = false, hudShot = false;
            for (int frame = 0; frame < 60 * 900 && !match.InningsOver; frame++)
            {
                if (match.CanPlay && match.TimeToContact <= CricketSim.SwingLead + 0.004) Tap(ButtonName(match.Suggested));
                if (!runUp && match.Balls == 0 && match.TimeToContact > 1.2 && frame > 30) { Capture("1-run-up.png", false); runUp = true; }
                if (!flight && match.Balls == 0 && match.TimeToContact < 0.22 && match.TimeToContact > 0) { Capture("2-ball-in-flight.png", false); flight = true; }
                if (!hit && match.HitTime > 0.7f) { Capture("3-after-the-hit.png", false); hit = true; }
                if (!hudShot && match.Balls >= 3 && match.HitTime > 0.3f && match.LastResult != null && match.LastResult.Runs >= 2) { Capture("4-hud.png", true); hudShot = true; }
                yield return null;
            }

            Assert.IsTrue(match.InningsOver, "the innings should finish");
            Assert.IsTrue(match.Balls == match.TotalOvers * 6 || match.Wickets == 10, "the innings ends after its overs or ten wickets");
            Assert.Greater(match.Runs, 0, "well-timed shots should score");
            yield return null;
            StringAssert.Contains(match.Runs + "/" + match.Wickets, hud.ScoreText, "the score card should show the score");
            Assert.IsTrue(hud.ResultVisible, "the end-of-innings panel should be showing");
            Capture("5-result.png", true);
            Assert.IsTrue(runUp && flight && hit, "the first three pictures should have been taken");

            match.Restart();
            yield return null;
            Assert.AreEqual(0, match.Balls, "play again should start a new innings");
            Assert.IsFalse(hud.ResultVisible, "the end-of-innings panel should close on play again");

            bool loftBefore = match.Loft;
            Tap("Loft button");
            Assert.AreNotEqual(loftBefore, match.Loft, "the loft button should switch loft");
        }
    }
}
