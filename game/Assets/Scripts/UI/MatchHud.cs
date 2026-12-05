// In-match interface: score card, bowler card, result banner, timing meter, shot buttons
// and the end-of-innings panel. Built in code with uGUI, sized for a landscape phone.
// It only reads MatchController and calls its PlayShot, ToggleLoft and Restart methods.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Crease.Data;
using Crease.Game;
using Crease.Sim;

namespace Crease.UI
{
    public sealed class MatchHud : MonoBehaviour
    {
        // Layout is in canvas units on a 1920 x 1080 reference, scaled to the screen's height.
        const float Ref = 1080f;

        static readonly Color Panel = new Color(0.04f, 0.063f, 0.118f, 0.8f);
        static readonly Color PanelSolid = new Color(0.055f, 0.086f, 0.153f, 0.96f);
        static readonly Color Ink = Hex("#f4f6fb");
        static readonly Color Dim = Hex("#a9b3c7");
        static readonly Color Accent = Hex("#ffc233");
        static readonly Color AccentInk = Hex("#1b1400");
        static readonly Color Blue = Hex("#2f6fe0");
        static readonly Color Good = Hex("#39c172");
        static readonly Color Bad = Hex("#ef4d43");
        static readonly Color ButtonFill = new Color(0.055f, 0.094f, 0.18f, 0.86f);
        static readonly Color ButtonEdge = new Color(0.55f, 0.67f, 0.9f, 0.75f);

        static readonly Dictionary<string, string[]> Lines = new Dictionary<string, string[]>
        {
            { "six", new[] { "That is enormous, deep into the stands.", "Clean strike, all the way.", "No need to run for those." } },
            { "four", new[] { "Races away to the rope.", "Timed beautifully, four more.", "Found the gap, nobody near it." } },
            { "two", new[] { "Good running between the wickets.", "Pushed into the gap, they come back." } },
            { "one", new[] { "Worked away for a single.", "Rotates the strike." } },
            { "dot", new[] { "Good ball, no run.", "Well bowled, dot ball." } },
            { "bowled", new[] { "Through the gate, the stumps are a mess!", "Knocked him over!" } },
            { "caught", new[] { "Up in the air... and taken!", "Straight down the fielder's throat." } },
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!MatchController.AutoStart) return;   // the squad screen adds the HUD with the match
            if (FindFirstObjectByType<MatchHud>() == null) new GameObject("HUD").AddComponent<MatchHud>();
        }

        MatchController match;
        Font font;
        Canvas canvas;
        RectTransform safe, meter, pads, wheel;
        Rect lastSafe;

        Text score, overs, batter, bowlerLine, ballLine, groundLine;
        Image kitDot, kitRing;
        readonly Image[] chips = new Image[6];
        readonly Text[] chipText = new Text[6];

        RectTransform banner;
        Image bannerEdge;
        Text bannerMain, bannerLine;
        ShotResult shownResult;
        float bannerAge;

        RectTransform meterMark;
        Text meterText;
        Image zoneEdge, zoneGood, zonePerfect;

        struct RoundButton { public PressButton Press; public Image Fill, Icon, Hint; public Text Label; }
        readonly Dictionary<Shot, RoundButton> shotButtons = new Dictionary<Shot, RoundButton>();
        RoundButton loftButton;

        GameObject result;
        Text resultScore, resultSub;
        readonly Text[] statValues = new Text[4];

        // For tests: what the score card currently says, and whether the end panel is up.
        public string ScoreText => score != null ? score.text : "";
        public bool ResultVisible => result != null && result.activeSelf;
        public bool Built => canvas != null;

        void Start()
        {
            match = FindFirstObjectByType<MatchController>();
            if (match == null) { enabled = false; return; }
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // Development builds open URP's Rendering Debugger on a touch gesture, which fast tapping on the
            // shot buttons triggers by accident. Turn its on-device overlay off.
            UnityEngine.Rendering.DebugManager.instance.enableRuntimeUI = false;
            EnsureEventSystem();
            Build();
        }

        static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        // ---------- building ----------

        void Build()
        {
            var root = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, Ref);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            safe = Rect(root.transform, "Safe area", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ApplySafeArea();

            BuildScoreCard();
            BuildBowlerCard();
            BuildBanner();
            BuildMeter();
            BuildPads();
            BuildResult();
        }

        void BuildScoreCard()
        {
            var card = Box(safe, "Score card", new Vector2(0, 1), new Vector2(28, -28), new Vector2(560, 200), new Vector2(0, 1));
            Img(card, "Back", UiSprites.Rounded, Panel, true).rectTransform.Stretch();
            kitDot = Img(card, "Kit", UiSprites.Circle, Color.white, false);
            Place(kitDot.rectTransform, new Vector2(0, 1), new Vector2(28, -30), new Vector2(34, 34), new Vector2(0, 1));
            kitRing = Img(kitDot.transform, "Trim", UiSprites.Ring, Color.white, false);
            kitRing.rectTransform.Stretch();
            score = Label(card, "Score", 46, FontStyle.Bold, Ink, TextAnchor.MiddleLeft);
            Place(score.rectTransform, new Vector2(0, 1), new Vector2(76, -16), new Vector2(330, 60), new Vector2(0, 1));
            overs = Label(card, "Overs", 26, FontStyle.Normal, Dim, TextAnchor.MiddleRight);
            Place(overs.rectTransform, new Vector2(1, 1), new Vector2(-24, -26), new Vector2(200, 40), new Vector2(1, 1));
            batter = Label(card, "Batter", 28, FontStyle.Normal, Ink, TextAnchor.MiddleLeft);
            Place(batter.rectTransform, new Vector2(0, 1), new Vector2(28, -84), new Vector2(504, 40), new Vector2(0, 1));
            for (int i = 0; i < 6; i++)
            {
                chips[i] = Img(card, "Ball " + (i + 1), UiSprites.Circle, Color.white, false);
                Place(chips[i].rectTransform, new Vector2(0, 1), new Vector2(28 + i * 56, -136), new Vector2(44, 44), new Vector2(0, 1));
                chipText[i] = Label(chips[i].transform, "Runs", 24, FontStyle.Bold, Ink, TextAnchor.MiddleCenter);
                chipText[i].rectTransform.Stretch();
            }
        }

        void BuildBowlerCard()
        {
            var card = Box(safe, "Bowler card", new Vector2(1, 1), new Vector2(-28, -28), new Vector2(480, 150), new Vector2(1, 1));
            Img(card, "Back", UiSprites.Rounded, Panel, true).rectTransform.Stretch();
            bowlerLine = Label(card, "Bowler", 28, FontStyle.Bold, Ink, TextAnchor.MiddleRight);
            Place(bowlerLine.rectTransform, new Vector2(1, 1), new Vector2(-24, -16), new Vector2(440, 40), new Vector2(1, 1));
            ballLine = Label(card, "Ball", 26, FontStyle.Normal, Dim, TextAnchor.MiddleRight);
            Place(ballLine.rectTransform, new Vector2(1, 1), new Vector2(-24, -58), new Vector2(440, 36), new Vector2(1, 1));
            groundLine = Label(card, "Ground", 22, FontStyle.Normal, Dim, TextAnchor.MiddleRight);
            Place(groundLine.rectTransform, new Vector2(1, 1), new Vector2(-24, -98), new Vector2(440, 34), new Vector2(1, 1));
        }

        void BuildBanner()
        {
            banner = Box(safe, "Result banner", new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(940, 170), new Vector2(0.5f, 1));
            bannerEdge = Img(banner, "Edge", UiSprites.Rounded, Dim, true);
            bannerEdge.rectTransform.Stretch();
            var inner = Img(banner, "Back", UiSprites.Rounded, PanelSolid, true);
            inner.rectTransform.Stretch(5);
            bannerMain = Label(banner, "Result", 54, FontStyle.Bold, Ink, TextAnchor.MiddleCenter);
            Place(bannerMain.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(900, 82), new Vector2(0.5f, 1));
            bannerLine = Label(banner, "Commentary", 28, FontStyle.Normal, Dim, TextAnchor.MiddleCenter);
            Place(bannerLine.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -102), new Vector2(900, 46), new Vector2(0.5f, 1));
            banner.gameObject.SetActive(false);
        }

        void BuildMeter()
        {
            meter = Box(safe, "Timing meter", new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(580, 96), new Vector2(0.5f, 0));
            // A dark panel behind the bar and its labels keeps the coloured text readable over grass.
            Img(meter, "Back", UiSprites.Rounded, Panel, true).rectTransform.Stretch(-16);
            var bar = Img(meter, "Bar", UiSprites.Rounded, new Color(0.04f, 0.063f, 0.118f, 0.9f), true);
            Place(bar.rectTransform, new Vector2(0.5f, 1), Vector2.zero, new Vector2(580, 28), new Vector2(0.5f, 1));
            bar.pixelsPerUnitMultiplier = 3f;
            zoneEdge = Zone(bar.transform, "Edge", new Color(0.94f, 0.3f, 0.26f, 0.6f));
            zoneGood = Zone(bar.transform, "Good", new Color(1f, 0.76f, 0.2f, 0.85f));
            zonePerfect = Zone(bar.transform, "Perfect", Good);
            var mark = Img(bar.transform, "Mark", UiSprites.Rounded, Color.white, true);
            mark.pixelsPerUnitMultiplier = 8f;
            meterMark = mark.rectTransform;
            Place(meterMark, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 40), new Vector2(0.5f, 0.5f));
            meterMark.gameObject.SetActive(false);

            var early = Label(meter, "Early", 20, FontStyle.Bold, Dim, TextAnchor.UpperLeft);
            Place(early.rectTransform, new Vector2(0, 1), new Vector2(0, -36), new Vector2(120, 30), new Vector2(0, 1));
            early.text = "EARLY";
            var late = Label(meter, "Late", 20, FontStyle.Bold, Dim, TextAnchor.UpperRight);
            Place(late.rectTransform, new Vector2(1, 1), new Vector2(0, -36), new Vector2(120, 30), new Vector2(1, 1));
            late.text = "LATE";
            meterText = Label(meter, "Timing", 26, FontStyle.Bold, Ink, TextAnchor.UpperCenter);
            Place(meterText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(560, 40), new Vector2(0.5f, 1));
        }

        Image Zone(Transform bar, string name, Color c)
        {
            var z = Img(bar, name, UiSprites.Rounded, c, true);
            z.pixelsPerUnitMultiplier = 3f;
            Place(z.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 28), new Vector2(0.5f, 0.5f));
            return z;
        }

        void BuildPads()
        {
            // Left: defend and loft. Right: five shots, each placed in the direction the shot goes.
            pads = Box(safe, "Left pad", new Vector2(0, 0), new Vector2(28, 28), new Vector2(360, 160), new Vector2(0, 0));
            var defend = MakeRound(pads, "Defend", UiSprites.DefendIcon, new Vector2(80, 80));
            defend.Press.OnPress = () => match.PlayShot(Shot.Defend);
            shotButtons[Shot.Defend] = defend;
            loftButton = MakeRound(pads, "Loft", UiSprites.LoftIcon, new Vector2(80 + 180, 80));
            loftButton.Press.OnPress = () => match.ToggleLoft();

            wheel = Box(safe, "Shot wheel", new Vector2(1, 0), new Vector2(-28, 28), new Vector2(700, 470), new Vector2(1, 0));
            var centre = new Vector2(375, 80);
            const float radius = 250f;
            var shots = new[] { (Shot.Pull, "Pull", -90f, -95f), (Shot.Flick, "Flick", -45f, -45f), (Shot.Straight, "Drive", 0f, 0f), (Shot.Cover, "Cover", 45f, 50f), (Shot.Cut, "Cut", 90f, 95f) };
            foreach (var (shot, name, slot, phi) in shots)
            {
                float a = slot * Mathf.Deg2Rad;
                var b = MakeRound(wheel, name, UiSprites.ShotIcon(phi), centre + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * radius);
                Shot s = shot;
                b.Press.OnPress = () => match.PlayShot(s);
                shotButtons[shot] = b;
            }
        }

        RoundButton MakeRound(RectTransform parent, string label, Sprite icon, Vector2 centre)
        {
            var root = Box(parent, label + " button", Vector2.zero, centre, new Vector2(150, 150), new Vector2(0.5f, 0.5f));
            var hint = Img(root, "Hint", UiSprites.Ring, Accent, false);
            Place(hint.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(178, 178), new Vector2(0.5f, 0.5f));
            hint.raycastTarget = false;
            hint.gameObject.SetActive(false);
            var edge = Img(root, "Edge", UiSprites.Circle, ButtonEdge, false);
            edge.rectTransform.Stretch();
            var fill = Img(root, "Fill", UiSprites.Circle, ButtonFill, false);
            fill.rectTransform.Stretch(4);
            fill.raycastTarget = false;
            var ic = Img(root, "Icon", icon, Ink, false);
            Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 16), new Vector2(68, 68), new Vector2(0.5f, 0.5f));
            ic.raycastTarget = false;
            var text = Label(root, "Label", 22, FontStyle.Bold, Ink, TextAnchor.MiddleCenter);
            Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(140, 30), new Vector2(0.5f, 0.5f));
            text.text = label.ToUpperInvariant();
            text.raycastTarget = false;
            return new RoundButton { Press = root.gameObject.AddComponent<PressButton>(), Fill = fill, Icon = ic, Hint = hint, Label = text };
        }

        void BuildResult()
        {
            var overlay = Img(canvas.transform, "End of innings", null, new Color(0.02f, 0.035f, 0.07f, 0.66f), false);
            overlay.rectTransform.Stretch();
            result = overlay.gameObject;
            var card = Box(overlay.rectTransform, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 580), new Vector2(0.5f, 0.5f));
            Img(card, "Back", UiSprites.Rounded, PanelSolid, true).rectTransform.Stretch();
            var title = Label(card, "Title", 30, FontStyle.Bold, Accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(800, 44), new Vector2(0.5f, 1));
            title.text = "INNINGS COMPLETE";
            resultScore = Label(card, "Score", 62, FontStyle.Bold, Ink, TextAnchor.MiddleCenter);
            Place(resultScore.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -86), new Vector2(800, 80), new Vector2(0.5f, 1));
            resultSub = Label(card, "Overs", 28, FontStyle.Normal, Dim, TextAnchor.MiddleCenter);
            Place(resultSub.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -168), new Vector2(800, 40), new Vector2(0.5f, 1));
            string[] names = { "RUNS", "FOURS", "SIXES", "PERFECT" };
            for (int i = 0; i < 4; i++)
            {
                var box = Box(card, names[i], new Vector2(0.5f, 1), new Vector2(-279 + i * 186, -232), new Vector2(170, 130), new Vector2(0.5f, 1));
                Img(box, "Back", UiSprites.Rounded, new Color(1, 1, 1, 0.07f), true).rectTransform.Stretch();
                statValues[i] = Label(box, "Value", 52, FontStyle.Bold, Ink, TextAnchor.MiddleCenter);
                Place(statValues[i].rectTransform, new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(160, 66), new Vector2(0.5f, 1));
                var lab = Label(box, "Label", 20, FontStyle.Bold, Dim, TextAnchor.MiddleCenter);
                Place(lab.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(160, 30), new Vector2(0.5f, 0));
                lab.text = names[i];
            }
            var again = Img(card, "Play again", UiSprites.Rounded, Accent, true);
            Place(again.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(540, 112), new Vector2(0.5f, 0));
            var btn = again.gameObject.AddComponent<Button>();
            btn.targetGraphic = again;
            btn.onClick.AddListener(() => match.Restart());
            var t = Label(again.transform, "Label", 40, FontStyle.Bold, AccentInk, TextAnchor.MiddleCenter);
            t.rectTransform.Stretch();
            t.text = "Play again";
            t.raycastTarget = false;
            result.SetActive(false);
        }

        // ---------- every frame ----------

        void LateUpdate()
        {
            if (canvas == null) return;
            if (Screen.safeArea != lastSafe) ApplySafeArea();
            bool over = match.InningsOver;
            Team team = match.BattingTeam;

            kitDot.color = Hex(team.Kit.Shirt);
            kitRing.color = Hex(team.Kit.Trim);
            score.text = "<b>" + team.Short + "</b>  <color=#ffc233>" + match.Runs + "/" + match.Wickets + "</color>";
            overs.text = (match.Balls / 6) + "." + (match.Balls % 6) + " / " + match.TotalOvers + " ov";
            batter.text = match.Batter.Name;
            IList<string> thisOver = match.ThisOver;
            for (int i = 0; i < 6; i++)
            {
                bool has = i < thisOver.Count;
                string v = has ? thisOver[i] : "";
                chips[i].color = !has ? new Color(1, 1, 1, 0.1f) : v == "W" ? Bad : v == "6" ? Accent : v == "4" ? Blue : new Color(1, 1, 1, 0.22f);
                chipText[i].text = v;
                chipText[i].color = v == "6" ? AccentInk : Ink;
            }

            ShotResult res = match.LastResult;
            bowlerLine.text = match.CurrentBowler.Name + "  ·  " + match.CurrentBowler.Style;
            ballLine.text = res != null ? Mathf.RoundToInt((float)match.SpeedKmh) + " km/h  ·  " + match.DeliveryType : "Running in...";
            groundLine.text = match.Ground.Name + "  ·  " + match.Ground.PitchName;

            UpdateBanner(res, over);
            UpdateMeter(res);

            pads.gameObject.SetActive(!over);
            wheel.gameObject.SetActive(!over);
            meter.gameObject.SetActive(!over);
            Shot hint = match.HasHint ? match.Suggested : (Shot)(-1);
            foreach (var kv in shotButtons)
            {
                RoundButton b = kv.Value;
                b.Fill.color = b.Press.Held ? Blue : ButtonFill;
                b.Hint.gameObject.SetActive(kv.Key == hint);
            }
            bool loft = match.Loft;
            loftButton.Fill.color = loftButton.Press.Held ? Blue : loft ? Accent : ButtonFill;
            loftButton.Icon.color = loftButton.Label.color = loft ? AccentInk : Ink;
            loftButton.Label.text = loft ? "LOFT ON" : "LOFT";

            if (over != result.activeSelf) result.SetActive(over);
            if (over)
            {
                resultScore.text = team.Name + "  " + match.Runs + "/" + match.Wickets;
                resultSub.text = (match.Balls / 6) + "." + (match.Balls % 6) + " overs  ·  " + match.FieldingTeam.Name + " bowling";
                statValues[0].text = match.Runs.ToString();
                statValues[1].text = match.Fours.ToString();
                statValues[2].text = match.Sixes.ToString();
                statValues[3].text = match.PerfectShots.ToString();
            }

            // Lift the timing meter above the buttons on narrow screens, where they would overlap.
            float width = safe.rect.width;
            meter.anchoredPosition = new Vector2(0, width - 28 * 2 - 360 - 700 < 620 ? 210 : 40);
        }

        void UpdateBanner(ShotResult res, bool over)
        {
            if (res == null || over) { banner.gameObject.SetActive(false); shownResult = null; return; }
            if (res != shownResult)
            {
                shownResult = res;
                bannerAge = 0;
                string key = res.Outcome == Outcome.Bowled ? "bowled" : res.Outcome == Outcome.Caught ? "caught"
                    : res.Runs == 6 ? "six" : res.Runs == 4 ? "four" : res.Runs >= 2 ? "two" : res.Runs == 1 ? "one" : "dot";
                string[] lines = Lines[key];
                bannerMain.text = res.Text;
                bannerLine.text = lines[match.Balls % lines.Length];
                Color c = res.IsWicket ? Bad : res.Runs >= 4 ? Accent : new Color(1, 1, 1, 0.18f);
                bannerEdge.color = c;
                bannerMain.color = res.IsWicket ? Bad : res.Runs >= 4 ? Accent : Ink;
                banner.gameObject.SetActive(true);
            }
            bannerAge += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(bannerAge / 0.2f);
            banner.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, 1 - (1 - k) * (1 - k));
        }

        void UpdateMeter(ShotResult res)
        {
            // The bar spans 1.3 times the miss window either side of perfect; the coloured zones
            // come from the same windows the match model uses, scaled for this batter and difficulty.
            const float barHalf = 290f, scale = 0.76f * barHalf;
            double miss = match.MissWindow;
            zoneEdge.rectTransform.sizeDelta = new Vector2(2 * scale, 28);
            zoneGood.rectTransform.sizeDelta = new Vector2(2 * scale * (float)(match.GoodWindow / miss), 28);
            zonePerfect.rectTransform.sizeDelta = new Vector2(2 * scale * (float)(match.PerfectWindow / miss), 28);

            if (res == null) { meterMark.gameObject.SetActive(false); meterText.text = "Timing"; meterText.color = Ink; return; }
            if (!res.Err.HasValue) { meterMark.gameObject.SetActive(false); meterText.text = "No shot"; meterText.color = Dim; return; }
            double err = res.Err.Value;
            float v = Mathf.Clamp((float)(err / miss), -1.3f, 1.3f);
            meterMark.gameObject.SetActive(true);
            meterMark.anchoredPosition = new Vector2(v * scale, 0);
            int ms = Mathf.RoundToInt((float)(System.Math.Abs(err) / match.TimeScale * 1000));
            string tier = res.Tier.ToString();
            meterText.text = tier + "  ·  " + ms + " ms " + (err < 0 ? "early" : "late") + (res.Unsuited ? "  ·  wrong shot" : "");
            meterText.color = res.Tier == Tier.Perfect ? Good : res.Tier == Tier.Good ? Accent : res.Tier == Tier.Miss ? Bad : Ink;
        }

        void ApplySafeArea()
        {
            lastSafe = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            safe.anchorMin = new Vector2(lastSafe.xMin / Screen.width, lastSafe.yMin / Screen.height);
            safe.anchorMax = new Vector2(lastSafe.xMax / Screen.width, lastSafe.yMax / Screen.height);
        }

        // ---------- small helpers ----------

        static Color Hex(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }

        static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            return rt;
        }

        static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Place(rt, anchor, pos, size, pivot);
            return rt;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
        }

        static Image Img(Transform parent, string name, Sprite sprite, Color color, bool sliced)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (sliced) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1.4f; }
            return img;
        }

        Text Label(Transform parent, string name, int size, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style; t.color = color; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true; t.raycastTarget = false;
            var sh = go.GetComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.45f);
            sh.effectDistance = new Vector2(2, -2);
            return t;
        }
    }

    static class RectExtensions
    {
        // Fills the parent, inset by the given margin on every side.
        public static void Stretch(this RectTransform rt, float inset = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
