// Play-mode test: starts the match scene, bats through one over with well-timed shots,
// and saves pictures of what the camera draws to <project>/Captures.
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Crease.Game;
using Crease.Sim;

namespace Crease.Tests
{
    public class MatchPlayTests
    {
        static void Capture(string name)
        {
            Camera cam = Camera.main;
            var rt = new RenderTexture(1280, 720, 24);
            RenderTexture previous = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            cam.targetTexture = previous;
            RenderTexture.active = null;
            string dir = Path.Combine(Application.dataPath, "..", "Captures");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name), tex.EncodeToPNG());
            Object.Destroy(rt); Object.Destroy(tex);
        }

        [UnityTest]
        public IEnumerator BatsThroughAnOver()
        {
            Time.captureFramerate = 60;
            yield return null;
            yield return null;
            var match = Object.FindFirstObjectByType<MatchController>();
            Assert.NotNull(match, "the match should build itself when play starts");
            Assert.NotNull(Camera.main);

            bool runUp = false, flight = false, hit = false;
            for (int frame = 0; frame < 60 * 120 && match.Balls < 6; frame++)
            {
                if (match.CanPlay && match.TimeToContact <= CricketSim.SwingLead + 0.004) match.PlayShot(match.Suggested);
                if (!runUp && match.Balls == 0 && match.TimeToContact > 1.2 && frame > 30) { Capture("1-run-up.png"); runUp = true; }
                if (!flight && match.Balls == 0 && match.TimeToContact < 0.22 && match.TimeToContact > 0) { Capture("2-ball-in-flight.png"); flight = true; }
                if (!hit && match.HitTime > 0.7f) { Capture("3-after-the-hit.png"); hit = true; }
                yield return null;
            }

            Assert.AreEqual(6, match.Balls, "six balls should have been bowled");
            Assert.Greater(match.Runs, 0, "well-timed shots should score");
            Assert.IsTrue(runUp && flight && hit, "all three pictures should have been taken");
        }
    }
}
